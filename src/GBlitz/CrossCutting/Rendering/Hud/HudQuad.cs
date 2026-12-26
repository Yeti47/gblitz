using System.Numerics;
using System.Runtime.InteropServices;

namespace GBlitz.CrossCutting.Rendering.Hud;

/// <summary>A character or a bar on the screen. Matches <c>Quad</c> in hud.vert.</summary>
/// <param name="Rectangle">Left, top, width and height in pixels.</param>
/// <param name="Uv">Left, top, right and bottom in the font's atlas.</param>
/// <param name="Color">As shown on screen (sRGB), with opacity.</param>
/// <param name="Style">X: how far the top is shifted to the right, in pixels.</param>
[StructLayout(LayoutKind.Sequential)]
public readonly record struct HudQuad(Vector4 Rectangle, Vector4 Uv, Vector4 Color, Vector4 Style);
