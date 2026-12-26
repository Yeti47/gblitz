using SDL;
using static SDL.SDL3;

namespace GBlitz.CrossCutting.Platform;

/// <summary>Turns SDL's return codes into exceptions that carry SDL's own explanation.</summary>
internal static unsafe class SdlGuard
{
    public static void Check(bool succeeded, string action)
    {
        if (!succeeded)
        {
            throw Failure(action);
        }
    }

    public static T* Check<T>(T* pointer, string action)
        where T : unmanaged => pointer is not null ? pointer : throw Failure(action);

    private static InvalidOperationException Failure(string action) =>
        new($"Could not {action}: {SDL_GetError()}");
}
