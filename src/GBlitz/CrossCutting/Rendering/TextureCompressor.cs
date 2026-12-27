using System.Runtime.InteropServices;
using GBlitz.CrossCutting.Platform;
using SDL;
using static SDL.SDL3;

namespace GBlitz.CrossCutting.Rendering;

/// <summary>
/// Turns images into textures that take a quarter of the memory, in formats that the GPU reads directly. The GPU does the
/// work while loading, so the image files stay small, and no tools are needed to make them.
/// </summary>
/// <remarks>
/// SDL never returns GPU memory to the system, and fills gaps with whatever comes next. Creating and releasing temporary
/// textures for every image would therefore take up more memory than the compression saves. That is why one image is
/// compressed after the other, with the same temporary resources.
/// </remarks>
internal sealed unsafe class TextureCompressor : IDisposable
{
    private const uint BlockSize = 4; // texels, in both directions
    private const uint BlockBytes = 16;
    private const uint GroupSize = 8; // blocks, in both directions; see compress.comp

    private readonly SDL_GPUDevice* _device;
    private readonly SDL_GPUComputePipeline* _pipeline;
    private readonly SDL_GPUSampler* _sampler;
    private readonly Dictionary<ImageKind, nint> _originals = []; // textures of the current size
    private (uint Width, uint Height) _size;
    private SDL_GPUBuffer* _blocks;
    private SDL_GPUTransferBuffer* _pixelUpload;
    private SDL_GPUTransferBuffer* _blockDownload;
    private SDL_GPUTransferBuffer* _blockUpload;

    public TextureCompressor(GraphicsContext graphics)
    {
        _device = graphics.Device;
        IsSupported = Enum.GetValues<ImageKind>()
            .All(kind =>
                SDL_GPUTextureSupportsFormat(
                    _device,
                    FormatOf(kind),
                    SDL_GPUTextureType.SDL_GPU_TEXTURETYPE_2D,
                    SDL_GPUTextureUsageFlags.SDL_GPU_TEXTUREUSAGE_SAMPLER
                )
            );
        var code = Pipelines.ReadShader("compress.comp");
        fixed (byte* codePointer = code)
        fixed (byte* entryPoint = "main\0"u8)
        {
            var info = new SDL_GPUComputePipelineCreateInfo
            {
                code = codePointer,
                code_size = (nuint)code.Length,
                entrypoint = entryPoint,
                format = SDL_GPUShaderFormat.SDL_GPU_SHADERFORMAT_SPIRV,
                num_samplers = 1,
                num_readwrite_storage_buffers = 1,
                num_uniform_buffers = 1,
                threadcount_x = GroupSize,
                threadcount_y = GroupSize,
                threadcount_z = 1,
            };
            _pipeline = SdlGuard.Check(
                SDL_CreateGPUComputePipeline(_device, &info),
                "create the pipeline for compress.comp"
            );
        }

        var sampler = new SDL_GPUSamplerCreateInfo(); // the shader reads single texels
        _sampler = SdlGuard.Check(SDL_CreateGPUSampler(_device, &sampler), "create a sampler");
    }

    /// <summary>Whether the GPU can read the compressed formats. Desktop GPUs have been able to for many years.</summary>
    public bool IsSupported { get; }

    /// <summary>Compresses an image, and waits until that is done.</summary>
    /// <param name="image">The image.</param>
    /// <returns>Its texture, with mipmaps. The caller releases it.</returns>
    public CompressedTexture Compress(DecodedImage image)
    {
        var mips = MipsOf(image);
        var size = (mips[^1].FirstBlock + mips[^1].Blocks) * BlockBytes;
        if (_size != (image.Width, image.Height))
        {
            ReleaseBuffers();
            CreateBuffers(image, size);
        }

        WriteBlocks(image, mips, size);
        // SDL can't copy from a buffer to a texture on the GPU, so the blocks take a detour through main memory
        var blocks = SDL_MapGPUTransferBuffer(_device, _blockDownload, false);
        SdlGuard.Check(blocks != 0, "read a compressed texture");
        Fill(_blockUpload, new ReadOnlySpan<byte>((void*)blocks, (int)size));
        SDL_UnmapGPUTransferBuffer(_device, _blockDownload);
        return new CompressedTexture((nint)CreateTexture(image, mips), size);
    }

    /// <inheritdoc />
    public void Dispose()
    {
        ReleaseBuffers();
        SDL_ReleaseGPUComputePipeline(_device, _pipeline);
        SDL_ReleaseGPUSampler(_device, _sampler);
    }

