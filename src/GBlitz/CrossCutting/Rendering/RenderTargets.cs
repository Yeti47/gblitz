using GBlitz.CrossCutting.Platform;
using SDL;
using static SDL.SDL3;

namespace GBlitz.CrossCutting.Rendering;

/// <summary>The intermediate images of a frame. The screen-sized ones follow the output's size.</summary>
internal sealed unsafe class RenderTargets : IDisposable
{
    public const uint ShadowMapSize = 2048; // about 6 cm a texel around a glider in a race

    /// <summary>Sizes of the bloom, each half of the one before, starting with half the output's.</summary>
    public const int BloomLevels = 6;

    /// <summary>Size of the pictures on screens in the scene. Small, because they are far away or rushing past.</summary>
    public const uint FeedWidth = 640;

    public const uint FeedHeight = 360;

    private readonly nint[] _bloom = new nint[BloomLevels];
    private readonly nint[] _feeds = new nint[2];

    private readonly SDL_GPUDevice* _device;
    private uint _width;
    private uint _height;

    public RenderTargets(GraphicsContext graphics)
    {
        _device = graphics.Device;
        ShadowMap = Create(
            ShadowMapSize,
            ShadowMapSize,
            Pipelines.ShadowFormat,
            SDL_GPUTextureUsageFlags.SDL_GPU_TEXTUREUSAGE_DEPTH_STENCIL_TARGET
                | SDL_GPUTextureUsageFlags.SDL_GPU_TEXTUREUSAGE_SAMPLER
        );
        FeedColor = Create(
            FeedWidth,
            FeedHeight,
            Pipelines.HdrFormat,
            SDL_GPUTextureUsageFlags.SDL_GPU_TEXTUREUSAGE_COLOR_TARGET,
            Pipelines.SampleCount
        );
        FeedDepth = Create(
            FeedWidth,
            FeedHeight,
            Pipelines.DepthFormat,
            SDL_GPUTextureUsageFlags.SDL_GPU_TEXTUREUSAGE_DEPTH_STENCIL_TARGET,
            Pipelines.SampleCount
        );
        // two, so that screens in a new picture can show the last one
        for (var i = 0; i < _feeds.Length; i++)
        {
            _feeds[i] = (nint)Create(
                FeedWidth,
                FeedHeight,
                Pipelines.HdrFormat,
                SDL_GPUTextureUsageFlags.SDL_GPU_TEXTUREUSAGE_COLOR_TARGET
                    | SDL_GPUTextureUsageFlags.SDL_GPU_TEXTUREUSAGE_SAMPLER
            );
        }
    }

    public SDL_GPUTexture* FeedColor { get; }

    public SDL_GPUTexture* FeedDepth { get; }

    public SDL_GPUTexture* Feed(int index) => (SDL_GPUTexture*)_feeds[index];

    public SDL_GPUTexture* ShadowMap { get; }

    /// <summary>Multisampled scene colour, resolved into <see cref="Hdr"/>.</summary>
    public SDL_GPUTexture* Color { get; private set; }

    public SDL_GPUTexture* Depth { get; private set; }

    public SDL_GPUTexture* Hdr { get; private set; }

    public SDL_GPUTexture* Bloom(int level) => (SDL_GPUTexture*)_bloom[level];

    /// <summary>Recreates the screen-sized images if the output's size changed.</summary>
    public void Resize(uint width, uint height)
    {
        if (width == _width && height == _height)
        {
            return;
        }

        ReleaseScreenImages();
        (_width, _height) = (width, height);
        const SDL_GPUTextureUsageFlags colorTarget =
            SDL_GPUTextureUsageFlags.SDL_GPU_TEXTUREUSAGE_COLOR_TARGET;
        Color = Create(width, height, Pipelines.HdrFormat, colorTarget, Pipelines.SampleCount);
        Depth = Create(
            width,
            height,
            Pipelines.DepthFormat,
            SDL_GPUTextureUsageFlags.SDL_GPU_TEXTUREUSAGE_DEPTH_STENCIL_TARGET,
            Pipelines.SampleCount
        );
        Hdr = Create(
            width,
            height,
            Pipelines.HdrFormat,
            colorTarget | SDL_GPUTextureUsageFlags.SDL_GPU_TEXTUREUSAGE_SAMPLER
        );
        for (var level = 0; level < BloomLevels; level++)
        {
            _bloom[level] = (nint)Create(
                Math.Max(width >> (level + 1), 1),
                Math.Max(height >> (level + 1), 1),
                Pipelines.HdrFormat,
                colorTarget | SDL_GPUTextureUsageFlags.SDL_GPU_TEXTUREUSAGE_SAMPLER
            );
        }
    }

    public void Dispose()
    {
        ReleaseScreenImages();
        SDL_ReleaseGPUTexture(_device, ShadowMap);
        SDL_ReleaseGPUTexture(_device, FeedColor);
        SDL_ReleaseGPUTexture(_device, FeedDepth);
        foreach (var feed in _feeds)
        {
            SDL_ReleaseGPUTexture(_device, (SDL_GPUTexture*)feed);
        }
    }

    private void ReleaseScreenImages()
    {
        // SDL accepts null here, and delays the release until the GPU is done with the image
        SDL_ReleaseGPUTexture(_device, Color);
        SDL_ReleaseGPUTexture(_device, Depth);
        SDL_ReleaseGPUTexture(_device, Hdr);
        foreach (var level in _bloom)
        {
            SDL_ReleaseGPUTexture(_device, (SDL_GPUTexture*)level);
        }
    }

    private SDL_GPUTexture* Create(
        uint width,
        uint height,
        SDL_GPUTextureFormat format,
        SDL_GPUTextureUsageFlags usage,
        SDL_GPUSampleCount samples = SDL_GPUSampleCount.SDL_GPU_SAMPLECOUNT_1
    )
    {
        var info = new SDL_GPUTextureCreateInfo
        {
            type = SDL_GPUTextureType.SDL_GPU_TEXTURETYPE_2D,
            format = format,
            usage = usage,
            width = width,
            height = height,
            layer_count_or_depth = 1,
            num_levels = 1,
            sample_count = samples,
        };
        return SdlGuard.Check(SDL_CreateGPUTexture(_device, &info), "create a render target");
    }
}
