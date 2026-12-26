using System.Numerics;
using SDL;
using static SDL.SDL3;

namespace GBlitz.CrossCutting.Platform;

/// <summary>What the user did since the last frame.</summary>
/// <param name="Drag">Mouse movement with the left button held, in pixels.</param>
/// <param name="Zoom">Mouse wheel steps; positive is towards the subject.</param>
/// <param name="Quit">The window was closed or Escape was pressed.</param>
public readonly record struct ViewerInput(Vector2 Drag, float Zoom, bool Quit);

/// <summary>Reads the input for looking around a scene.</summary>
public interface IViewerInputReader
{
    /// <summary>Handles all pending window events. Call once per frame.</summary>
    /// <returns>What happened since the last call.</returns>
    ViewerInput Read();
}

/// <inheritdoc />
/// <param name="graphics">SDL has to be running before its events can be read.</param>
public sealed unsafe class SdlViewerInputReader(GraphicsContext graphics) : IViewerInputReader
{
    /// <inheritdoc />
    public ViewerInput Read()
    {
        var drag = Vector2.Zero;
        var zoom = 0f;
        var quit = false;
        SDL_Event e;
        while (SDL_PollEvent(&e))
        {
            switch (e.Type)
            {
                case SDL_EventType.SDL_EVENT_QUIT:
                case SDL_EventType.SDL_EVENT_KEY_DOWN when e.key.key == SDL_Keycode.SDLK_ESCAPE:
                    quit = true;
                    break;
                case SDL_EventType.SDL_EVENT_MOUSE_MOTION
                    when e.motion.windowID == SDL_GetWindowID(graphics.Window)
                        && (e.motion.state & SDL_MouseButtonFlags.SDL_BUTTON_LMASK) != 0:
                    drag += new Vector2(e.motion.xrel, e.motion.yrel);
                    break;
                case SDL_EventType.SDL_EVENT_MOUSE_WHEEL:
                    zoom += e.wheel.y;
                    break;
            }
        }

        return new ViewerInput(drag, zoom, quit);
    }
}
