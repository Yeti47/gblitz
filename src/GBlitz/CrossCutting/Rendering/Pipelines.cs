using System.Runtime.InteropServices;
using GBlitz.CrossCutting.Models;
using GBlitz.CrossCutting.Platform;
using SDL;
using static SDL.SDL3;

namespace GBlitz.CrossCutting.Rendering;

/// <summary>
/// Every pipeline the renderer uses. All are created up front, so nothing is left to compile, and stutter,
/// during a race.
/// </summary>
internal sealed unsafe class Pipelines : IDisposable
{
    public const SDL_GPUTextureFormat HdrFormat =
        SDL_GPUTextureFormat.SDL_GPU_TEXTUREFORMAT_R16G16B16A16_FLOAT;
    public const SDL_GPUTextureFormat DepthFormat =
        SDL_GPUTextureFormat.SDL_GPU_TEXTUREFORMAT_D32_FLOAT;

    // The sun sees only a slab a few hundred metres deep, so 16 bits resolve millimetres, at half the bandwidth.
    public const SDL_GPUTextureFormat ShadowFormat =
        SDL_GPUTextureFormat.SDL_GPU_TEXTUREFORMAT_D16_UNORM;
    public const SDL_GPUSampleCount SampleCount = SDL_GPUSampleCount.SDL_GPU_SAMPLECOUNT_4;

    private readonly SDL_GPUDevice* _device;

