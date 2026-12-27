using System.Numerics;
using GBlitz.CrossCutting.Models;
using GBlitz.Simulation.Gliders;

namespace GBlitz.Features.Race;

/// <summary>Sparks from collisions, and from scraping along a rail.</summary>
internal sealed class Sparks
{
    /// <summary>The most sparks at once. The oldest make way for new ones.</summary>
    public const int Count = 120;

    private const float Gravity = 20;
    private const float ScrapingRate = 110; // per second
    private const float DamageRate = 16; // likewise, while the health is critical
    private const float HardHit = 35; // m/s
    private const float Width = 0.05f;
    private const float LengthPerSpeed = 0.03f;

    private readonly Spark[] _sparks = new Spark[Count];
    private readonly Random _random = new(11);
    private int _next;
    private float _due;
    private float _damageDue;

    /// <summary>Throws sparks from a collision.</summary>
    /// <param name="impact">The collision.</param>
    /// <param name="velocity">The glider's velocity.</param>
    public void Burst(in Impact impact, Vector3 velocity)
    {
        var amount = (int)(12 + 50 * Math.Clamp(impact.Speed / HardHit, 0, 1));
        for (var i = 0; i < amount; i++)
        {
            Throw(impact.Position, impact.Away, velocity, spread: 13);
        }
    }

    /// <summary>Throws as many sparks as there can be, for a glider that is destroyed.</summary>
    /// <param name="position">Where it is.</param>
    /// <param name="velocity">Its velocity.</param>
    public void Explode(Vector3 position, Vector3 velocity)
    {
        for (var i = 0; i < Count; i++)
        {
            Throw(position, Vector3.UnitY, velocity, spread: 24);
        }
    }

    /// <summary>Lets time pass, and throws sparks while the glider touches a rail.</summary>
    /// <param name="glider">The glider.</param>
    /// <param name="seconds">Time since the last update.</param>
    public void Update(Glider glider, float seconds)
    {
        for (var i = 0; i < Count; i++)
        {
            ref var spark = ref _sparks[i];
            spark.Life -= seconds;
            spark.Velocity.Y -= Gravity * seconds;
            spark.Position += spark.Velocity * seconds;
        }

        var isScraping = glider.Scraping != 0 && glider.Speed > 15;
        _due = isScraping ? MathF.Min(_due + ScrapingRate * seconds, 10) : 0;
        var isDamaged = glider.Hull.IsCritical && !glider.Teleport.IsActive;
        _damageDue = isDamaged ? MathF.Min(_damageDue + DamageRate * seconds, 5) : 0;
        for (; _damageDue >= 1; _damageDue--)
        {
            Throw(glider.Position - glider.Forward * 1.5f, glider.Up, glider.Velocity, spread: 4);
        }

        for (; _due >= 1; _due--)
        {
            var side = glider.Right * glider.Scraping;
            Throw(glider.Position + side * 2.2f, -side, glider.Velocity, spread: 6);
        }
    }

    /// <summary>Places the sparks.</summary>
    /// <param name="camera">Velocity of the camera: their streaks show how they move in the picture.</param>
    /// <param name="transforms">Room for all of them.</param>
    public void Write(Vector3 camera, Span<Matrix4x4> transforms)
    {
        for (var i = 0; i < Count; i++)
        {
            ref readonly var spark = ref _sparks[i];
            var motion = spark.Velocity - camera;
            var speed = motion.Length();
            transforms[i] =
                spark.Life > 0 && speed > 0.1f
                    ? LightShapes.PlaceStreak(
                        spark.Position,
                        motion / speed,
                        0.08f + MathF.Min(speed * LengthPerSpeed, 1.6f),
                        Width * MathF.Min(1, spark.Life * 4)
                    )
                    : default;
        }
    }

    private void Throw(Vector3 position, Vector3 away, Vector3 velocity, float spread)
    {
        var scatter = new Vector3(Signed(), Signed() + 0.5f, Signed()) * spread;
        _sparks[_next] = new Spark
        {
            Position = position,
            // slower than the glider, so they fall behind
            Velocity =
                velocity * (0.72f + 0.26f * _random.NextSingle())
                + away * (spread * 0.6f)
                + scatter,
            Life = 0.25f + 0.55f * _random.NextSingle(),
        };
        _next = (_next + 1) % Count;

        float Signed() => _random.NextSingle() * 2 - 1;
    }

    private struct Spark
    {
        public Vector3 Position;
        public Vector3 Velocity;
        public float Life;
    }
}
