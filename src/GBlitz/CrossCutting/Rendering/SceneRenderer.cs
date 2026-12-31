using System.Numerics;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using GBlitz.CrossCutting.Platform;
using GBlitz.CrossCutting.Rendering.Hud;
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
/// the frame's output, and the HUD on top.
/// </summary>
public sealed unsafe class SceneRenderer : ISceneRenderer, IDisposable
{
    /// <summary>The most models in one frame, counting every copy.</summary>
    public const int MaxInstances = 3072;

    /// <summary>The most lamps in one frame. As many as in scene.glsl.</summary>
    public const int MaxLamps = 16;

    // as in scene.glsl
    private const int LampsPerGroup = 4;

    // The shadow map knows nothing about the blocks. Half of them still cast about the same shadow as all.
    private const float MaxShadowDissolved = 0.5f;

    // the haze has swallowed the ground well before its edge
    private const float GroundHalfSize = 6000;

    private const float BloomThreshold = 1.1f; // a white surface in full light stays below

    // of the image's height; longer streaks would show the individual samples
    private const float MaxBlur = 0.06f;

    // the ordinary surfaces of a view, sorted by how far they are; kept, so that a frame allocates nothing
    private (int Model, int Mesh)[] _order = new (int, int)[256];
    private float[] _distances = new float[256];

    private readonly SDL_GPUDevice* _device;
    private readonly Pipelines _pipelines;
    private readonly RenderTargets _targets;
    private readonly DynamicBuffer _instances;
    private readonly DynamicBuffer _hudQuads;
    private readonly SDL_GPUTexture* _hudAtlas;
    private readonly SDL_GPUSampler* _materialSampler;
    private readonly SDL_GPUSampler* _shadowSampler;
    private readonly SDL_GPUSampler* _screenSampler;
    private readonly SDL_GPUSampler* _blurSampler;
    private int _feed; // the newest picture for the screens
    private bool _hasFeed;

