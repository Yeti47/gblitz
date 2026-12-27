using System.Numerics;
using System.Runtime.InteropServices;

namespace GBlitz.CrossCutting.Rendering.Hud;

/// <summary>A character or a shape on the screen. Matches <c>Quad</c> in hud.vert.</summary>
/// <param name="Top">Upper left corner (X, Y) and upper right corner (Z, W), in pixels.</param>
/// <param name="Bottom">Lower left corner (X, Y) and lower right corner (Z, W), in pixels.</param>
/// <param name="Uv">Left, top, right and bottom in the font's atlas.</param>
/// <param name="Color">As shown on screen (sRGB), with opacity.</param>
/// <param name="Style">X: 1 smooths the upper and lower edge, 0 leaves them as they are. Y: 1 leaves out the dark rim.</param>
[StructLayout(LayoutKind.Sequential)]
public readonly record struct HudQuad(
    Vector4 Top,
    Vector4 Bottom,
    Vector4 Uv,
    Vector4 Color,
    Vector4 Style
);
