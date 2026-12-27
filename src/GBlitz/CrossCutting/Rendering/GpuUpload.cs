using System.Numerics;
using System.Runtime.InteropServices;
using GBlitz.CrossCutting.Platform;
using SDL;
using static SDL.SDL3;

namespace GBlitz.CrossCutting.Rendering;

/// <summary>Creates textures and buffers and fills them, all in one go. Call <see cref="Submit"/> at the end.</summary>
internal sealed unsafe class GpuUpload
{
    private const int BytesPerPixel = 4;

    private readonly SDL_GPUDevice* _device;
    private readonly SDL_GPUCommandBuffer* _commands;
    private readonly SDL_GPUCopyPass* _copy;
    private readonly List<nint> _needMipmaps = [];

    public GpuUpload(SDL_GPUDevice* device)
    {
        _device = device;
        _commands = SdlGuard.Check(SDL_AcquireGPUCommandBuffer(_device), "start an upload");
        _copy = SDL_BeginGPUCopyPass(_commands);
    }

    /// <summary>Reads a PNG file. Independent of any upload, and safe to do on several threads.</summary>
    public static DecodedImage Decode(ImageSource source)
    {
        if (source.File.IsEmpty)
        {
            return new DecodedImage(source.Fallback, 1, 1, source.Kind);
        }

        fixed (byte* file = source.File.Span)
        {
            var stream = SdlGuard.Check(
                SDL_IOFromConstMem((nint)file, (nuint)source.File.Length),
                "read an image"
            );
            var original = SdlGuard.Check(SDL_LoadPNG_IO(stream, true), "decode an image");
            var surface = SDL_ConvertSurface(original, SDL_PixelFormat.SDL_PIXELFORMAT_ABGR8888); // R, G, B, A in memory
            SDL_DestroySurface(original);
            SdlGuard.Check(surface, "convert an image");
            var rowBytes = surface->w * BytesPerPixel;
            var pixels = GC.AllocateUninitializedArray<byte>(rowBytes * surface->h);
            for (var y = 0; y < surface->h; y++)
            {
                new ReadOnlySpan<byte>(
                    (byte*)surface->pixels + y * surface->pitch,
                    rowBytes
                ).CopyTo(pixels.AsSpan(y * rowBytes));
            }

            var image = new DecodedImage(pixels, (uint)surface->w, (uint)surface->h, source.Kind);
            SDL_DestroySurface(surface);
            return image;
        }
    }

    /// <summary>Creates a texture, with mipmaps.</summary>
    public SDL_GPUTexture* Texture(DecodedImage image)
    {
        var texture = CreateTexture(_device, image);
        if (image.MipLevels > 1)
        {
            _needMipmaps.Add((nint)texture);
        }

        var staging = Stage<byte>(image.Pixels);
        var source = new SDL_GPUTextureTransferInfo { transfer_buffer = staging };
        var destination = new SDL_GPUTextureRegion
        {
            texture = texture,
            w = image.Width,
            h = image.Height,
            d = 1,
        };
        SDL_UploadToGPUTexture(_copy, &source, &destination, false);
        SDL_ReleaseGPUTransferBuffer(_device, staging); // freed once the copy is done
        return texture;
    }

    /// <summary>Creates an empty, uncompressed texture that fits an image and its mipmaps.</summary>
    public static SDL_GPUTexture* CreateTexture(SDL_GPUDevice* device, DecodedImage image)
    {
        var info = new SDL_GPUTextureCreateInfo
        {
            type = SDL_GPUTextureType.SDL_GPU_TEXTURETYPE_2D,
            format =
                image.Kind == ImageKind.Color
                    ? SDL_GPUTextureFormat.SDL_GPU_TEXTUREFORMAT_R8G8B8A8_UNORM_SRGB
                    : SDL_GPUTextureFormat.SDL_GPU_TEXTUREFORMAT_R8G8B8A8_UNORM,
            // the GPU renders the mipmaps, hence also a colour target
            usage =
                SDL_GPUTextureUsageFlags.SDL_GPU_TEXTUREUSAGE_SAMPLER
                | SDL_GPUTextureUsageFlags.SDL_GPU_TEXTUREUSAGE_COLOR_TARGET,
            width = image.Width,
            height = image.Height,
            layer_count_or_depth = 1,
            num_levels = image.MipLevels,
        };
        return SdlGuard.Check(SDL_CreateGPUTexture(device, &info), "create a texture");
    }

    /// <summary>Creates a buffer.</summary>
    public SDL_GPUBuffer* Buffer<T>(ReadOnlySpan<T> data, SDL_GPUBufferUsageFlags usage)
        where T : unmanaged
    {
        var size = (uint)(data.Length * sizeof(T));
        var info = new SDL_GPUBufferCreateInfo { usage = usage, size = size };
        var buffer = SdlGuard.Check(SDL_CreateGPUBuffer(_device, &info), "create a buffer");
        var staging = Stage(data);
        var source = new SDL_GPUTransferBufferLocation { transfer_buffer = staging };
        var destination = new SDL_GPUBufferRegion { buffer = buffer, size = size };
        SDL_UploadToGPUBuffer(_copy, &source, &destination, false);
        SDL_ReleaseGPUTransferBuffer(_device, staging);
        return buffer;
    }

    private SDL_GPUTransferBuffer* Stage<T>(ReadOnlySpan<T> data)
        where T : unmanaged
    {
        var bytes = MemoryMarshal.AsBytes(data);
        var info = new SDL_GPUTransferBufferCreateInfo
        {
            usage = SDL_GPUTransferBufferUsage.SDL_GPU_TRANSFERBUFFERUSAGE_UPLOAD,
            size = (uint)bytes.Length,
        };
        var staging = SdlGuard.Check(
            SDL_CreateGPUTransferBuffer(_device, &info),
            "create an upload buffer"
        );
        var mapped = SDL_MapGPUTransferBuffer(_device, staging, false);
        SdlGuard.Check(mapped != 0, "write to an upload buffer");
        bytes.CopyTo(new Span<byte>((void*)mapped, bytes.Length));
        SDL_UnmapGPUTransferBuffer(_device, staging);
        return staging;
    }

    /// <summary>Hands everything to the GPU.</summary>
    public void Submit()
    {
        SDL_EndGPUCopyPass(_copy);
        foreach (var texture in _needMipmaps)
        {
            SDL_GenerateMipmapsForGPUTexture(_commands, (SDL_GPUTexture*)texture);
        }

        SdlGuard.Check(SDL_SubmitGPUCommandBuffer(_commands), "submit an upload");
    }
}

/// <summary>What the channels of an image mean. The values match the formats in compress.comp.</summary>
internal enum ImageKind
{
    /// <summary>Independent values.</summary>
    Data = 0,

    /// <summary>A colour, sRGB.</summary>
    Color = 1,

    /// <summary>A direction. Only X and Y count, because Z follows from them.</summary>
    Normal = 2,
}

/// <summary>A PNG file, and the pixel to use instead if there is none.</summary>
internal readonly record struct ImageSource(
    ReadOnlyMemory<byte> File,
    byte[] Fallback,
    ImageKind Kind
);

/// <summary>Pixels ready for the GPU.</summary>
internal readonly record struct DecodedImage(byte[] Pixels, uint Width, uint Height, ImageKind Kind)
{
    public uint MipLevels => (uint)BitOperations.Log2(Math.Max(Width, Height)) + 1;
}
