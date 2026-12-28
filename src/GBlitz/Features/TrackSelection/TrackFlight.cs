using System.Numerics;
using GBlitz.CrossCutting.Rendering;
using GBlitz.Simulation.Tracks;

namespace GBlitz.Features.TrackSelection;

/// <summary>A camera that flies along a track, close enough to go through everything a glider goes through.</summary>
/// <param name="track">The track.</param>
internal sealed class TrackFlight(Track track)
{
    private const float Speed = 85; // half of a glider's: there is time to look around
    private const float Height = 6.5f; // below the arches, which are 10 m high
    private const float LookAhead = 38;
    private const float FieldOfView = 68 * MathF.PI / 180;
    private const float Response = 3.5f; // per second, for turning

    private Vector3 _forward = track.FrameAt(0).Forward;
    private Vector3 _up = track.FrameAt(0).Up;

    /// <summary>How far it has come.</summary>
    public float Distance { get; private set; }

    /// <summary>Where it is.</summary>
    public Camera Camera
    {
        get
        {
            var position = PlaceAt(Distance);
            return new Camera(position, position + _forward * LookAhead, FieldOfView) { Up = _up };
        }
    }

    /// <summary>Lets time pass.</summary>
    /// <param name="seconds">Time since the last update.</param>
    public void Update(float seconds)
    {
        Distance = track.Wrap(Distance + Speed * seconds);
        var ahead = PlaceAt(Distance + LookAhead) - PlaceAt(Distance);
        var share = 1 - MathF.Exp(-Response * seconds);
        _forward = Vector3.Normalize(Vector3.Lerp(_forward, Vector3.Normalize(ahead), share));
        _up = Vector3.Normalize(Vector3.Lerp(_up, track.FrameAt(Distance).Up, share));
    }

    private Vector3 PlaceAt(float distance)
    {
        var frame = track.FrameAt(track.Wrap(distance));
        return frame.Position + frame.Up * Height;
    }
}
