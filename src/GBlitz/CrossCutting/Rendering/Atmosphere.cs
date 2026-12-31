using System.Numerics;

namespace GBlitz.CrossCutting.Rendering;

/// <summary>The light and the colours of a place. All colours are linear; the sky is about as bright as 1.</summary>
public sealed record Atmosphere
{
    /// <summary>A clear, late morning above endless ice.</summary>
    public static Atmosphere Day { get; } = new();

    /// <summary>The sky straight up.</summary>
    public Vector3 Zenith { get; init; } = new(0.10f, 0.22f, 0.50f);

    /// <summary>The sky at the horizon, and the haze that distant things fade into.</summary>
    public Vector3 Horizon { get; init; } = new(0.72f, 0.80f, 0.92f);

    /// <summary>Where the sun is.</summary>
    public Vector3 SunDirection
    {
        get;
        init => field = Vector3.Normalize(value);
    } = Vector3.Normalize(new Vector3(0.55f, 0.75f, 0.45f)); // from the front left

    /// <summary>The sun's light.</summary>
    public Vector3 Sun { get; init; } = new(3.4f, 3.15f, 2.8f);

    /// <summary>The light that comes from below, seen in reflections and undersides.</summary>
    public Vector3 Below { get; init; } = new(0.055f, 0.065f, 0.085f);

    /// <summary>Colour of the ground plane.</summary>
    public Vector3 Ground { get; init; } = new(0.10f, 0.11f, 0.13f);

    /// <summary>Colour of the grid on the ground plane.</summary>
    public Vector3 Grid { get; init; } = new(0.30f, 0.42f, 0.55f);

    /// <summary>How cloudy it is, from 0 to 1. The ground plane becomes a sea of clouds, too.</summary>
    public float Clouds { get; init; }

    /// <summary>A layer of clouds that cameras can be above, in, and below. It hides what is on its other side.</summary>
    public CloudLayer CloudLayer { get; init; }

    /// <summary>How much of the sun comes through the cloud layer where it has no gaps, from 0 to 1.</summary>
    public float SunBelowClouds { get; init; } = 0.25f;

    /// <summary>
    /// A thin layer on the ground. From above, one sees through it; close to the ground, it closes off the view to the sides.
    /// </summary>
    public CloudLayer Mist { get; init; }
}

/// <summary>A level layer of clouds or mist. The default is none at all.</summary>
/// <param name="Base">Altitude where it begins.</param>
/// <param name="Top">Altitude where it ends.</param>
/// <param name="Density">How quickly things disappear in it, per metre.</param>
/// <param name="Color">Its colour in the sun, in linear HDR.</param>
public readonly record struct CloudLayer(float Base, float Top, float Density, Vector3 Color)
{
    /// <summary>
    /// Thin mist on top of it, which softens the clouds and everything that stands in them. X is its density per metre right
    /// above the layer, and Y the height at which a third of that is left. The default is none.
    /// </summary>
    public Vector2 Veil { get; init; }

    private const float Opaque = 4; // times the length that takes away two thirds: less than 2% is left

    /// <summary>Whether it lies between a viewpoint and all of something, and is thick enough to hide it.</summary>
    /// <param name="eye">The viewpoint's altitude.</param>
    /// <param name="low">The lowest point of the thing.</param>
    /// <param name="high">Its highest point.</param>
    /// <returns>True if nothing of it can be seen.</returns>
    public bool Hides(float eye, float low, float high) =>
        (Top - Base) * Density > Opaque && (eye > Top && high < Base || eye < Base && low > Top);
}