    public Pipelines(GraphicsContext graphics)
    {
        _device = graphics.Device;
        Shadow = Create(
            "shadow.vert",
            new(StorageBuffers: 1, UniformBuffers: 1),
            "shadow.frag",
            new(),
            new()
            {
                HasVertices = true,
                CullBack = false,
                WritesDepth = true,
                IsShadow = true,
            }
        );
        Opaque = Create(
            "mesh.vert",
            new(StorageBuffers: 1, UniformBuffers: 1),
            "mesh.frag",
            new(Samplers: 5, UniformBuffers: 2),
            new() { HasVertices = true, WritesDepth = true }
        );
        Transparent = Create(
            "mesh.vert",
            new(StorageBuffers: 1, UniformBuffers: 1),
            "mesh.frag",
            new(Samplers: 5, UniformBuffers: 2),
            new()
            {
                HasVertices = true,
                CullBack = false,
                Blends = true,
            }
        );
        Terrain = Create(
            "mesh.vert",
            new(StorageBuffers: 1, UniformBuffers: 1),
            "terrain.frag",
            new(Samplers: 5, UniformBuffers: 2),
            new() { HasVertices = true, WritesDepth = true }
        );
        Mountain = Create(
            "mesh.vert",
            new(StorageBuffers: 1, UniformBuffers: 1),
            "mountain.frag",
            new(Samplers: 5, UniformBuffers: 2),
            new() { HasVertices = true, WritesDepth = true }
        );
        Rock = Create(
            "mesh.vert",
            new(StorageBuffers: 1, UniformBuffers: 1),
            "rock.frag",
            new(Samplers: 5, UniformBuffers: 2),
            new() { HasVertices = true, WritesDepth = true }
        );
        Snow = Create(
            "mesh.vert",
            new(StorageBuffers: 1, UniformBuffers: 1),
            "snow.frag",
            new(Samplers: 5, UniformBuffers: 2),
            new() { HasVertices = true, WritesDepth = true }
        );
        Land = Create(
            "mesh.vert",
            new(StorageBuffers: 1, UniformBuffers: 1),
            "land.frag",
            new(Samplers: 5, UniformBuffers: 2),
            new() { HasVertices = true, WritesDepth = true }
        );
        Cloud = Create(
            "mesh.vert",
            new(StorageBuffers: 1, UniformBuffers: 1),
            "cloud.frag",
            new(Samplers: 5, UniformBuffers: 2),
            new() { HasVertices = true, WritesDepth = true }
        );
        Foliage = Create(
            "mesh.vert",
            new(StorageBuffers: 1, UniformBuffers: 1),
            "foliage.frag",
            new(Samplers: 5, UniformBuffers: 2),
            new()
            {
                HasVertices = true,
                CullBack = false,
                WritesDepth = true,
            }
        );
        Spirit = Create(
            "mesh.vert",
            new(StorageBuffers: 1, UniformBuffers: 1),
            "spirit.frag",
            new(Samplers: 5, UniformBuffers: 2),
            new() { HasVertices = true, WritesDepth = true }
        );
        Panorama = Create(
            "mesh.vert",
            new(StorageBuffers: 1, UniformBuffers: 1),
            "panorama.frag",
            new(Samplers: 5, UniformBuffers: 2),
            new() { HasVertices = true, CullBack = false }
        );
        Storm = Create(
            "storm.vert",
            new(StorageBuffers: 1, UniformBuffers: 1),
            "storm.frag",
            new(Samplers: 5, UniformBuffers: 2),
            new() { HasVertices = true, CullBack = false }
        );
        Water = Create(
            "mesh.vert",
            new(StorageBuffers: 1, UniformBuffers: 1),
            "water.frag",
            new(Samplers: 5, UniformBuffers: 2),
            new() { HasVertices = true, Blends = true }
        );
        Prairie = Create(
            "mesh.vert",
            new(StorageBuffers: 1, UniformBuffers: 1),
            "prairie.frag",
            new(Samplers: 5, UniformBuffers: 2),
            new() { HasVertices = true, WritesDepth = true }
        );
        Grass = Create(
            "grass.vert",
            new(StorageBuffers: 1, UniformBuffers: 1),
            "grass.frag",
            new(Samplers: 5, UniformBuffers: 2),
            new()
            {
                HasVertices = true,
                CullBack = false,
                WritesDepth = true,
            }
        );
        Track = Create(
            "mesh.vert",
            new(StorageBuffers: 1, UniformBuffers: 1),
            "track.frag",
            new(Samplers: 5, UniformBuffers: 2),
            new() { HasVertices = true, WritesDepth = true }
        );
        Lava = Create(
            "mesh.vert",
            new(StorageBuffers: 1, UniformBuffers: 1),
            "lava.frag",
            new(Samplers: 5, UniformBuffers: 2),
            new() { HasVertices = true, WritesDepth = true }
        );
        Smoke = Create(
            "mesh.vert",
            new(StorageBuffers: 1, UniformBuffers: 1),
            "smoke.frag",
            new(Samplers: 5, UniformBuffers: 2),
            new()
            {
                HasVertices = true,
                CullBack = false,
                Blends = true,
            }
        );
        Screen = Create(
            "mesh.vert",
            new(StorageBuffers: 1, UniformBuffers: 1),
            "screen.frag",
            new(Samplers: 5, UniformBuffers: 2),
            new() { HasVertices = true, WritesDepth = true }
        );
        BloomDown = Create(
            "fullscreen.vert",
            new(),
            "bloom_down.frag",
            new(Samplers: 1, UniformBuffers: 1),
            new() { CullBack = false, OutputFormat = HdrFormat }
        );
        BloomUp = Create(
            "fullscreen.vert",
            new(),
            "bloom_up.frag",
            new(Samplers: 1),
            new()
            {
                CullBack = false,
                Blends = true, // with no opacity, this only adds
                OutputFormat = HdrFormat,
            }
        );
        Glow = Create(
            "mesh.vert",
            new(StorageBuffers: 1, UniformBuffers: 1),
            "glow.frag",
            new(Samplers: 5, UniformBuffers: 2),
            new()
            {
                HasVertices = true,
                CullBack = false,
                Blends = true,
            }
        );
        Hud = Create(
            "hud.vert",
            new(StorageBuffers: 1, UniformBuffers: 1),
            "hud.frag",
            new(Samplers: 1),
            new()
            {
                IsStrip = true,
                CullBack = false,
                Blends = true,
                OutputFormat = graphics.OutputFormat,
            }
        );
        Ground = Create(
            "ground.vert",
            new(UniformBuffers: 1),
            "ground.frag",
            new(Samplers: 1, UniformBuffers: 1),
            new()
            {
                IsStrip = true,
                CullBack = false,
                WritesDepth = true,
            }
        );
        Sky = Create(
            "fullscreen.vert",
            new(),
            "sky.frag",
            new(UniformBuffers: 1),
            new() { CullBack = false }
        );
        Tonemap = Create(
            "fullscreen.vert",
            new(),
            "tonemap.frag",
            new(Samplers: 2, UniformBuffers: 1),
            new() { CullBack = false, OutputFormat = graphics.OutputFormat }
        );
    }