    /// <summary>Creates the pipelines and render targets.</summary>
    /// <param name="graphics">The GPU device.</param>
    /// <param name="font">The HUD's characters.</param>
    public SceneRenderer(GraphicsContext graphics, HudFont font)
    {
        _device = graphics.Device;
        _pipelines = new Pipelines(graphics);
        _targets = new RenderTargets(graphics);

        _instances = new DynamicBuffer(_device, MaxInstances * (uint)sizeof(Matrix4x4));
        _hudQuads = new DynamicBuffer(_device, HudCanvas.MaxQuads * (uint)sizeof(HudQuad));
        var upload = new GpuUpload(graphics.Device);
        _hudAtlas = upload.Texture(
            GpuUpload.Decode(new ImageSource(font.Atlas, [], ImageKind.Data))
        );
        upload.Submit();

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
        var blur = new SDL_GPUSamplerCreateInfo
        {
            min_filter = linear,
            mag_filter = linear,
            address_mode_u = clamp,
            address_mode_v = clamp,
        };
        _blurSampler = SdlGuard.Check(
            SDL_CreateGPUSampler(_device, &blur),
            "create the blur sampler"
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
        ArgumentOutOfRangeException.ThrowIfGreaterThan(scene.Lamps.Length, MaxLamps, nameof(scene));
        _targets.Resize(frame.Width, frame.Height);
        _instances.Write(frame.Commands, scene.Transforms);
        _hudQuads.Write(frame.Commands, scene.Hud);

        var sun = SunViewProjection(
            scene.Atmosphere.SunDirection,
            scene.ShadowCenter,
            scene.ShadowRadius
        );
        DrawShadowMap(frame.Commands, scene, sun);
        if (scene.Feed is { } feed)
        {
            var next = 1 - _feed;
            var into = new SceneTarget
            {
                Color = _targets.FeedColor,
                Depth = _targets.FeedDepth,
                Resolved = _targets.Feed(next),
                Width = RenderTargets.FeedWidth,
                Height = RenderTargets.FeedHeight,
            };
            DrawScene(frame.Commands, scene, feed, sun, into);
            (_feed, _hasFeed) = (next, true);
        }

        var picture = new SceneTarget
        {
            Color = _targets.Color,
            Depth = _targets.Depth,
            Resolved = _targets.Hdr,
            Width = frame.Width,
            Height = frame.Height,
        };
        DrawScene(frame.Commands, scene, scene.Camera, sun, picture);
        if (scene.Bloom > 0)
        {
            DrawBloom(frame.Commands);
        }

        FinishImage(frame, scene);
    }

    /// <inheritdoc />
    public void Dispose()
    {
        SDL_ReleaseGPUSampler(_device, _materialSampler);
        SDL_ReleaseGPUSampler(_device, _shadowSampler);
        SDL_ReleaseGPUSampler(_device, _screenSampler);
        SDL_ReleaseGPUSampler(_device, _blurSampler);
        SDL_ReleaseGPUTexture(_device, _hudAtlas);
        _instances.Dispose();
        _hudQuads.Dispose();
        _targets.Dispose();
        _pipelines.Dispose();
    }

    private static Matrix4x4 SunViewProjection(Vector3 direction, Vector3 center, float radius)
    {
        // Moving in whole texels keeps the shadows' edges still while the area follows the camera.
        var texel = radius * 2 / RenderTargets.ShadowMapSize;
        var toSun = Matrix4x4.CreateLookAt(Vector3.Zero, -direction, Vector3.UnitY);
        var seen = Vector3.Transform(center, toSun);
        seen.X = MathF.Round(seen.X / texel) * texel;
        seen.Y = MathF.Round(seen.Y / texel) * texel;
        return toSun
            * Matrix4x4.CreateTranslation(-seen - Vector3.UnitZ * radius * 2)
            * Matrix4x4.CreateOrthographic(radius * 2, radius * 2, radius * 0.5f, radius * 3.5f);
    }

    private void DrawShadowMap(SDL_GPUCommandBuffer* commands, in Scene scene, Matrix4x4 sun)
    {
        SDL_PushGPUVertexUniformData(commands, 0, (nint)(&sun), (uint)sizeof(Matrix4x4));
        var depth = DepthTarget(_targets.ShadowMap, 1, SDL_GPUStoreOp.SDL_GPU_STOREOP_STORE);
        var pass = SDL_BeginGPURenderPass(commands, null, 0, &depth);
        SDL_BindGPUGraphicsPipeline(pass, _pipelines.Shadow);
        BindInstances(pass);
        var lit = new ViewVolume(sun);
        foreach (ref readonly var item in scene.Models)
        {
            if (item.Dissolved > MaxShadowDissolved)
            {
                continue;
            }

            var stands = StandsAtTheOrigin(scene, item);
            foreach (ref readonly var mesh in item.Model.Meshes)
            {
                if (
                    mesh.Pass is MeshPass.Opaque or MeshPass.Track or MeshPass.Foliage
                    && (!stands || lit.Sees(mesh.Min, mesh.Max))
                )
                {
                    DrawGeometry(pass, mesh, item);
                }
            }
        }

        SDL_EndGPURenderPass(pass);
    }

    private void DrawScene(
        SDL_GPUCommandBuffer* commands,
        in Scene scene,
        in Camera camera,
        Matrix4x4 sun,
        in SceneTarget target
    )
    {
        var viewProjection = camera.ViewProjection((float)target.Width / target.Height);
        var seen = new ViewVolume(viewProjection);
        Matrix4x4.Invert(viewProjection, out var inverse);
        var atmosphere = scene.Atmosphere;
        var uniforms = new SceneUniforms(
            sun,
            inverse,
            new Vector4(camera.Position, 1),
            new Vector4(atmosphere.SunDirection, 0),
            new Vector4(atmosphere.Sun * scene.Daylight, 0),
            new Vector4(
                1f / RenderTargets.ShadowMapSize,
                scene.ShadowRadius * 2 / RenderTargets.ShadowMapSize,
                0,
                0
            ),
            new Vector4(scene.HazeDensity, scene.HazeStart, atmosphere.Clouds, scene.Time),
            new Vector4(atmosphere.Zenith * scene.Daylight, 0),
            new Vector4(atmosphere.Horizon * scene.Daylight, 0),
            new Vector4(atmosphere.Below * scene.Daylight, 0),
            new Vector4(atmosphere.Ground, 0),
            new Vector4(atmosphere.Grid, 0),
            LayerOf(atmosphere.CloudLayer),
            new Vector4(atmosphere.CloudLayer.Color, atmosphere.SunBelowClouds),
            LayerOf(atmosphere.Mist),
            new Vector4(atmosphere.Mist.Color, atmosphere.CloudLayer.Veil.Y),
            new Vector4(scene.Lamps.Length, 0, 0, 0),
            LampBounds.Of(scene.Lamps),
            LampUniforms.Of(scene.Lamps)
        );
        var view = new ViewUniforms(
            viewProjection,
            new Vector4(camera.Position.X, scene.GroundHeight, camera.Position.Z, GroundHalfSize),
            new Vector4(camera.Position, scene.Time)
        );
        SDL_PushGPUVertexUniformData(commands, 0, (nint)(&view), (uint)sizeof(ViewUniforms));
        SDL_PushGPUFragmentUniformData(commands, 0, (nint)(&uniforms), (uint)sizeof(SceneUniforms));

        // the sky covers every pixel nothing else does, so the old colour needn't be cleared
        var color = new SDL_GPUColorTargetInfo
        {
            texture = target.Color,
            load_op = SDL_GPULoadOp.SDL_GPU_LOADOP_DONT_CARE,
            store_op = SDL_GPUStoreOp.SDL_GPU_STOREOP_RESOLVE,
            resolve_texture = target.Resolved,
            cycle = true,
            cycle_resolve_texture = true,
        };
        var depth = DepthTarget(target.Depth, 0, SDL_GPUStoreOp.SDL_GPU_STOREOP_DONT_CARE);
        var pass = SDL_BeginGPURenderPass(commands, &color, 1, &depth);
        // the road first: what it hides need not be shaded
        DrawMeshes(commands, pass, scene, MeshPass.Track, _pipelines.Track, camera.Position, seen);
        DrawNearestFirst(commands, pass, scene, camera.Position, seen);
        DrawMeshes(
            commands,
            pass,
            scene,
            MeshPass.Terrain,
            _pipelines.Terrain,
            camera.Position,
            seen
        );
        DrawMeshes(
            commands,
            pass,
            scene,
            MeshPass.Mountain,
            _pipelines.Mountain,
            camera.Position,
            seen
        );
        DrawMeshes(commands, pass, scene, MeshPass.Rock, _pipelines.Rock, camera.Position, seen);
        DrawMeshes(commands, pass, scene, MeshPass.Snow, _pipelines.Snow, camera.Position, seen);
        DrawMeshes(commands, pass, scene, MeshPass.Cloud, _pipelines.Cloud, camera.Position, seen);
        DrawMeshes(commands, pass, scene, MeshPass.Land, _pipelines.Land, camera.Position, seen);
        DrawMeshes(
            commands,
            pass,
            scene,
            MeshPass.Foliage,
            _pipelines.Foliage,
            camera.Position,
            seen
        );
        DrawMeshes(
            commands,
            pass,
            scene,
            MeshPass.Spirit,
            _pipelines.Spirit,
            camera.Position,
            seen
        );
        // before the ground: what it hides of that need not be shaded
        DrawMeshes(commands, pass, scene, MeshPass.Grass, _pipelines.Grass, camera.Position, seen);
        DrawMeshes(
            commands,
            pass,
            scene,
            MeshPass.Prairie,
            _pipelines.Prairie,
            camera.Position,
            seen
        );
        DrawMeshes(commands, pass, scene, MeshPass.Lava, _pipelines.Lava, camera.Position, seen);
        DrawMeshes(
            commands,
            pass,
            scene,
            MeshPass.Screen,
            _pipelines.Screen,
            camera.Position,
            seen
        );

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

        DrawMeshes(commands, pass, scene, MeshPass.Sky, _pipelines.Panorama, camera.Position, seen);
        DrawMeshes(commands, pass, scene, MeshPass.Storm, _pipelines.Storm, camera.Position, seen);
        DrawMeshes(commands, pass, scene, MeshPass.Water, _pipelines.Water, camera.Position, seen);
        DrawMeshes(
            commands,
            pass,
            scene,
            MeshPass.Transparent,
            _pipelines.Transparent,
            camera.Position,
            seen
        );
        DrawMeshes(commands, pass, scene, MeshPass.Smoke, _pipelines.Smoke, camera.Position, seen);
        DrawMeshes(commands, pass, scene, MeshPass.Glow, _pipelines.Glow, camera.Position, seen);
        SDL_EndGPURenderPass(pass);
    }

    private static Vector4 LayerOf(in CloudLayer layer) =>
        new(layer.Base, layer.Top, layer.Density, layer.Veil.X);

    /// <summary>Whether any of a mesh may be seen: it is in view, and not behind the clouds.</summary>
    private static bool IsVisible(
        in Scene scene,
        Vector3 eye,
        in ViewVolume seen,
        in GpuMesh mesh
    ) =>
        // the clouds themselves are in their layer, and so never on its other side
        !scene.Atmosphere.CloudLayer.Hides(eye.Y, mesh.Min.Y, mesh.Max.Y)
        && seen.Sees(mesh.Min, mesh.Max);

    private void DrawMeshes(
        SDL_GPUCommandBuffer* commands,
        SDL_GPURenderPass* pass,
        in Scene scene,
        MeshPass meshPass,
        SDL_GPUGraphicsPipeline* pipeline,
        Vector3 eye,
        in ViewVolume seen
    )
    {
        SDL_BindGPUGraphicsPipeline(pass, pipeline);
        BindInstances(pass);
        // only surfaces whose shader leaves every vertex where it is can be left out by where that is
        var canCull =
            meshPass
            is MeshPass.Opaque
                or MeshPass.Screen
                or MeshPass.Snow
                or MeshPass.Foliage
                or MeshPass.Land
                or MeshPass.Prairie
                or MeshPass.Water
                or MeshPass.Cloud;
        foreach (ref readonly var item in scene.Models)
        {
            var stands = canCull && StandsAtTheOrigin(scene, item);
            foreach (ref readonly var mesh in item.Model.Meshes)
            {
                if (mesh.Pass != meshPass || (stands && !IsVisible(scene, eye, seen, mesh)))
                {
                    continue;
                }

                DrawMesh(commands, pass, scene, item, mesh);
            }
        }
    }

    /// <summary>
    /// Draws the ordinary surfaces that may be seen, from near to far: what already stands in front then keeps the
    /// pixels behind it from being lit for nothing.
    /// </summary>
    private void DrawNearestFirst(
        SDL_GPUCommandBuffer* commands,
        SDL_GPURenderPass* pass,
        in Scene scene,
        Vector3 eye,
        in ViewVolume seen
    )
    {
        var count = 0;
        for (var model = 0; model < scene.Models.Length; model++)
        {
            ref readonly var item = ref scene.Models[model];
            var stands = StandsAtTheOrigin(scene, item);
            var meshes = item.Model.Meshes;
            for (var index = 0; index < meshes.Length; index++)
            {
                ref readonly var mesh = ref meshes[index];
                if (mesh.Pass != MeshPass.Opaque || (stands && !IsVisible(scene, eye, seen, mesh)))
                {
                    continue;
                }

                if (count == _order.Length)
                {
                    // only while a larger scene than any before is first drawn
                    Array.Resize(ref _order, count * 2);
                    Array.Resize(ref _distances, count * 2);
                }

                // where a model that moves is, its box doesn't tell; such are few and small, and go first
                _distances[count] = stands
                    ? Vector3.DistanceSquared(eye, Vector3.Clamp(eye, mesh.Min, mesh.Max))
                    : 0;
                _order[count++] = (model, index);
            }
        }

        Array.Sort(_distances, _order, 0, count);
        SDL_BindGPUGraphicsPipeline(pass, _pipelines.Opaque);
        BindInstances(pass);
        for (var i = 0; i < count; i++)
        {
            var (model, index) = _order[i];
            ref readonly var item = ref scene.Models[model];
            DrawMesh(commands, pass, scene, item, item.Model.Meshes[index]);
        }
    }

    private void DrawMesh(
        SDL_GPUCommandBuffer* commands,
        SDL_GPURenderPass* pass,
        in Scene scene,
        in SceneModel item,
        in GpuMesh mesh
    )
    {
        var samplers = stackalloc SDL_GPUTextureSamplerBinding[5];
        samplers[0] = new() { texture = mesh.BaseColor, sampler = _materialSampler };
        samplers[1] = new() { texture = mesh.Normal, sampler = _materialSampler };
        samplers[2] = new() { texture = mesh.Orm, sampler = _materialSampler };
        samplers[3] = new() { texture = mesh.Emissive, sampler = _materialSampler };
        samplers[4] = new() { texture = _targets.ShadowMap, sampler = _shadowSampler };
        SDL_BindGPUFragmentSamplers(pass, 0, samplers, 5);
        var third = item.MovesWithCamera ? 1f : 0;
        var fourth = item.Dissolved;
        if (mesh.Pass == MeshPass.Screen)
        {
            samplers[1] = new() { texture = _targets.Feed(_feed), sampler = _blurSampler };
            SDL_BindGPUFragmentSamplers(pass, 0, samplers, 5);
            third = scene.ShowsFeed && _hasFeed ? 1 : 0;
        }
        else if (mesh.Pass == MeshPass.Track)
        {
            // the size of its images, and how wet it is, which never change
            (third, fourth) = (
                mesh.Material.MetallicRoughness.Z,
                mesh.Material.MetallicRoughness.W
            );
        }

        var material = mesh.Material with
        {
            MetallicRoughness = mesh.Material.MetallicRoughness with { Z = third, W = fourth },
        };
        SDL_PushGPUFragmentUniformData(
            commands,
            1,
            (nint)(&material),
            (uint)sizeof(MaterialUniforms)
        );
        DrawGeometry(pass, mesh, item);
    }

    /// <summary>
    /// Blurs what is very bright: halves the scene several times, then adds each size onto the next larger one.
    /// </summary>
    private void DrawBloom(SDL_GPUCommandBuffer* commands)
    {
        for (var level = 0; level < RenderTargets.BloomLevels; level++)
        {
            var threshold = new Vector4(level == 0 ? BloomThreshold : 0, 0, 0, 0);
            SDL_PushGPUFragmentUniformData(commands, 0, (nint)(&threshold), (uint)sizeof(Vector4));
            var source = level == 0 ? _targets.Hdr : _targets.Bloom(level - 1);
            DrawImage(commands, _targets.Bloom(level), source, _pipelines.BloomDown, keep: false);
        }

        for (var level = RenderTargets.BloomLevels - 2; level >= 0; level--)
        {
            var source = _targets.Bloom(level + 1);
            DrawImage(commands, _targets.Bloom(level), source, _pipelines.BloomUp, keep: true);
        }
    }

    private void DrawImage(
        SDL_GPUCommandBuffer* commands,
        SDL_GPUTexture* target,
        SDL_GPUTexture* source,
        SDL_GPUGraphicsPipeline* pipeline,
        bool keep
    )
    {
        var color = new SDL_GPUColorTargetInfo
        {
            texture = target,
            load_op = keep
                ? SDL_GPULoadOp.SDL_GPU_LOADOP_LOAD
                : SDL_GPULoadOp.SDL_GPU_LOADOP_DONT_CARE,
            store_op = SDL_GPUStoreOp.SDL_GPU_STOREOP_STORE,
        };
        var pass = SDL_BeginGPURenderPass(commands, &color, 1, null);
        SDL_BindGPUGraphicsPipeline(pass, pipeline);
        var binding = new SDL_GPUTextureSamplerBinding { texture = source, sampler = _blurSampler };
        SDL_BindGPUFragmentSamplers(pass, 0, &binding, 1);
        SDL_DrawGPUPrimitives(pass, 3, 1, 0, 0);
        SDL_EndGPURenderPass(pass);
    }

    /// <summary>Motion blur and tone mapping, then the HUD.</summary>
    private void FinishImage(in Frame frame, in Scene scene)
    {
        var color = new SDL_GPUColorTargetInfo
        {
            texture = frame.Output,
            load_op = SDL_GPULoadOp.SDL_GPU_LOADOP_DONT_CARE,
            store_op = SDL_GPUStoreOp.SDL_GPU_STOREOP_STORE,
        };
        var pass = SDL_BeginGPURenderPass(frame.Commands, &color, 1, null);
        var aspectRatio = (float)frame.Width / frame.Height;
        Matrix4x4.Invert(scene.Camera.ViewProjection(aspectRatio), out var inverse);
        var uniforms = new FinishUniforms(
            inverse,
            scene.Shutter > 0 ? scene.PreviousCamera.ViewProjection(aspectRatio) : default,
            new Vector4(scene.Camera.Position, 1),
            new Vector4(scene.Shutter, MaxBlur, scene.Vignette, scene.Alarm),
            // the sum of all levels, so each adds only its share
            new Vector4(scene.Bloom / RenderTargets.BloomLevels, 0, 0, 0)
        );
        SDL_PushGPUFragmentUniformData(
            frame.Commands,
            0,
            (nint)(&uniforms),
            (uint)sizeof(FinishUniforms)
        );
        SDL_BindGPUGraphicsPipeline(pass, _pipelines.Tonemap);
        var hdr = new SDL_GPUTextureSamplerBinding
        {
            texture = _targets.Hdr,
            sampler = _screenSampler,
        };
        var images = stackalloc SDL_GPUTextureSamplerBinding[2];
        images[0] = hdr;
        // without bloom, anything can stand in: its strength is zero
        images[1] = new()
        {
            texture = scene.Bloom > 0 ? _targets.Bloom(0) : _targets.Hdr,
            sampler = _blurSampler,
        };
        SDL_BindGPUFragmentSamplers(pass, 0, images, 2);
        SDL_DrawGPUPrimitives(pass, 3, 1, 0, 0);
        if (!scene.Hud.IsEmpty)
        {
            var screen = new Vector4(2f / frame.Width, 2f / frame.Height, 0, 0);
            SDL_PushGPUVertexUniformData(frame.Commands, 0, (nint)(&screen), (uint)sizeof(Vector4));
            SDL_BindGPUGraphicsPipeline(pass, _pipelines.Hud);
            var quads = _hudQuads.Buffer;
            SDL_BindGPUVertexStorageBuffers(pass, 0, &quads, 1);
            var atlas = new SDL_GPUTextureSamplerBinding
            {
                texture = _hudAtlas,
                sampler = _materialSampler,
            };
            SDL_BindGPUFragmentSamplers(pass, 0, &atlas, 1);
            SDL_DrawGPUPrimitives(pass, 4, (uint)scene.Hud.Length, 0, 0);
        }

        SDL_EndGPURenderPass(pass);
    }

    /// <summary>Whether a model is drawn once, unmoved: its meshes' boxes then say where they are.</summary>
    private static bool StandsAtTheOrigin(in Scene scene, in SceneModel item) =>
        item.Copies == 1 && scene.Transforms[item.FirstTransform].IsIdentity;

    private void BindInstances(SDL_GPURenderPass* pass)
    {
        var instances = _instances.Buffer;
        SDL_BindGPUVertexStorageBuffers(pass, 0, &instances, 1);
    }

    private static void DrawGeometry(SDL_GPURenderPass* pass, in GpuMesh mesh, in SceneModel item)
    {
        var vertices = new SDL_GPUBufferBinding { buffer = mesh.Vertices };
        var indices = new SDL_GPUBufferBinding { buffer = mesh.Indices };
        SDL_BindGPUVertexBuffers(pass, 0, &vertices, 1);
        SDL_BindGPUIndexBuffer(
            pass,
            &indices,
            SDL_GPUIndexElementSize.SDL_GPU_INDEXELEMENTSIZE_32BIT
        );
        // Vulkan's gl_InstanceIndex includes the first instance. Direct3D's SV_InstanceID doesn't: a port would have
        // to pass it to the shader separately.
        SDL_DrawGPUIndexedPrimitives(
            pass,
            mesh.IndexCount,
            (uint)item.Copies,
            0,
            0,
            (uint)item.FirstTransform
        );
    }

    private static SDL_GPUDepthStencilTargetInfo DepthTarget(
        SDL_GPUTexture* texture,
        float farthest,
        SDL_GPUStoreOp store
    ) =>
        new()
        {
            texture = texture,
            clear_depth = farthest,
            load_op = SDL_GPULoadOp.SDL_GPU_LOADOP_CLEAR,
            store_op = store,
            stencil_load_op = SDL_GPULoadOp.SDL_GPU_LOADOP_DONT_CARE,
            stencil_store_op = SDL_GPUStoreOp.SDL_GPU_STOREOP_DONT_CARE,
            cycle = true,
        };

    /// <summary>Where a view of the scene is drawn to.</summary>
    private struct SceneTarget
    {
        public SDL_GPUTexture* Color;
        public SDL_GPUTexture* Depth;
        public SDL_GPUTexture* Resolved;
        public uint Width;
        public uint Height;
    }

    /// <summary>Matches <c>Scene</c> in scene.glsl.</summary>
    [StructLayout(LayoutKind.Sequential)]
    private readonly record struct SceneUniforms(
        Matrix4x4 ShadowMatrix,
        Matrix4x4 InverseViewProjection,
        Vector4 Eye,
        Vector4 SunDirection,
        Vector4 SunColor,
        Vector4 ShadowTexel,
        Vector4 Haze,
        Vector4 Zenith,
        Vector4 Horizon,
        Vector4 Below,
        Vector4 Ground,
        Vector4 Grid,
        Vector4 Cloud,
        Vector4 CloudColor,
        Vector4 Mist,
        Vector4 MistColor,
        Vector4 LampCount,
        LampBounds LampBounds,
        LampUniforms Lamps
    );

    /// <summary>
    /// For every group of lamps, a sphere around all they reach, so that a pixel outside skips the whole group. Lamps
    /// that follow each other in the scene should be close to each other.
    /// </summary>
    [InlineArray(MaxLamps / LampsPerGroup)]
    private struct LampBounds
    {
        private Vector4 _first;

        public static LampBounds Of(ReadOnlySpan<Lamp> lamps)
        {
            var result = new LampBounds();
            for (var start = 0; start < lamps.Length; start += LampsPerGroup)
            {
                var group = lamps[start..Math.Min(start + LampsPerGroup, lamps.Length)];
                var center = Vector3.Zero;
                foreach (ref readonly var lamp in group)
                {
                    center += lamp.Position / group.Length;
                }

                var radius = 0f;
                foreach (ref readonly var lamp in group)
                {
                    radius = MathF.Max(
                        radius,
                        Vector3.Distance(center, lamp.Position) + lamp.Range
                    );
                }

                result[start / LampsPerGroup] = new Vector4(center, radius);
            }

            return result;
        }
    }

    /// <summary>For every lamp, its position and range, and its colour.</summary>
    [InlineArray(MaxLamps * 2)]
    private struct LampUniforms
    {
        private Vector4 _first;

        public static LampUniforms Of(ReadOnlySpan<Lamp> lamps)
        {
            var result = new LampUniforms();
            for (var i = 0; i < lamps.Length; i++)
            {
                result[i * 2] = new Vector4(lamps[i].Position, lamps[i].Range);
                result[i * 2 + 1] = new Vector4(lamps[i].Color, 0);
            }

            return result;
        }
    }

    /// <summary>Matches <c>Finish</c> in tonemap.frag.</summary>
    [StructLayout(LayoutKind.Sequential)]
    private readonly record struct FinishUniforms(
        Matrix4x4 InverseViewProjection,
        Matrix4x4 PreviousViewProjection,
        Vector4 Eye,
        Vector4 Blur,
        Vector4 Glow
    );

    /// <summary>Matches <c>View</c> in ground.vert; the other vertex shaders only read the matrix.</summary>
    [StructLayout(LayoutKind.Sequential)]
    private readonly record struct ViewUniforms(
        Matrix4x4 ViewProjection,
        Vector4 Ground,
        Vector4 EyeAndTime
    );
}