    private static Mip[] MipsOf(DecodedImage image)
    {
        var mips = new Mip[image.MipLevels];
        var next = 0u;
        for (var level = 0; level < mips.Length; level++)
        {
            mips[level] = new Mip(
                (uint)level,
                Math.Max(1, image.Width >> level),
                Math.Max(1, image.Height >> level),
                next
            );
            next += mips[level].Blocks;
        }

        return mips;
    }

    private static SDL_GPUTextureFormat FormatOf(ImageKind kind) =>
        kind switch
        {
            ImageKind.Color => SDL_GPUTextureFormat.SDL_GPU_TEXTUREFORMAT_BC7_RGBA_UNORM_SRGB,
            ImageKind.Normal => SDL_GPUTextureFormat.SDL_GPU_TEXTUREFORMAT_BC5_RG_UNORM,
            _ => SDL_GPUTextureFormat.SDL_GPU_TEXTUREFORMAT_BC7_RGBA_UNORM,
        };

    private void CreateBuffers(DecodedImage image, uint size)
    {
        _size = (image.Width, image.Height);
        var info = new SDL_GPUBufferCreateInfo
        {
            usage = SDL_GPUBufferUsageFlags.SDL_GPU_BUFFERUSAGE_COMPUTE_STORAGE_WRITE,
            size = size,
        };
        _blocks = SdlGuard.Check(SDL_CreateGPUBuffer(_device, &info), "create a buffer");
        _pixelUpload = CreateTransferBuffer(
            SDL_GPUTransferBufferUsage.SDL_GPU_TRANSFERBUFFERUSAGE_UPLOAD,
            (uint)image.Pixels.Length
        );
        _blockDownload = CreateTransferBuffer(
            SDL_GPUTransferBufferUsage.SDL_GPU_TRANSFERBUFFERUSAGE_DOWNLOAD,
            size
        );
        _blockUpload = CreateTransferBuffer(
            SDL_GPUTransferBufferUsage.SDL_GPU_TRANSFERBUFFERUSAGE_UPLOAD,
            size
        );
    }

    private void ReleaseBuffers()
    {
        foreach (var texture in _originals.Values)
        {
            SDL_ReleaseGPUTexture(_device, (SDL_GPUTexture*)texture);
        }

        _originals.Clear();
        SDL_ReleaseGPUBuffer(_device, _blocks);
        SDL_ReleaseGPUTransferBuffer(_device, _pixelUpload);
        SDL_ReleaseGPUTransferBuffer(_device, _blockDownload);
        SDL_ReleaseGPUTransferBuffer(_device, _blockUpload);
    }

    /// <summary>The texture for an image before it is compressed.</summary>
    private SDL_GPUTexture* OriginalFor(DecodedImage image)
    {
        // colours need one of their own, because the GPU has to average them as light
        var kind = image.Kind == ImageKind.Color ? ImageKind.Color : ImageKind.Data;
        if (!_originals.TryGetValue(kind, out var texture))
        {
            texture = (nint)GpuUpload.CreateTexture(_device, image);
            _originals.Add(kind, texture);
        }

        return (SDL_GPUTexture*)texture;
    }