    public SDL_GPUGraphicsPipeline* Shadow { get; }
    public SDL_GPUGraphicsPipeline* Opaque { get; }
    public SDL_GPUGraphicsPipeline* Transparent { get; }
    public SDL_GPUGraphicsPipeline* Track { get; }
    public SDL_GPUGraphicsPipeline* Terrain { get; }
    public SDL_GPUGraphicsPipeline* Mountain { get; }
    public SDL_GPUGraphicsPipeline* Rock { get; }
    public SDL_GPUGraphicsPipeline* Snow { get; }

    /// <summary>Forests and meadows, seen from above.</summary>
    public SDL_GPUGraphicsPipeline* Land { get; }

    /// <summary>The upper and the lower side of a cloud layer.</summary>
    public SDL_GPUGraphicsPipeline* Cloud { get; }

    /// <summary>Boughs, cut out of flat faces.</summary>
    public SDL_GPUGraphicsPipeline* Foliage { get; }

    /// <summary>Bodies of ice that glow.</summary>
    public SDL_GPUGraphicsPipeline* Spirit { get; }
    public SDL_GPUGraphicsPipeline* Panorama { get; }

    /// <summary>A sky full of moving clouds.</summary>
    public SDL_GPUGraphicsPipeline* Storm { get; }

    /// <summary>Calm water, over what it mirrors.</summary>
    public SDL_GPUGraphicsPipeline* Water { get; }

    /// <summary>Grass in the wind, and the rock below it.</summary>
    public SDL_GPUGraphicsPipeline* Prairie { get; }

    /// <summary>The blades of that grass, close by.</summary>
    public SDL_GPUGraphicsPipeline* Grass { get; }
    public SDL_GPUGraphicsPipeline* Glow { get; }
    public SDL_GPUGraphicsPipeline* Lava { get; }
    public SDL_GPUGraphicsPipeline* Smoke { get; }
    public SDL_GPUGraphicsPipeline* Screen { get; }
    public SDL_GPUGraphicsPipeline* BloomDown { get; }
    public SDL_GPUGraphicsPipeline* BloomUp { get; }
    public SDL_GPUGraphicsPipeline* Ground { get; }
    public SDL_GPUGraphicsPipeline* Sky { get; }
    public SDL_GPUGraphicsPipeline* Tonemap { get; }
    public SDL_GPUGraphicsPipeline* Hud { get; }

    public void Dispose()
    {
        SDL_ReleaseGPUGraphicsPipeline(_device, Shadow);
        SDL_ReleaseGPUGraphicsPipeline(_device, Opaque);
        SDL_ReleaseGPUGraphicsPipeline(_device, Transparent);
        SDL_ReleaseGPUGraphicsPipeline(_device, Track);
        SDL_ReleaseGPUGraphicsPipeline(_device, Terrain);
        SDL_ReleaseGPUGraphicsPipeline(_device, Mountain);
        SDL_ReleaseGPUGraphicsPipeline(_device, Rock);
        SDL_ReleaseGPUGraphicsPipeline(_device, Snow);
        SDL_ReleaseGPUGraphicsPipeline(_device, Land);
        SDL_ReleaseGPUGraphicsPipeline(_device, Cloud);
        SDL_ReleaseGPUGraphicsPipeline(_device, Foliage);
        SDL_ReleaseGPUGraphicsPipeline(_device, Spirit);
        SDL_ReleaseGPUGraphicsPipeline(_device, Panorama);
        SDL_ReleaseGPUGraphicsPipeline(_device, Storm);
        SDL_ReleaseGPUGraphicsPipeline(_device, Water);
        SDL_ReleaseGPUGraphicsPipeline(_device, Prairie);
        SDL_ReleaseGPUGraphicsPipeline(_device, Grass);
        SDL_ReleaseGPUGraphicsPipeline(_device, Glow);
        SDL_ReleaseGPUGraphicsPipeline(_device, Lava);
        SDL_ReleaseGPUGraphicsPipeline(_device, Smoke);
        SDL_ReleaseGPUGraphicsPipeline(_device, Screen);
        SDL_ReleaseGPUGraphicsPipeline(_device, BloomDown);
        SDL_ReleaseGPUGraphicsPipeline(_device, BloomUp);
        SDL_ReleaseGPUGraphicsPipeline(_device, Ground);
        SDL_ReleaseGPUGraphicsPipeline(_device, Hud);
        SDL_ReleaseGPUGraphicsPipeline(_device, Sky);
        SDL_ReleaseGPUGraphicsPipeline(_device, Tonemap);
    }

