using System.Numerics;

namespace GBlitz.CrossCutting.Rendering;

/// <summary>What a view or a shadow map can see, to leave out whatever lies outside.</summary>
internal readonly struct ViewVolume
{
    private readonly Vector4 _left;
    private readonly Vector4 _right;
    private readonly Vector4 _bottom;
    private readonly Vector4 _top;
    private readonly Vector4 _front; // the near and the far plane, or the other way around where depth is reversed
    private readonly Vector4 _back;

    /// <param name="viewProjection">From the world to clip space, with depths from 0 to 1, in either direction.</param>
    public ViewVolume(in Matrix4x4 viewProjection)
    {
        var m = viewProjection;
        var x = new Vector4(m.M11, m.M21, m.M31, m.M41);
        var y = new Vector4(m.M12, m.M22, m.M32, m.M42);
        var z = new Vector4(m.M13, m.M23, m.M33, m.M43);
        var w = new Vector4(m.M14, m.M24, m.M34, m.M44);
        (_left, _right) = (w + x, w - x);
        (_bottom, _top) = (w + y, w - y);
        (_front, _back) = (z, w - z);
    }

    /// <summary>
    /// Whether any of a box may be seen. A box near a corner of the volume can pass without being seen; none is ever left
    /// out that is.
    /// </summary>
    public bool Sees(Vector3 min, Vector3 max) =>
        Reaches(_left, min, max)
        && Reaches(_right, min, max)
        && Reaches(_bottom, min, max)
        && Reaches(_top, min, max)
        && Reaches(_front, min, max)
        && Reaches(_back, min, max);

    /// <summary>Whether the corner that lies farthest along a plane's normal is on its inner side.</summary>
    private static bool Reaches(Vector4 plane, Vector3 min, Vector3 max) =>
        plane.X * (plane.X > 0 ? max.X : min.X)
            + plane.Y * (plane.Y > 0 ? max.Y : min.Y)
            + plane.Z * (plane.Z > 0 ? max.Z : min.Z)
            + plane.W
        >= 0;
}
