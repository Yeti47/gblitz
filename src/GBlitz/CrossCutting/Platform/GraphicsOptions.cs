namespace GBlitz.CrossCutting.Platform;

/// <summary>How the window and the GPU device are created.</summary>
public sealed class GraphicsOptions
{
    /// <summary>The configuration section these options are bound to.</summary>
    public const string SectionName = "Graphics";

    /// <summary>Width of the window, or of the image when rendering offscreen.</summary>
    public int Width { get; set; } = 1920;

    /// <summary>Height of the window, or of the image when rendering offscreen.</summary>
    public int Height { get; set; } = 1080;

    /// <summary>Waits for the display before showing a frame.</summary>
    public bool VSync { get; set; } = true;

    /// <summary>Keeps the window hidden, for benchmarks and screenshots.</summary>
    public bool Offscreen { get; set; }

    /// <summary>Strength of the motion blur, from 0 (off) to 1.</summary>
    public float MotionBlur { get; set; } = 1;

    /// <summary>Turns on the graphics driver's validation layers, if installed.</summary>
    public bool Debug { get; set; }
}
