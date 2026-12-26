using System.Runtime.InteropServices;
using GBlitz.CrossCutting.Platform;
using SDL;
using static SDL.SDL3;

namespace GBlitz.CrossCutting.Rendering;

/// <summary>A storage buffer for vertex shaders that is written anew in every frame.</summary>
internal sealed unsafe class DynamicBuffer : IDisposable
{
    private readonly SDL_GPUDevice* _device;
    private readonly SDL_GPUTransferBuffer* _staging;

    public DynamicBuffer(SDL_GPUDevice* device, uint bytes)
    {
        _device = device;
        var buffer = new SDL_GPUBufferCreateInfo
        {
            usage = SDL_GPUBufferUsageFlags.SDL_GPU_BUFFERUSAGE_GRAPHICS_STORAGE_READ,
            size = bytes,
        };
        Buffer = SdlGuard.Check(SDL_CreateGPUBuffer(device, &buffer), "create a dynamic buffer");
        var staging = new SDL_GPUTransferBufferCreateInfo
        {
            usage = SDL_GPUTransferBufferUsage.SDL_GPU_TRANSFERBUFFERUSAGE_UPLOAD,
            size = bytes,
        };
        _staging = SdlGuard.Check(
            SDL_CreateGPUTransferBuffer(device, &staging),
            "create an upload buffer"
        );
    }

    public SDL_GPUBuffer* Buffer { get; }

    /// <summary>Replaces the content. Has to happen outside of any pass.</summary>
    public void Write<T>(SDL_GPUCommandBuffer* commands, ReadOnlySpan<T> data)
        where T : unmanaged
    {
        if (data.IsEmpty)
        {
            return;
        }

        var bytes = MemoryMarshal.AsBytes(data);
        // cycling hands out fresh memory while earlier frames still read the old one
        var mapped = SDL_MapGPUTransferBuffer(_device, _staging, true);
        SdlGuard.Check(mapped != 0, "write to a dynamic buffer");
        bytes.CopyTo(new Span<byte>((void*)mapped, bytes.Length));
        SDL_UnmapGPUTransferBuffer(_device, _staging);

        var copy = SDL_BeginGPUCopyPass(commands);
        var source = new SDL_GPUTransferBufferLocation { transfer_buffer = _staging };
        var destination = new SDL_GPUBufferRegion { buffer = Buffer, size = (uint)bytes.Length };
        SDL_UploadToGPUBuffer(copy, &source, &destination, true);
        SDL_EndGPUCopyPass(copy);
    }

    public void Dispose()
    {
        SDL_ReleaseGPUTransferBuffer(_device, _staging);
        SDL_ReleaseGPUBuffer(_device, Buffer);
    }
}
