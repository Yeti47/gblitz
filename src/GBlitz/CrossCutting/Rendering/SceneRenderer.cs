using System.Numerics;
using System.Runtime.InteropServices;
using GBlitz.CrossCutting.Platform;
using SDL;
using static SDL.SDL3;

namespace GBlitz.CrossCutting.Rendering;

/// <summary>Draws scenes.</summary>
public interface ISceneRenderer
{
    /// <summary>Records everything needed to draw the scene into the frame.</summary>
    /// <param name="frame">The frame to draw into.</param>
    /// <param name="scene">What to draw.</param>
    void Draw(in Frame frame, in Scene scene);
}

/// <summary>
/// Forward renderer: a shadow map for the sun, then the lit scene in HDR with 4x MSAA, then tone mapping to
/// the frame's output.
/// </summary>
public sealed unsafe class SceneRenderer : ISceneRenderer, IDisposable
{
    /// <summary>The most copies of a model in one frame. F-Zero races have 30 machines.</summary>
    public const int MaxInstances = 64;

    // Late-morning sun from the front left; brightness relative to a sky of about 1.
    private static readonly Vector3 SunDirection = Vector3.Normalize(
        new Vector3(0.55f, 0.75f, 0.45f)
    );
    private static readonly Vector4 SunColor = new(3.4f, 3.15f, 2.8f, 0);

    private readonly SDL_GPUDevice* _device;
    private readonly Pipelines _pipelines;
    private readonly RenderTargets _targets;
    private readonly SDL_GPUBuffer* _instances;
    private readonly SDL_GPUTransferBuffer* _instanceStaging;
    private readonly SDL_GPUSampler* _materialSampler;
    private readonly SDL_GPUSampler* _shadowSampler;
    private readonly SDL_GPUSampler* _screenSampler;

    /// <summary>Creates the pipelines and render targets.</summary>
    /// <param name="graphics">The GPU device.</param>
    public SceneRenderer(GraphicsContext graphics)
    {
        _device = graphics.Device;
        _pipelines = new Pipelines(graphics);
        _targets = new RenderTargets(graphics);

        const uint instanceBytes = MaxInstances * 64; // a 4x4 float matrix each
        var buffer = new SDL_GPUBufferCreateInfo
        {
            usage = SDL_GPUBufferUsageFlags.SDL_GPU_BUFFERUSAGE_GRAPHICS_STORAGE_READ,
            size = instanceBytes,
        };
        _instances = SdlGuard.Check(
            SDL_CreateGPUBuffer(_device, &buffer),
            "create the instance buffer"
        );
        var staging = new SDL_GPUTransferBufferCreateInfo
        {
            usage = SDL_GPUTransferBufferUsage.SDL_GPU_TRANSFERBUFFERUSAGE_UPLOAD,
            size = instanceBytes,
        };
        _instanceStaging = SdlGuard.Check(
            SDL_CreateGPUTransferBuffer(_device, &staging),
            "create the instance upload buffer"
        );

        const SDL_GPUFilter linear = SDL_GPUFilter.SDL_GPU_FILTER_LINEAR;
        var material = new SDL_GPUSamplerCreateInfo
        {
            min_filter = linear,
            mag_filter = linear,
            mipmap_mode = SDL_GPUSamplerMipmapMode.SDL_GPU_SAMPLERMIPMAPMODE_LINEAR,
            enable_anisotropy = true,
            max_anisotropy = 8,
            max_lod = 16,
        };
        _materialSampler = SdlGuard.Check(
            SDL_CreateGPUSampler(_device, &material),
            "create the material sampler"
        );
        const SDL_GPUSamplerAddressMode clamp =
            SDL_GPUSamplerAddressMode.SDL_GPU_SAMPLERADDRESSMODE_CLAMP_TO_EDGE;
        var shadow = new SDL_GPUSamplerCreateInfo
        {
            min_filter = linear,
            mag_filter = linear,
            address_mode_u = clamp,
            address_mode_v = clamp,
            enable_compare = true,
            compare_op = SDL_GPUCompareOp.SDL_GPU_COMPAREOP_LESS_OR_EQUAL,
        };
        _shadowSampler = SdlGuard.Check(
            SDL_CreateGPUSampler(_device, &shadow),
            "create the shadow sampler"
        );
        var screen = new SDL_GPUSamplerCreateInfo
        {
            address_mode_u = clamp,
            address_mode_v = clamp,
        };
        _screenSampler = SdlGuard.Check(
            SDL_CreateGPUSampler(_device, &screen),
            "create the screen sampler"
        );
    }

