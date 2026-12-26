using SDL;
using static SDL.SDL3;

namespace GBlitz.CrossCutting.Platform;

/// <summary>Draws to the window.</summary>
/// <param name="graphics">The window and its device.</param>
public sealed unsafe class WindowTarget(GraphicsContext graphics) : IFrameTarget
{
    /// <summary>Changes the text in the window's title bar.</summary>
    /// <param name="title">The new title.</param>
    public void SetTitle(string title) => SDL_SetWindowTitle(graphics.Window, title);

    /// <inheritdoc />
    public bool TryBegin(out Frame frame)
    {
        var commands = SdlGuard.Check(
            SDL_AcquireGPUCommandBuffer(graphics.Device),
            "start a frame"
        );
        SDL_GPUTexture* output;
        uint width;
        uint height;
        SdlGuard.Check(
            SDL_WaitAndAcquireGPUSwapchainTexture(
                commands,
                graphics.Window,
                &output,
                &width,
                &height
            ),
            "get the next window image"
        );
        if (output is null)
        {
            // An acquired command buffer has to be submitted, even without anything in it.
            SDL_SubmitGPUCommandBuffer(commands);
            frame = default;
            return false;
        }

        frame = new Frame(commands, output, width, height);
        return true;
    }

    /// <inheritdoc />
    public void End(in Frame frame) =>
        SdlGuard.Check(SDL_SubmitGPUCommandBuffer(frame.Commands), "submit the frame");
}
