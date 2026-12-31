using System.Numerics;
using GBlitz.Simulation.Tracks;

namespace GBlitz.Features.Tracks.Ascent;

/// <summary>Turns the fans to where <see cref="Fan"/> says they are at the race's time.</summary>
/// <param name="track">The track.</param>
internal sealed class TurningFans(Track track) : ICreature
{
    // facing the gliders that come towards it: the model's first blade points to the floor
    private readonly Matrix4x4[] _places =
    [
        .. track.Layout.Fans.Select(fan =>
        {
            var frame = track.FrameAt(fan.Distance);
            return Matrix4x4.CreateWorld(
                frame.Position + frame.Up * fan.Radius,
                frame.Forward, // this is where -Z goes
                frame.Up
            );
        }),
    ];

    private float _clock;

    /// <inheritdoc />
    public void Advance(float distance, float seconds, float clock) => _clock = clock;

    /// <inheritdoc />
    public void Write(Span<Matrix4x4> transforms)
    {
        for (var i = 0; i < _places.Length; i++)
        {
            transforms[i] = Matrix4x4.CreateRotationZ(track.Fans[i].AngleAt(_clock)) * _places[i];
        }
    }
}
