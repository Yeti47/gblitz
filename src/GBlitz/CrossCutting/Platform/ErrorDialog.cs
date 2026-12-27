using SDL;
using static SDL.SDL3;

namespace GBlitz.CrossCutting.Platform;

/// <summary>Tells the player that the game has to close. Works even when SDL couldn't be started.</summary>
internal static unsafe class ErrorDialog
{
    /// <summary>Shows a message and waits until it is closed.</summary>
    /// <param name="message">What went wrong.</param>
    public static void Show(string message) =>
        // not checked: without a dialog, the exception itself is still in the terminal
        SDL_ShowSimpleMessageBox(
            SDL_MessageBoxFlags.SDL_MESSAGEBOX_ERROR,
            "G-Blitz",
            message,
            null
        );
}