    /// <summary>Compresses an image into the download buffer.</summary>
    private void WriteBlocks(DecodedImage image, Mip[] mips, uint size)
    {
        var original = OriginalFor(image);
        Fill(_pixelUpload, image.Pixels);
        var commands = SdlGuard.Check(
            SDL_AcquireGPUCommandBuffer(_device),
            "start compressing a texture"
        );
        var copy = SDL_BeginGPUCopyPass(commands);
        var pixels = new SDL_GPUTextureTransferInfo { transfer_buffer = _pixelUpload };
        var region = new SDL_GPUTextureRegion
        {
            texture = original,
            w = image.Width,
            h = image.Height,
            d = 1,
        };
        SDL_UploadToGPUTexture(copy, &pixels, &region, false);
        SDL_EndGPUCopyPass(copy);
        SDL_GenerateMipmapsForGPUTexture(commands, original);

        var output = new SDL_GPUStorageBufferReadWriteBinding { buffer = _blocks };
        var pass = SDL_BeginGPUComputePass(commands, null, 0, &output, 1);
        SDL_BindGPUComputePipeline(pass, _pipeline);
        var input = new SDL_GPUTextureSamplerBinding { texture = original, sampler = _sampler };
        SDL_BindGPUComputeSamplers(pass, 0, &input, 1);
        foreach (var mip in mips)
        {
            var job = new Job(mip.Level, mip.FirstBlock, (uint)image.Kind);
            SDL_PushGPUComputeUniformData(commands, 0, (nint)(&job), (uint)sizeof(Job));
            SDL_DispatchGPUCompute(
                pass,
                (mip.BlocksWide + GroupSize - 1) / GroupSize,
                (mip.BlocksHigh + GroupSize - 1) / GroupSize,
                1
            );
        }

        SDL_EndGPUComputePass(pass);
        copy = SDL_BeginGPUCopyPass(commands);
        var source = new SDL_GPUBufferRegion { buffer = _blocks, size = size };
        var destination = new SDL_GPUTransferBufferLocation { transfer_buffer = _blockDownload };
        SDL_DownloadFromGPUBuffer(copy, &source, &destination);
        SDL_EndGPUCopyPass(copy);

        // This also waits for the previous image's last upload, so all buffers are free again.
        var fence = SdlGuard.Check(
            SDL_SubmitGPUCommandBufferAndAcquireFence(commands),
            "compress a texture"
        );
        SdlGuard.Check(SDL_WaitForGPUFences(_device, true, &fence, 1), "wait for the GPU");
        SDL_ReleaseGPUFence(_device, fence);
    }

    /// <summary>Creates a texture from the blocks in the upload buffer.</summary>
    private SDL_GPUTexture* CreateTexture(DecodedImage image, Mip[] mips)
    {
        var info = new SDL_GPUTextureCreateInfo
        {
            type = SDL_GPUTextureType.SDL_GPU_TEXTURETYPE_2D,
            format = FormatOf(image.Kind),
            usage = SDL_GPUTextureUsageFlags.SDL_GPU_TEXTUREUSAGE_SAMPLER,
            width = image.Width,
            height = image.Height,
            layer_count_or_depth = 1,
            num_levels = image.MipLevels,
        };
        var texture = SdlGuard.Check(SDL_CreateGPUTexture(_device, &info), "create a texture");
        var commands = SdlGuard.Check(SDL_AcquireGPUCommandBuffer(_device), "start an upload");
        var copy = SDL_BeginGPUCopyPass(commands);
        foreach (var mip in mips)
        {
            var source = new SDL_GPUTextureTransferInfo
            {
                transfer_buffer = _blockUpload,
                offset = mip.FirstBlock * BlockBytes,
            };
            var destination = new SDL_GPUTextureRegion
            {
                texture = texture,
                mip_level = mip.Level,
                w = mip.Width,
                h = mip.Height,
                d = 1,
            };
            SDL_UploadToGPUTexture(copy, &source, &destination, false);
        }

        SDL_EndGPUCopyPass(copy);
        SdlGuard.Check(SDL_SubmitGPUCommandBuffer(commands), "submit an upload");
        return texture;
    }

    private void Fill(SDL_GPUTransferBuffer* buffer, ReadOnlySpan<byte> bytes)
    {
        var target = SDL_MapGPUTransferBuffer(_device, buffer, false);
        SdlGuard.Check(target != 0, "write to an upload buffer");
        bytes.CopyTo(new Span<byte>((void*)target, bytes.Length));
        SDL_UnmapGPUTransferBuffer(_device, buffer);
    }

    private SDL_GPUTransferBuffer* CreateTransferBuffer(SDL_GPUTransferBufferUsage usage, uint size)
    {
        var info = new SDL_GPUTransferBufferCreateInfo { usage = usage, size = size };
        return SdlGuard.Check(
            SDL_CreateGPUTransferBuffer(_device, &info),
            "create a buffer for textures"
        );
    }

    /// <summary>A mip level, and where its blocks are.</summary>
    private readonly record struct Mip(uint Level, uint Width, uint Height, uint FirstBlock)
    {
        public uint BlocksWide => (Width + BlockSize - 1) / BlockSize;

        public uint BlocksHigh => (Height + BlockSize - 1) / BlockSize;

        public uint Blocks => BlocksWide * BlocksHigh;
    }

    /// <summary>Matches <c>Job</c> in compress.comp.</summary>
    [StructLayout(LayoutKind.Sequential)]
    private readonly record struct Job(uint Level, uint FirstBlock, uint Format);
}

/// <summary>A texture, and the memory it takes.</summary>
internal readonly record struct CompressedTexture(nint Texture, long Bytes);