    /// <inheritdoc />
    public void Draw(in Frame frame, in Scene scene)
    {
        ArgumentOutOfRangeException.ThrowIfGreaterThan(
            scene.Transforms.Length,
            MaxInstances,
            nameof(scene)
        );
        _targets.Resize(frame.Width, frame.Height);
        UploadInstances(frame.Commands, scene.Transforms);

        var sun = SunViewProjection(scene.ShadowRadius);
        DrawShadowMap(frame.Commands, scene, sun);
        DrawScene(frame, scene, sun);
        ToneMap(frame);
    }

    /// <inheritdoc />
    public void Dispose()
    {
        SDL_ReleaseGPUSampler(_device, _materialSampler);
        SDL_ReleaseGPUSampler(_device, _shadowSampler);
        SDL_ReleaseGPUSampler(_device, _screenSampler);
        SDL_ReleaseGPUTransferBuffer(_device, _instanceStaging);
        SDL_ReleaseGPUBuffer(_device, _instances);
        _targets.Dispose();
        _pipelines.Dispose();
    }

    private static Matrix4x4 SunViewProjection(float radius) =>
        Matrix4x4.CreateLookAt(SunDirection * radius * 2, Vector3.Zero, Vector3.UnitY)
        * Matrix4x4.CreateOrthographic(radius * 2, radius * 2, radius * 0.5f, radius * 3.5f);

    private void UploadInstances(SDL_GPUCommandBuffer* commands, ReadOnlySpan<Matrix4x4> transforms)
    {
        if (transforms.IsEmpty)
        {
            return;
        }

        var bytes = MemoryMarshal.AsBytes(transforms);
        // cycling hands out fresh memory while earlier frames still read the old one
        var mapped = SDL_MapGPUTransferBuffer(_device, _instanceStaging, true);
        SdlGuard.Check(mapped != 0, "write the instances");
        bytes.CopyTo(new Span<byte>((void*)mapped, bytes.Length));
        SDL_UnmapGPUTransferBuffer(_device, _instanceStaging);

        var copy = SDL_BeginGPUCopyPass(commands);
        var source = new SDL_GPUTransferBufferLocation { transfer_buffer = _instanceStaging };
        var destination = new SDL_GPUBufferRegion
        {
            buffer = _instances,
            size = (uint)bytes.Length,
        };
        SDL_UploadToGPUBuffer(copy, &source, &destination, true);
        SDL_EndGPUCopyPass(copy);
    }

    private void DrawShadowMap(SDL_GPUCommandBuffer* commands, in Scene scene, Matrix4x4 sun)
    {
        SDL_PushGPUVertexUniformData(commands, 0, (nint)(&sun), (uint)sizeof(Matrix4x4));
        var depth = DepthTarget(_targets.ShadowMap, SDL_GPUStoreOp.SDL_GPU_STOREOP_STORE);
        var pass = SDL_BeginGPURenderPass(commands, null, 0, &depth);
        SDL_BindGPUGraphicsPipeline(pass, _pipelines.Shadow);
        BindInstances(pass);
        foreach (ref readonly var mesh in scene.Model.Meshes)
        {
            if (!mesh.IsTransparent)
            {
                DrawGeometry(pass, mesh, scene.Transforms.Length);
            }
        }

        SDL_EndGPURenderPass(pass);
    }

    private void DrawScene(in Frame frame, in Scene scene, Matrix4x4 sun)
    {
        var commands = frame.Commands;
        var viewProjection = scene.Camera.ViewProjection((float)frame.Width / frame.Height);
        Matrix4x4.Invert(viewProjection, out var inverse);
        var uniforms = new SceneUniforms(
            sun,
            inverse,
            new Vector4(scene.Camera.Position, 1),
            new Vector4(SunDirection, 0),
            SunColor,
            new Vector4(
                1f / RenderTargets.ShadowMapSize,
                scene.ShadowRadius * 2 / RenderTargets.ShadowMapSize,
                0,
                0
            )
        );
        SDL_PushGPUVertexUniformData(commands, 0, (nint)(&viewProjection), (uint)sizeof(Matrix4x4));
        SDL_PushGPUFragmentUniformData(commands, 0, (nint)(&uniforms), (uint)sizeof(SceneUniforms));

        // the sky covers every pixel nothing else does, so the old colour needn't be cleared
        var color = new SDL_GPUColorTargetInfo
        {
            texture = _targets.Color,
            load_op = SDL_GPULoadOp.SDL_GPU_LOADOP_DONT_CARE,
            store_op = SDL_GPUStoreOp.SDL_GPU_STOREOP_RESOLVE,
            resolve_texture = _targets.Hdr,
            cycle = true,
            cycle_resolve_texture = true,
        };
        var depth = DepthTarget(_targets.Depth, SDL_GPUStoreOp.SDL_GPU_STOREOP_DONT_CARE);
        var pass = SDL_BeginGPURenderPass(commands, &color, 1, &depth);
        DrawMeshes(commands, pass, scene, isTransparent: false);

        var shadow = new SDL_GPUTextureSamplerBinding
        {
            texture = _targets.ShadowMap,
            sampler = _shadowSampler,
        };
        SDL_BindGPUGraphicsPipeline(pass, _pipelines.Ground);
        SDL_BindGPUFragmentSamplers(pass, 0, &shadow, 1);
        SDL_DrawGPUPrimitives(pass, 4, 1, 0, 0);

        SDL_BindGPUGraphicsPipeline(pass, _pipelines.Sky);
        SDL_DrawGPUPrimitives(pass, 3, 1, 0, 0);

        DrawMeshes(commands, pass, scene, isTransparent: true);
        SDL_EndGPURenderPass(pass);
    }

