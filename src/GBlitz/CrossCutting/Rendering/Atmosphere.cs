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
}