    /// <summary>Reads a compiled shader.</summary>
    /// <param name="name">Name of its source file.</param>
    /// <returns>The code, as SPIR-V.</returns>
    public static byte[] ReadShader(string name)
    {
        using var stream = typeof(Pipelines).Assembly.GetManifestResourceStream($"{name}.spv")
            ?? throw new InvalidOperationException($"Shader '{name}' is not embedded in the game.");
        var code = new byte[stream.Length];
        stream.ReadExactly(code);
        return code;
    }

    private SDL_GPUGraphicsPipeline* Create(
        string vertexShader,
        ShaderResources vertexResources,
        string fragmentShader,
        ShaderResources fragmentResources,
        PipelineState state
    )
    {
        var vertex = LoadShader(
            vertexShader,
            SDL_GPUShaderStage.SDL_GPU_SHADERSTAGE_VERTEX,
            vertexResources
        );
        var fragment = LoadShader(
            fragmentShader,
            SDL_GPUShaderStage.SDL_GPU_SHADERSTAGE_FRAGMENT,
            fragmentResources
        );

        var vertexBuffer = new SDL_GPUVertexBufferDescription { pitch = (uint)sizeof(Vertex) };
        var attributes = stackalloc SDL_GPUVertexAttribute[]
        {
            Attribute(
                0,
                SDL_GPUVertexElementFormat.SDL_GPU_VERTEXELEMENTFORMAT_FLOAT3,
                nameof(Vertex.Position)
            ),
            Attribute(
                1,
                SDL_GPUVertexElementFormat.SDL_GPU_VERTEXELEMENTFORMAT_FLOAT3,
                nameof(Vertex.Normal)
            ),
            Attribute(
                2,
                SDL_GPUVertexElementFormat.SDL_GPU_VERTEXELEMENTFORMAT_FLOAT4,
                nameof(Vertex.Tangent)
            ),
            Attribute(
                3,
                SDL_GPUVertexElementFormat.SDL_GPU_VERTEXELEMENTFORMAT_FLOAT2,
                nameof(Vertex.Uv)
            ),
        };
        var isScreen = state.OutputFormat is not null;
        var color = new SDL_GPUColorTargetDescription { format = state.OutputFormat ?? HdrFormat };
        if (state.Blends)
        {
            // premultiplied alpha: reflections are added at full strength over a dimmed background
            color.blend_state = new SDL_GPUColorTargetBlendState
            {
                enable_blend = true,
                src_color_blendfactor = SDL_GPUBlendFactor.SDL_GPU_BLENDFACTOR_ONE,
                dst_color_blendfactor = SDL_GPUBlendFactor.SDL_GPU_BLENDFACTOR_ONE_MINUS_SRC_ALPHA,
                color_blend_op = SDL_GPUBlendOp.SDL_GPU_BLENDOP_ADD,
                // the scene's alpha channel holds the distance of what is behind: leave it alone
                src_alpha_blendfactor = SDL_GPUBlendFactor.SDL_GPU_BLENDFACTOR_ZERO,
                dst_alpha_blendfactor = SDL_GPUBlendFactor.SDL_GPU_BLENDFACTOR_ONE,
                alpha_blend_op = SDL_GPUBlendOp.SDL_GPU_BLENDOP_ADD,
            };
        }

        var info = new SDL_GPUGraphicsPipelineCreateInfo
        {
            vertex_shader = vertex,
            fragment_shader = fragment,
            primitive_type = state.IsStrip
                ? SDL_GPUPrimitiveType.SDL_GPU_PRIMITIVETYPE_TRIANGLESTRIP
                : SDL_GPUPrimitiveType.SDL_GPU_PRIMITIVETYPE_TRIANGLELIST,
            vertex_input_state = state.HasVertices
                ? new SDL_GPUVertexInputState
                {
                    vertex_buffer_descriptions = &vertexBuffer,
                    num_vertex_buffers = 1,
                    vertex_attributes = attributes,
                    num_vertex_attributes = state.IsShadow ? 1u : 4u,
                }
                : default,
            rasterizer_state = new SDL_GPURasterizerState
            {
                cull_mode = state.CullBack
                    ? SDL_GPUCullMode.SDL_GPU_CULLMODE_BACK
                    : SDL_GPUCullMode.SDL_GPU_CULLMODE_NONE,
                front_face = SDL_GPUFrontFace.SDL_GPU_FRONTFACE_COUNTER_CLOCKWISE,
                // Below a low sun, what casts a shadow can be closer to it than the shadow map reaches. That is pressed flat
                // onto the map's edge instead of being cut off, or light would shine through it.
                enable_depth_clip = !state.IsShadow,
                // slope-scaled bias, against shadow acne on surfaces almost parallel to the sun
                enable_depth_bias = state.IsShadow,
                depth_bias_slope_factor = state.IsShadow ? 1.5f : 0,
            },
            multisample_state = new SDL_GPUMultisampleState
            {
                sample_count =
                    state.IsShadow || isScreen
                        ? SDL_GPUSampleCount.SDL_GPU_SAMPLECOUNT_1
                        : SampleCount,
            },
            depth_stencil_state = new SDL_GPUDepthStencilState
            {
                enable_depth_test = !isScreen,
                enable_depth_write = state.WritesDepth,
                // cameras have their depth reversed, the sun hasn't
                compare_op = state.IsShadow
                    ? SDL_GPUCompareOp.SDL_GPU_COMPAREOP_LESS_OR_EQUAL
                    : SDL_GPUCompareOp.SDL_GPU_COMPAREOP_GREATER_OR_EQUAL,
            },
            target_info = new SDL_GPUGraphicsPipelineTargetInfo
            {
                color_target_descriptions = &color,
                num_color_targets = state.IsShadow ? 0u : 1u,
                has_depth_stencil_target = !isScreen,
                depth_stencil_format =
                    isScreen ? default
                    : state.IsShadow ? ShadowFormat
                    : DepthFormat,
            },
        };
        var pipeline = SDL_CreateGPUGraphicsPipeline(_device, &info);
        SDL_ReleaseGPUShader(_device, vertex);
        SDL_ReleaseGPUShader(_device, fragment);
        return SdlGuard.Check(
            pipeline,
            $"create the pipeline for {vertexShader} and {fragmentShader}"
        );
    }

