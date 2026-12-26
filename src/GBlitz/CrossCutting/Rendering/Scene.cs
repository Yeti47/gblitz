using System.Numerics;

namespace GBlitz.CrossCutting.Rendering;

/// <summary>Everything needed to draw one frame.</summary>
/// <param name="camera">The viewpoint.</param>
/// <param name="model">The model to draw.</param>
/// <param name="transforms">One model-to-world matrix per copy of the model (rotation and translation only).</param>
/// <param name="shadowRadius">Radius around the origin in which shadows are drawn; smaller is sharper.</param>
public readonly ref struct Scene(
    Camera camera,
    GpuModel model,
    ReadOnlySpan<Matrix4x4> transforms,
    float shadowRadius
)
{
    /// <summary>The viewpoint.</summary>
    public Camera Camera { get; } = camera;

    /// <summary>The model to draw.</summary>
    public GpuModel Model { get; } = model;

    /// <summary>One model-to-world matrix per copy of the model.</summary>
    public ReadOnlySpan<Matrix4x4> Transforms { get; } = transforms;

    /// <summary>Radius around the origin in which shadows are drawn.</summary>
    public float ShadowRadius { get; } = shadowRadius;
}