    private void DrawMeshes(
        SDL_GPUCommandBuffer* commands,
        SDL_GPURenderPass* pass,
        in Scene scene,
        bool isTransparent
    )
    {
        SDL_BindGPUGraphicsPipeline(
            pass,
            isTransparent ? _pipelines.Transparent : _pipelines.Opaque
        );
        BindInstances(pass);
        var samplers = stackalloc SDL_GPUTextureSamplerBinding[5];
        foreach (ref readonly var mesh in scene.Model.Meshes)
        {
            if (mesh.IsTransparent != isTransparent)
            {
                continue;
            }

            samplers[0] = new() { texture = mesh.BaseColor, sampler = _materialSampler };
            samplers[1] = new() { texture = mesh.Normal, sampler = _materialSampler };
            samplers[2] = new() { texture = mesh.Orm, sampler = _materialSampler };
            samplers[3] = new() { texture = mesh.Emissive, sampler = _materialSampler };
            samplers[4] = new() { texture = _targets.ShadowMap, sampler = _shadowSampler };
            SDL_BindGPUFragmentSamplers(pass, 0, samplers, 5);
            var material = mesh.Material;
            SDL_PushGPUFragmentUniformData(
                commands,
                1,
                (nint)(&material),
                (uint)sizeof(MaterialUniforms)
            );
            DrawGeometry(pass, mesh, scene.Transforms.Length);
        }
    }

    private void ToneMap(in Frame frame)
    {
        var color = new SDL_GPUColorTargetInfo
        {
            texture = frame.Output,
            load_op = SDL_GPULoadOp.SDL_GPU_LOADOP_DONT_CARE,
            store_op = SDL_GPUStoreOp.SDL_GPU_STOREOP_STORE,
        };
        var pass = SDL_BeginGPURenderPass(frame.Commands, &color, 1, null);
        SDL_BindGPUGraphicsPipeline(pass, _pipelines.Tonemap);
        var hdr = new SDL_GPUTextureSamplerBinding
        {
            texture = _targets.Hdr,
            sampler = _screenSampler,
        };
        SDL_BindGPUFragmentSamplers(pass, 0, &hdr, 1);
        SDL_DrawGPUPrimitives(pass, 3, 1, 0, 0);
        SDL_EndGPURenderPass(pass);
    }

    private void BindInstances(SDL_GPURenderPass* pass)
    {
        var instances = _instances;
        SDL_BindGPUVertexStorageBuffers(pass, 0, &instances, 1);
    }

    private static void DrawGeometry(SDL_GPURenderPass* pass, in GpuMesh mesh, int copies)
    {
        var vertices = new SDL_GPUBufferBinding { buffer = mesh.Vertices };
        var indices = new SDL_GPUBufferBinding { buffer = mesh.Indices };
        SDL_BindGPUVertexBuffers(pass, 0, &vertices, 1);
        SDL_BindGPUIndexBuffer(
            pass,
            &indices,
            SDL_GPUIndexElementSize.SDL_GPU_INDEXELEMENTSIZE_32BIT
        );
        SDL_DrawGPUIndexedPrimitives(pass, mesh.IndexCount, (uint)copies, 0, 0, 0);
    }

    private static SDL_GPUDepthStencilTargetInfo DepthTarget(
        SDL_GPUTexture* texture,
        SDL_GPUStoreOp store
    ) =>
        new()
        {
            texture = texture,
            clear_depth = 1,
            load_op = SDL_GPULoadOp.SDL_GPU_LOADOP_CLEAR,
            store_op = store,
            stencil_load_op = SDL_GPULoadOp.SDL_GPU_LOADOP_DONT_CARE,
            stencil_store_op = SDL_GPUStoreOp.SDL_GPU_STOREOP_DONT_CARE,
            cycle = true,
        };

    /// <summary>Matches <c>Scene</c> in scene.glsl.</summary>
    [StructLayout(LayoutKind.Sequential)]
    private readonly record struct SceneUniforms(
        Matrix4x4 ShadowMatrix,
        Matrix4x4 InverseViewProjection,
        Vector4 Eye,
        Vector4 SunDirection,
        Vector4 SunColor,
        Vector4 ShadowTexel
    );
}
