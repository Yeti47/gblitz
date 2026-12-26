using Microsoft.Extensions.Options;
using SDL;
using static SDL.SDL3;

namespace GBlitz.CrossCutting.Platform;

/// <summary>
/// Draws to an image in memory. Each frame is waited for, so the time spent in <see cref="End"/> is what the
/// GPU needs, without the desktop compositor or the display in between.
/// </summary>
public sealed unsafe class OffscreenTarget : IFrameTarget, IDisposable
{
    private const int BytesPerPixel = 4;

    private readonly GraphicsContext _graphics;
    private readonly SDL_GPUTexture* _texture;
    private readonly uint _width;
    private readonly uint _height;

    /// <summary>Creates the image.</summary>
    /// <param name="graphics">The device.</param>
    /// <param name="options">The image's size.</param>
    public OffscreenTarget(GraphicsContext graphics, IOptions<GraphicsOptions> options)
    {
        _graphics = graphics;
        _width = (uint)options.Value.Width;
        _height = (uint)options.Value.Height;
        var info = new SDL_GPUTextureCreateInfo
        {
            type = SDL_GPUTextureType.SDL_GPU_TEXTURETYPE_2D,
            format = graphics.OutputFormat,
            usage = SDL_GPUTextureUsageFlags.SDL_GPU_TEXTUREUSAGE_COLOR_TARGET,
            width = _width,
            height = _height,
            layer_count_or_depth = 1,
            num_levels = 1,
        };
        _texture = SdlGuard.Check(
            SDL_CreateGPUTexture(graphics.Device, &info),
            "create the offscreen image"
        );
    }

    /// <inheritdoc />
    public bool TryBegin(out Frame frame)
    {
        var commands = SdlGuard.Check(
            SDL_AcquireGPUCommandBuffer(_graphics.Device),
            "start a frame"
        );
        frame = new Frame(commands, _texture, _width, _height);
        return true;
    }

    /// <inheritdoc />
    public void End(in Frame frame) => SubmitAndWait(frame.Commands);

    /// <summary>Saves the last frame as a PNG file.</summary>
    /// <param name="path">Where to save it.</param>
    public void SavePng(string path)
    {
        var device = _graphics.Device;
        var bufferInfo = new SDL_GPUTransferBufferCreateInfo
        {
            usage = SDL_GPUTransferBufferUsage.SDL_GPU_TRANSFERBUFFERUSAGE_DOWNLOAD,
            size = _width * _height * BytesPerPixel,
        };
        var buffer = SdlGuard.Check(
            SDL_CreateGPUTransferBuffer(device, &bufferInfo),
            "create the download buffer"
        );
        try
        {
            var commands = SdlGuard.Check(
                SDL_AcquireGPUCommandBuffer(device),
                "start the download"
            );
            var copy = SDL_BeginGPUCopyPass(commands);
            var source = new SDL_GPUTextureRegion
            {
                texture = _texture,
                w = _width,
                h = _height,
                d = 1,
            };
            var destination = new SDL_GPUTextureTransferInfo { transfer_buffer = buffer };
            SDL_DownloadFromGPUTexture(copy, &source, &destination);
            SDL_EndGPUCopyPass(copy);
            SubmitAndWait(commands);

            var pixels = SDL_MapGPUTransferBuffer(device, buffer, false);
            SdlGuard.Check(pixels != 0, "read the image back");
            var surface = SdlGuard.Check(
                SDL_CreateSurfaceFrom(
                    (int)_width,
                    (int)_height,
                    SDL_GetPixelFormatFromGPUTextureFormat(_graphics.OutputFormat),
                    pixels,
                    (int)_width * BytesPerPixel
                ),
                "wrap the image"
            );
            var saved = SDL_SavePNG(surface, path);
            SDL_DestroySurface(surface);
            SDL_UnmapGPUTransferBuffer(device, buffer);
            SdlGuard.Check(saved, $"save {path}");
        }
        finally
        {
            SDL_ReleaseGPUTransferBuffer(device, buffer);
        }
    }

    /// <inheritdoc />
    public void Dispose() => SDL_ReleaseGPUTexture(_graphics.Device, _texture);

    private void SubmitAndWait(SDL_GPUCommandBuffer* commands)
    {
        var fence = SdlGuard.Check(
            SDL_SubmitGPUCommandBufferAndAcquireFence(commands),
            "submit the frame"
        );
        SdlGuard.Check(SDL_WaitForGPUFences(_graphics.Device, true, &fence, 1), "wait for the GPU");
        SDL_ReleaseGPUFence(_graphics.Device, fence);
    }
}
