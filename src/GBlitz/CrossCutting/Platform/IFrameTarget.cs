using SDL;

namespace GBlitz.CrossCutting.Platform;

/// <summary>Something a frame can be drawn to: the window, or an image in memory.</summary>
public interface IFrameTarget
{
    /// <summary>Starts a frame, waiting for the previous ones if the GPU is behind.</summary>
    /// <param name="frame">The frame to draw into.</param>
    /// <returns>False when there is nothing to draw to right now, e.g. while the window is minimized.</returns>
    bool TryBegin(out Frame frame);

    /// <summary>Hands a finished frame to the GPU.</summary>
    /// <param name="frame">The frame from <see cref="TryBegin"/>.</param>
    void End(in Frame frame);
}

/// <summary>A frame being recorded.</summary>
public readonly unsafe struct Frame
{
    internal Frame(SDL_GPUCommandBuffer* commands, SDL_GPUTexture* output, uint width, uint height)
    {
        Commands = commands;
        Output = output;
        Width = width;
        Height = height;
    }

    /// <summary>Width in pixels.</summary>
    public uint Width { get; }

    /// <summary>Height in pixels.</summary>
    public uint Height { get; }

    internal SDL_GPUCommandBuffer* Commands { get; }

    internal SDL_GPUTexture* Output { get; }
}
