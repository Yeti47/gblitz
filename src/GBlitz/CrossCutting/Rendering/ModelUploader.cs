using System.Numerics;
using System.Runtime.InteropServices;
using GBlitz.CrossCutting.Models;
using GBlitz.CrossCutting.Platform;
using SDL;
using static SDL.SDL3;

namespace GBlitz.CrossCutting.Rendering;

/// <summary>Copies models from main memory to the GPU.</summary>
public interface IModelUploader
{
    /// <summary>Uploads a model. Slow (decodes images): do it while loading, not during a race.</summary>
    /// <param name="model">The model.</param>
    /// <returns>The uploaded model; the caller disposes it.</returns>
    GpuModel Upload(ModelData model);
}

/// <inheritdoc />
/// <param name="graphics">The GPU device.</param>
public sealed unsafe class ModelUploader(GraphicsContext graphics) : IModelUploader
{
    private const int BytesPerPixel = 4;

    // Stand-ins for missing images: neutral when multiplied, and a normal pointing straight out.
    private static readonly byte[] White = [255, 255, 255, 255];
    private static readonly byte[] FlatNormal = [128, 128, 255, 255];

    /// <inheritdoc />
    public GpuModel Upload(ModelData model)
    {
        // Decoding a 4K PNG takes far longer than uploading it, so decode all of them at once.
        var images = model
            .Meshes.SelectMany(mesh =>
                new[]
                {
                    new ImageSource(mesh.Material.BaseColorImage, White, IsColor: true),
                    new ImageSource(mesh.Material.NormalImage, FlatNormal, IsColor: false),
                    new ImageSource(mesh.Material.OrmImage, White, IsColor: false),
                    new ImageSource(mesh.Material.EmissiveImage, White, IsColor: true),
                }
            )
            .AsParallel()
            .AsOrdered()
            .Select(Decode)
            .ToArray();

        var commands = SdlGuard.Check(
            SDL_AcquireGPUCommandBuffer(graphics.Device),
            "start the upload"
        );
        var copy = SDL_BeginGPUCopyPass(commands);
        var textures = images.Select(image => (nint)UploadTexture(copy, image)).ToArray();
        var meshes = model
            .Meshes.Select((mesh, i) => UploadMesh(copy, mesh, textures.AsSpan(i * 4, 4)))
            .ToArray();
        SDL_EndGPUCopyPass(copy);
        for (var i = 0; i < images.Length; i++)
        {
            if (images[i].MipLevels > 1)
            {
                SDL_GenerateMipmapsForGPUTexture(commands, (SDL_GPUTexture*)textures[i]);
            }
        }

        SdlGuard.Check(SDL_SubmitGPUCommandBuffer(commands), "upload the model");

        // a full mip chain adds a third
        var textureBytes = images.Sum(image =>
            image.Pixels.LongLength * (image.MipLevels > 1 ? 4 : 3) / 3
        );
        return new GpuModel(graphics, meshes, textureBytes);
    }

    private static DecodedImage Decode(ImageSource source)
    {
        if (source.File.IsEmpty)
        {
            return new DecodedImage(source.Fallback, 1, 1, source.IsColor);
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

            var image = new DecodedImage(
                pixels,
                (uint)surface->w,
                (uint)surface->h,
                source.IsColor
            );
            SDL_DestroySurface(surface);
            return image;
        }
    }

    private SDL_GPUTexture* UploadTexture(SDL_GPUCopyPass* copy, DecodedImage image)
    {
        var info = new SDL_GPUTextureCreateInfo
        {
            type = SDL_GPUTextureType.SDL_GPU_TEXTURETYPE_2D,
            format = image.IsColor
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
        var texture = SdlGuard.Check(
            SDL_CreateGPUTexture(graphics.Device, &info),
            "create a texture"
        );
        var staging = Stage<byte>(image.Pixels);
        var source = new SDL_GPUTextureTransferInfo { transfer_buffer = staging };
        var destination = new SDL_GPUTextureRegion
        {
            texture = texture,
            w = image.Width,
            h = image.Height,
            d = 1,
        };
        SDL_UploadToGPUTexture(copy, &source, &destination, false);
        SDL_ReleaseGPUTransferBuffer(graphics.Device, staging); // freed once the copy is done
        return texture;
    }

    private GpuMesh UploadMesh(SDL_GPUCopyPass* copy, MeshData mesh, ReadOnlySpan<nint> textures)
    {
        var material = mesh.Material;
        return new GpuMesh
        {
            Vertices = UploadBuffer<Vertex>(
                copy,
                mesh.Vertices,
                SDL_GPUBufferUsageFlags.SDL_GPU_BUFFERUSAGE_VERTEX
            ),
            Indices = UploadBuffer<uint>(
                copy,
                mesh.Indices,
                SDL_GPUBufferUsageFlags.SDL_GPU_BUFFERUSAGE_INDEX
            ),
            IndexCount = (uint)mesh.Indices.Length,
            BaseColor = (SDL_GPUTexture*)textures[0],
            Normal = (SDL_GPUTexture*)textures[1],
            Orm = (SDL_GPUTexture*)textures[2],
            Emissive = (SDL_GPUTexture*)textures[3],
            Material = new MaterialUniforms(
                material.BaseColor,
                new Vector4(material.Emissive, 0),
                new Vector4(material.Metallic, material.Roughness, 0, 0)
            ),
            IsTransparent = material.IsTransparent,
        };
    }

    private SDL_GPUBuffer* UploadBuffer<T>(
        SDL_GPUCopyPass* copy,
        ReadOnlySpan<T> data,
        SDL_GPUBufferUsageFlags usage
    )
        where T : unmanaged
    {
        var size = (uint)(data.Length * sizeof(T));
        var info = new SDL_GPUBufferCreateInfo { usage = usage, size = size };
        var buffer = SdlGuard.Check(SDL_CreateGPUBuffer(graphics.Device, &info), "create a buffer");
        var staging = Stage(data);
        var source = new SDL_GPUTransferBufferLocation { transfer_buffer = staging };
        var destination = new SDL_GPUBufferRegion { buffer = buffer, size = size };
        SDL_UploadToGPUBuffer(copy, &source, &destination, false);
        SDL_ReleaseGPUTransferBuffer(graphics.Device, staging);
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
            SDL_CreateGPUTransferBuffer(graphics.Device, &info),
            "create an upload buffer"
        );
        var mapped = SDL_MapGPUTransferBuffer(graphics.Device, staging, false);
        SdlGuard.Check(mapped != 0, "write to an upload buffer");
        bytes.CopyTo(new Span<byte>((void*)mapped, bytes.Length));
        SDL_UnmapGPUTransferBuffer(graphics.Device, staging);
        return staging;
    }

    private readonly record struct ImageSource(
        ReadOnlyMemory<byte> File,
        byte[] Fallback,
        bool IsColor
    );

    private readonly record struct DecodedImage(
        byte[] Pixels,
        uint Width,
        uint Height,
        bool IsColor
    )
    {
        public uint MipLevels => (uint)BitOperations.Log2(Math.Max(Width, Height)) + 1;
    }
}
