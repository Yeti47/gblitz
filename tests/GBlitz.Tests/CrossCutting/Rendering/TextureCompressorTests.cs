using GBlitz.CrossCutting.Platform;
using GBlitz.CrossCutting.Rendering;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using SDL;
using static SDL.SDL3;

namespace GBlitz.Tests.CrossCutting.Rendering;

/// <summary>Compresses small images, and lets the GPU decode them again.</summary>
[Trait("Category", "Integration")]
[Collection("GPU")] // SDL belongs to the whole process, so only one test class may have it at a time
public sealed unsafe class TextureCompressorTests : IDisposable
{
    private const uint Size = 64;

    private readonly GraphicsContext _graphics = new(
        Options.Create(new GraphicsOptions { Offscreen = true }),
        NullLogger<GraphicsContext>.Instance
    );
    private readonly TextureCompressor _compressor;

    public TextureCompressorTests() => _compressor = new TextureCompressor(_graphics);

    [Fact]
    public void Color_StaysClose_AndExactlyOpaque()
    {
        // a gradient, and a hard edge in the middle of a block
        var image = Draw(ImageKind.Color, (x, y) =>
            x < 30 ? [(byte)(x * 4), (byte)(y * 3), 90, 255] : [240, 170, 40, 255]
        );

        var decoded = CompressAndDecode(image);

        Assert.InRange(MeanError(image.Pixels, decoded, channels: 3), 0, 1.5);
        Assert.All(decoded.Chunk(4), pixel => Assert.Equal(255, pixel[3]));
    }

    [Fact]
    public void Color_BlackAndWhite_StayWhatTheyAre()
    {
        var image = Draw(ImageKind.Color, (x, _) => x < 30 ? [0, 0, 0, 255] : [255, 255, 255, 255]);

        var decoded = CompressAndDecode(image);

        // opaque blocks can only store odd values, so black is 1 instead of 0
        Assert.All(image.Pixels.Zip(decoded), pair =>
            Assert.InRange(Math.Abs(pair.First - pair.Second), 0, 1)
        );
    }

    [Fact]
    public void Normal_KeepsXAndY()
    {
        var image = Draw(ImageKind.Normal, (x, y) =>
            [(byte)(128 + 40 * Math.Sin(x * 0.3)), (byte)(100 + y), 230, 255]
        );

        var decoded = CompressAndDecode(image);

        Assert.InRange(MeanError(image.Pixels, decoded, channels: 2), 0, 1.5);
    }

    [Fact]
    public void Mipmaps_ShowTheSameImage_DownToOnePixel()
    {
        static byte[] Quarters(int x, int y, int half) =>
            [(byte)(x < half ? 0 : 200), (byte)(y < half ? 40 : 80), 120, 255];
        var image = Draw(ImageKind.Data, (x, y) => Quarters(x, y, 32));

        // 8 x 8 pixels: one block for each quarter
        var small = CompressAndDecode(image, level: 3);
        var average = CompressAndDecode(image, level: 6);

        byte[] expected = [.. Enumerable.Range(0, 64).SelectMany(i => Quarters(i % 8, i / 8, 4))];
        Assert.InRange(MeanError(expected, small, channels: 3), 0, 1);
        Assert.Equal(4, average.Length);
        Assert.InRange(MeanError([100, 60, 120], average, channels: 3), 0, 1.5);
    }

    [Fact]
    public void Images_OfDifferentSizes_FollowEachOther()
    {
        var large = Draw(ImageKind.Data, (_, _) => [10, 20, 30, 255]);
        var small = new DecodedImage([.. large.Pixels.Take(16 * 8 * 4)], 16, 8, ImageKind.Data);

        Assert.InRange(MeanError(large.Pixels, CompressAndDecode(large), 3), 0, 1);
        Assert.InRange(MeanError(small.Pixels, CompressAndDecode(small), 3), 0, 1);
        Assert.InRange(MeanError(large.Pixels, CompressAndDecode(large), 3), 0, 1);
    }

    public void Dispose()
    {
        _compressor.Dispose();
        _graphics.Dispose();
    }

    private static DecodedImage Draw(ImageKind kind, Func<int, int, byte[]> pixel) =>
        new(
            [
                .. Enumerable
                    .Range(0, (int)(Size * Size))
                    .SelectMany(i => pixel(i % (int)Size, i / (int)Size)),
            ],
            Size,
            Size,
            kind
        );

    private static double MeanError(byte[] expected, byte[] actual, int channels) =>
        expected
            .Zip(actual)
            .Where((_, i) => i % 4 < channels)
            .Average(pair => Math.Abs(pair.First - pair.Second));

    private byte[] CompressAndDecode(DecodedImage image, uint level = 0)
    {
        var device = _graphics.Device;
        var texture = (SDL_GPUTexture*)_compressor.Compress(image).Texture;
        var (width, height) = (image.Width >> (int)level, image.Height >> (int)level);
        var decoded = GpuUpload.CreateTexture(device, new([], width, height, image.Kind));
        var info = new SDL_GPUTransferBufferCreateInfo
        {
            usage = SDL_GPUTransferBufferUsage.SDL_GPU_TRANSFERBUFFERUSAGE_DOWNLOAD,
            size = width * height * 4,
        };
        var buffer = SDL_CreateGPUTransferBuffer(device, &info);
        var commands = SDL_AcquireGPUCommandBuffer(device);
        var blit = new SDL_GPUBlitInfo
        {
            source = new SDL_GPUBlitRegion
            {
                texture = texture,
                mip_level = level,
                w = width,
                h = height,
            },
            destination = new SDL_GPUBlitRegion
            {
                texture = decoded,
                w = width,
                h = height,
            },
            filter = SDL_GPUFilter.SDL_GPU_FILTER_NEAREST,
        };
        SDL_BlitGPUTexture(commands, &blit);
        var copy = SDL_BeginGPUCopyPass(commands);
        var source = new SDL_GPUTextureRegion
        {
            texture = decoded,
            w = width,
            h = height,
            d = 1,
        };
        var destination = new SDL_GPUTextureTransferInfo { transfer_buffer = buffer };
        SDL_DownloadFromGPUTexture(copy, &source, &destination);
        SDL_EndGPUCopyPass(copy);
        var fence = SDL_SubmitGPUCommandBufferAndAcquireFence(commands);
        SDL_WaitForGPUFences(device, true, &fence, 1);
        SDL_ReleaseGPUFence(device, fence);

        var pixels = SDL_MapGPUTransferBuffer(device, buffer, false);
        Assert.NotEqual(0, pixels);
        var result = new Span<byte>((void*)pixels, (int)info.size).ToArray();
        SDL_UnmapGPUTransferBuffer(device, buffer);
        SDL_ReleaseGPUTransferBuffer(device, buffer);
        SDL_ReleaseGPUTexture(device, decoded);
        SDL_ReleaseGPUTexture(device, texture);
        return result;
    }
}
