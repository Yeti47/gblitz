using System.Numerics;
using GBlitz.CrossCutting.Rendering.Hud;

namespace GBlitz.CrossCutting.Rendering;

/// <summary>Everything needed to draw one frame.</summary>
public readonly ref struct Scene()
{
    /// <summary>The viewpoint.</summary>
    public required Camera Camera { get; init; }

    /// <summary>The models to draw.</summary>
    public required ReadOnlySpan<SceneModel> Models { get; init; }

    /// <summary>Model-to-world matrices, referred to by <see cref="Models"/>.</summary>
    public required ReadOnlySpan<Matrix4x4> Transforms { get; init; }

    /// <summary>Centre of the area in which shadows are drawn.</summary>
    public Vector3 ShadowCenter { get; init; }

    /// <summary>Radius of the area in which shadows are drawn; smaller is sharper.</summary>
    public required float ShadowRadius { get; init; }

    /// <summary>Height of the endless ground plane.</summary>
    public float GroundHeight { get; init; } = -0.9f; // half a metre below a glider at the origin

    /// <summary>How quickly things fade into the distance, per metre.</summary>
    public float HazeDensity { get; init; } = 0.008f;

    /// <summary>Distance at which things start to fade.</summary>
    public float HazeStart { get; init; }

    /// <summary>The light and the colours.</summary>
    public Atmosphere Atmosphere { get; init; } = Atmosphere.Day;

    /// <summary>
    /// How much of the sky's light arrives, from 0 to 1. For places deep below the ground; the sky itself stays as bright.
    /// </summary>
    public float Daylight { get; init; } = 1;

    /// <summary>Lamps close by, at most <see cref="SceneRenderer.MaxLamps"/>.</summary>
    public ReadOnlySpan<Lamp> Lamps { get; init; }

    /// <summary>Where the camera was in the previous frame. Only needed for motion blur.</summary>
    public Camera PreviousCamera { get; init; }

    /// <summary>
    /// How long the shutter is open, relative to the time since the previous frame. 0 turns motion blur off.
    /// </summary>
    public float Shutter { get; init; }

    /// <summary>How much darker the corners are, from 0 to 1.</summary>
    public float Vignette { get; init; }

    /// <summary>How red the edges of the picture are, from 0 to 1.</summary>
    public float Alarm { get; init; }

    /// <summary>Seconds that have passed, for what moves by itself: lava and smoke.</summary>
    public float Time { get; init; }

    /// <summary>How strongly very bright things glow into their surroundings. 0 leaves it out.</summary>
    public float Bloom { get; init; }

    /// <summary>
    /// Where the screens in the scene are filmed from, when their picture is to be renewed in this frame. Drawing the scene
    /// a second time costs, so not in every frame.
    /// </summary>
    public Camera? Feed { get; init; }

    /// <summary>Whether screens show what <see cref="Feed"/> filmed last, instead of ads.</summary>
    public bool ShowsFeed { get; init; }

    /// <summary>Text and shapes in front of everything.</summary>
    public ReadOnlySpan<HudQuad> Hud { get; init; }
}

/// <summary>A light without a shadow. It shines on gliders, tracks, and other ordinary surfaces.</summary>
/// <param name="Position">Where it is.</param>
/// <param name="Range">Where its light ends, in metres.</param>
/// <param name="Color">Its colour and strength, in linear HDR.</param>
public readonly record struct Lamp(Vector3 Position, float Range, Vector3 Color);

/// <summary>A model in a scene, drawn once per transform.</summary>
/// <param name="Model">The model.</param>
/// <param name="FirstTransform">Index of its first matrix in <see cref="Scene.Transforms"/>.</param>
/// <param name="Copies">How many matrices belong to it.</param>
public readonly record struct SceneModel(GpuModel Model, int FirstTransform, int Copies)
{
    /// <summary>Stays sharp in motion blur, because the camera follows it.</summary>
    public bool MovesWithCamera { get; init; }

    /// <summary>How much of it has dissolved into glowing blocks, from 0 to 1. Only for ordinary surfaces.</summary>
    public float Dissolved { get; init; }
}
