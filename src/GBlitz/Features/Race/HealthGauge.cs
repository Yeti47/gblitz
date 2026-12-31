using GBlitz.Simulation.Gliders;

namespace GBlitz.Features.Race;

/// <summary>Turns a hull's health into something that is easy to notice: what was just lost, and how alarming it is.</summary>
internal sealed class HealthGauge
{
    private const float HoldSeconds = 0.5f; // time to see how much a collision has cost
    private const float DrainRate = 0.7f; // per second
    private const float FlashPerLoss = 4; // a quarter of the health is worth a full flash
    private const float MinDamage = 1e-5f; // less is a rounding error
    private const float FlashFade = 2.2f; // per second

    // slow and soft: it goes on for as long as the health is low
    private const float PulseRate = 1.1f; // per second
    private const float PulseBase = 0.28f;
    private const float PulseStrength = 0.17f;

    // for as long as the surface burns: strong enough to look for a way out
    private const float BurnGlow = 0.55f;
    private const float BurnResponse = 9; // per second

    private float _burn;
    private float _spent;
    private float _hold;
    private float _flash;
    private float _pulse;
    private float _time;

    /// <summary>The health, from 0 to 1.</summary>
    public float Health { get; private set; } = 1;

    /// <summary>The health before the latest losses. Follows <see cref="Health"/> after a moment.</summary>
    public float Recent { get; private set; } = 1;

    /// <summary>How red the picture should get, from 0 to 1.</summary>
    public float Alarm => Math.Clamp(MathF.Max(MathF.Max(_flash, _pulse), _burn), 0, 1);

    /// <summary>Follows the hull.</summary>
    /// <param name="hull">The hull.</param>
    /// <param name="seconds">Time since the last update.</param>
    public void Update(Hull hull, float seconds)
    {
        var loss = Health - hull.Health;
        var damage = loss - MathF.Max(0, hull.Spent - _spent);
        Health = hull.Health;
        _spent = hull.Spent;
        _hold -= seconds;
        _flash = MathF.Max(0, _flash - FlashFade * seconds);
        if (loss > 0)
        {
            _hold = HoldSeconds;
        }

        if (damage > MinDamage)
        {
            _flash = MathF.Min(1, _flash + damage * FlashPerLoss);
        }

        var burn = hull.IsBurning ? BurnGlow : 0;
        _burn += (burn - _burn) * (1 - MathF.Exp(-BurnResponse * seconds));
        Recent = MathF.Max(Health, _hold > 0 ? Recent : Recent - DrainRate * seconds);
        _time = hull.IsCritical ? _time + seconds : 0;
        _pulse = hull.IsCritical
            ? PulseBase - PulseStrength * MathF.Cos(_time * PulseRate * MathF.Tau)
            : 0;
    }
}
