using System.Numerics;
using GBlitz.Simulation.Tracks;

namespace GBlitz.Features.Tracks.Peak;

/// <summary>
/// The spirit of Blizzard Peak. It sits on its hill, breathes, and turns its head after the player, while splinters of ice
/// circle it.
/// </summary>
internal sealed class Spirit : ICreature
{
    /// <summary>How many splinters circle it.</summary>
    public const int Splinters = 140;

    /// <summary>Copies of all pieces together: body, head, and splinters.</summary>
    public const int Count = 2 + Splinters;

    /// <summary>How far it turns its head to either side at most, in radians.</summary>
    public const float MaxTurn = 1.15f;

    private const float Scale = 64; // the model is about 10 m high
    private const float HeadScale = 1.16f; // a little larger than life, to be seen from afar
    private const float MaxNod = 0.5f;
    private const float Bow = 1.5f; // lower than it has to, or its muzzle would hide its eyes from below
    private const float Attention = 0.7f; // per second, how quickly the head follows
    private const float BreathTime = 7; // seconds
    private const float Sunk = 0.25f; // of the model, into the snow

    private static readonly Vector3 Neck = new(0, 7.35f, 1.35f); // as in spirit.py, but with Y up
    private static readonly Vector2 Facing = Vector2.Normalize(new Vector2(0.5f, -1)); // the middle of the track

    private readonly Track _track;
    private readonly Vector3 _seat;
    private readonly float _heading = MathF.Atan2(Facing.X, Facing.Y);
    private readonly Orbit[] _orbits;
    private float _turn;
    private float _nod;
    private float _time;

    /// <summary>Lets it sit down.</summary>
    /// <param name="track">The track that it watches.</param>
    public Spirit(Track track)
    {
        _track = track;
        _seat = new Vector3(
            PeakField.Throne.X,
            PeakField.ThroneAltitude - Sunk * Scale,
            PeakField.Throne.Y
        );
        var random = new Random(23);
        _orbits =
        [
            .. Enumerable
                .Range(0, Splinters)
                .Select(_ => new Orbit(
                    Radius: 260 + 330 * random.NextSingle(),
                    Height: 20 + 740 * random.NextSingle(),
                    Phase: random.NextSingle() * MathF.Tau,
                    Speed: 0.05f + 0.09f * random.NextSingle(),
                    Size: 4 + 15 * MathF.Pow(random.NextSingle(), 3)
                )),
        ];
        (_turn, _nod) = LookAt(0);
    }

    /// <inheritdoc />
    public void Advance(float distance, float seconds, float clock)
    {
        _time += seconds;
        var (turn, nod) = LookAt(distance);
        var share = 1 - MathF.Exp(-Attention * seconds);
        _turn = float.Lerp(_turn, turn, share);
        _nod = float.Lerp(_nod, nod, share);
    }

    /// <inheritdoc />
    public void Write(Span<Matrix4x4> transforms)
    {
        var breath = MathF.Sin(_time * MathF.Tau / BreathTime);
        var body =
            Matrix4x4.CreateScale(
                Scale * (1 + 0.006f * breath),
                Scale * (1 + 0.004f * breath),
                Scale * (1 + 0.012f * breath)
            )
            * Matrix4x4.CreateRotationY(_heading)
            * Matrix4x4.CreateTranslation(_seat);
        transforms[0] = body;
        transforms[1] =
            Matrix4x4.CreateScale(Scale * HeadScale)
            * Matrix4x4.CreateRotationX(_nod + 0.015f * breath)
            * Matrix4x4.CreateRotationY(_heading + _turn)
            * Matrix4x4.CreateTranslation(Vector3.Transform(Neck, body));
        for (var i = 0; i < Splinters; i++)
        {
            transforms[2 + i] = Place(_orbits[i]);
        }
    }

    private Matrix4x4 Place(in Orbit orbit)
    {
        var angle = orbit.Phase + _time * orbit.Speed;
        var (sin, cos) = MathF.SinCos(angle);
        var bob = 25 * MathF.Sin(_time * 0.4f + orbit.Phase * 5);
        return Matrix4x4.CreateScale(orbit.Size)
            * Matrix4x4.CreateFromYawPitchRoll(
                _time * 0.5f + orbit.Phase * 3,
                orbit.Phase * 7 + _time * 0.3f,
                orbit.Phase * 11
            )
            * Matrix4x4.CreateTranslation(
                _seat + new Vector3(sin * orbit.Radius, orbit.Height + bob, cos * orbit.Radius)
            );
    }

    /// <summary>How it holds its head to see a place on the track, as far as its neck allows.</summary>
    private (float Turn, float Nod) LookAt(float distance)
    {
        var eyes = _seat + Vector3.UnitY * (Neck.Y * Scale);
        var way = _track.FrameAt(distance).Position - eyes;
        var turn = MathF.IEEERemainder(MathF.Atan2(way.X, way.Z) - _heading, MathF.Tau);
        var nod = MathF.Atan2(-way.Y, new Vector2(way.X, way.Z).Length());
        return (Math.Clamp(turn, -MaxTurn, MaxTurn), Math.Clamp(nod * Bow, -MaxNod, MaxNod));
    }

    /// <summary>The way of a splinter around the spirit.</summary>
    private readonly record struct Orbit(
        float Radius,
        float Height,
        float Phase,
        float Speed,
        float Size
    );
}