    private static SDL_GPUVertexAttribute Attribute(
        uint location,
        SDL_GPUVertexElementFormat format,
        string field
    ) =>
        new()
        {
            location = location,
            format = format,
            // the record struct's fields are its properties' backing fields
            offset = (uint)Marshal.OffsetOf<Vertex>($"<{field}>k__BackingField"),
        };

    private SDL_GPUShader* LoadShader(
        string name,
        SDL_GPUShaderStage stage,
        ShaderResources resources
    )
    {
        var code = ReadShader(name);
        fixed (byte* codePointer = code)
        fixed (byte* entryPoint = "main\0"u8)
        {
            var info = new SDL_GPUShaderCreateInfo
            {
                code = codePointer,
                code_size = (nuint)code.Length,
                entrypoint = entryPoint,
                format = SDL_GPUShaderFormat.SDL_GPU_SHADERFORMAT_SPIRV,
                stage = stage,
                num_samplers = resources.Samplers,
                num_storage_buffers = resources.StorageBuffers,
                num_uniform_buffers = resources.UniformBuffers,
            };
            return SdlGuard.Check(SDL_CreateGPUShader(_device, &info), $"load shader '{name}'");
        }
    }

    /// <summary>What a shader reads. Has to match its layout declarations.</summary>
    private readonly record struct ShaderResources(
        uint Samplers = 0,
        uint StorageBuffers = 0,
        uint UniformBuffers = 0
    );

    private readonly record struct PipelineState()
    {
        public bool HasVertices { get; init; }
        public bool IsStrip { get; init; }
        public bool CullBack { get; init; } = true;
        public bool WritesDepth { get; init; }
        public bool Blends { get; init; }

        /// <summary>Depth only, from the sun's point of view.</summary>
        public bool IsShadow { get; init; }

        /// <summary>Set when drawing to the frame target instead of the HDR image.</summary>
        public SDL_GPUTextureFormat? OutputFormat { get; init; }
    }
}
