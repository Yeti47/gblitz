using System.Numerics;

namespace GBlitz.Features.Race;

/// <summary>The end of a glider: a flash and several fireballs around it.</summary>
internal sealed class Explosion
{
    /// <summary>Number of glowing discs.</summary>
    public const int Count = 14;

    private const float FlashSize = 13;
    private const float FlashSeconds = 0.3f;
    private const float Growth = 9; // per second
    private const float Spread = 3.2f; // about the size of a glider
    private const float LongestDelay = 0.3f;

    private readonly Fireball[] _fireballs = new Fireball[Count];
    private float _age = float.MaxValue;

    /// <summary>Prepares the fireballs.</summary>
    public Explosion()
    {
        var random = new Random(3);
        _fireballs[0] = new Fireball(Vector3.Zero, FlashSize, 0, FlashSeconds);
        for (var i = 1; i < Count; i++)
        {
            var offset = new Vector3(Signed(), Signed() * 0.5f + 0.3f, Signed()) * Spread;
            var size = 1.8f + 2.6f * random.NextSingle();
            var delay = LongestDelay * random.NextSingle();
            _fireballs[i] = new Fireball(offset, size, delay, 0.4f + 0.6f * random.NextSingle());
        }

        float Signed() => random.NextSingle() * 2 - 1;
    }

    /// <summary>Begins.</summary>
    public void Start() => _age = 0;

    /// <summary>Lets time pass.</summary>
    /// <param name="seconds">Time since the last update.</param>
    public void Update(float seconds) => _age += seconds;

    /// <summary>Places the discs, all facing the camera.</summary>
    /// <param name="center">Where the glider was.</param>
    /// <param name="camera">Where the camera is.</param>
    /// <param name="transforms">Room for all of them.</param>
    public void Write(Vector3 center, Vector3 camera, Span<Matrix4x4> transforms)
    {
        for (var i = 0; i < Count; i++)
        {
            var ball = _fireballs[i];
            var age = _age - ball.Delay;
            if (age < 0 || age > ball.Seconds)
            {
                transforms[i] = default; // scaled to nothing
                continue;
            }

            // bursts open, then shrinks away; their light adds up, so this also fades them
            var size =
                ball.Size * (1 - MathF.Exp(-Growth * age)) * MathF.Sqrt(1 - age / ball.Seconds);
            var place = center + ball.Offset * (1 + age);
            transforms[i] =
                Matrix4x4.CreateScale(size)
                * Matrix4x4.CreateWorld(place, Vector3.Normalize(place - camera), Vector3.UnitY);
        }
    }

    private readonly record struct Fireball(Vector3 Offset, float Size, float Delay, float Seconds);
}
