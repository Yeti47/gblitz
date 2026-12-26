using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using SDL;
using static SDL.SDL3;

namespace GBlitz.CrossCutting.Platform;

/// <summary>Owns SDL itself, the window, and the GPU device. Everything else that touches the GPU borrows them.</summary>
public sealed unsafe class GraphicsContext : IDisposable
{
    // Shaders are only compiled to SPIR-V so far. That covers Linux and Windows through Vulkan;
    // Direct3D 12 and Metal need DXIL and MSL versions.
    private const SDL_GPUShaderFormat ShaderFormat = SDL_GPUShaderFormat.SDL_GPU_SHADERFORMAT_SPIRV;

    /// <summary>Opens the window and the GPU device.</summary>
    /// <param name="options">Window size and presentation.</param>
    /// <param name="logger">Logs which driver was picked.</param>
    public GraphicsContext(IOptions<GraphicsOptions> options, ILogger<GraphicsContext> logger)
    {
        var graphics = options.Value;
        SdlGuard.Check(
            SDL_Init(SDL_InitFlags.SDL_INIT_VIDEO | SDL_InitFlags.SDL_INIT_GAMEPAD),
            "start SDL"
        );

        var flags =
            SDL_WindowFlags.SDL_WINDOW_RESIZABLE | SDL_WindowFlags.SDL_WINDOW_HIGH_PIXEL_DENSITY;
        if (graphics.Offscreen)
        {
            flags |= SDL_WindowFlags.SDL_WINDOW_HIDDEN;
        }

        Window = SdlGuard.Check(
            SDL_CreateWindow("G-Blitz", graphics.Width, graphics.Height, flags),
            "open the window"
        );
        Device = SdlGuard.Check(
            SDL_CreateGPUDevice(ShaderFormat, graphics.Debug, (byte*)null),
            "open a GPU device (a Vulkan driver is required)"
        );
        SdlGuard.Check(
            SDL_ClaimWindowForGPUDevice(Device, Window),
            "connect the window to the GPU"
        );

        var presentMode = ChoosePresentMode(graphics.VSync);
        SdlGuard.Check(
            SDL_SetGPUSwapchainParameters(
                Device,
                Window,
                SDL_GPUSwapchainComposition.SDL_GPU_SWAPCHAINCOMPOSITION_SDR,
                presentMode
            ),
            "configure presentation"
        );
        OutputFormat = SDL_GetGPUSwapchainTextureFormat(Device, Window);
        logger.LogInformation(
            "GPU driver {Driver}, {PresentMode}, output {Format}",
            SDL_GetGPUDeviceDriver(Device),
            presentMode,
            OutputFormat
        );
    }

    internal SDL_Window* Window { get; }

    internal SDL_GPUDevice* Device { get; }

    /// <summary>The pixel format every frame target uses, so one set of pipelines fits all of them.</summary>
    internal SDL_GPUTextureFormat OutputFormat { get; }

    /// <inheritdoc />
    public void Dispose()
    {
        SDL_WaitForGPUIdle(Device);
        SDL_ReleaseWindowFromGPUDevice(Device, Window);
        SDL_DestroyGPUDevice(Device);
        SDL_DestroyWindow(Window);
        SDL_Quit();
    }

    private SDL_GPUPresentMode ChoosePresentMode(bool vsync)
    {
        // Mailbox never waits either, but doesn't tear; immediate is the fallback.
        SDL_GPUPresentMode[] unsynced =
        [
            SDL_GPUPresentMode.SDL_GPU_PRESENTMODE_MAILBOX,
            SDL_GPUPresentMode.SDL_GPU_PRESENTMODE_IMMEDIATE,
        ];
        foreach (var mode in vsync ? [] : unsynced)
        {
            if (SDL_WindowSupportsGPUPresentMode(Device, Window, mode))
            {
                return mode;
            }
        }

        return SDL_GPUPresentMode.SDL_GPU_PRESENTMODE_VSYNC;
    }
}
