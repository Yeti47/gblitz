namespace GBlitz.Simulation.Gliders;

/// <summary>A glider's health. Collisions wear it down, recharge strips restore it, and without any the race is over.</summary>
/// <param name="durability">See <see cref="GliderTuning.Durability"/>.</param>
public sealed class Hull(float durability)
{
    private const float CriticalHealth = 0.25f;

    // One mistake never destroys a healthy glider, not even a wall at full speed.
    private const float MaxDamagePerImpact = 0.45f;

    private const float RechargeSeconds = 3; // from nothing to full

    // Scraping along a rail for a second is as bad as hitting it at this speed.
    private const float ScrapeSpeed = 20;
    private const float FullScrapeSpeed = 60; // m/s along the rail; gentler when slower

    // Driving on a burning surface for a second is as bad as hitting something at this speed.
    private const float BurnSpeed = 28;

    /// <summary>What is left, from 1 down to 0.</summary>
    public float Health { get; private set; } = 1;

    /// <summary>Nothing is left. There is no way back from this.</summary>
    public bool IsDestroyed => Health <= 0;

    /// <summary>The next collision could be the last one.</summary>
    public bool IsCritical => Health is > 0 and < CriticalHealth;

    /// <summary>It is being restored right now. Not the case when nothing is missing.</summary>
    public bool IsRecharging { get; private set; }

    /// <summary>It is losing health to a burning surface right now.</summary>
    public bool IsBurning { get; private set; }

    /// <summary>Everything given up on purpose so far, as opposed to damage.</summary>
    public float Spent { get; private set; }

    /// <summary>Takes no more damage, because the race is decided.</summary>
    internal bool IsProtected { get; set; }

    /// <summary>Takes the damage of a collision.</summary>
    /// <param name="kind">What was hit. Landings are harmless: the air cushion takes them.</param>
    /// <param name="speed">Speed towards it, in m/s.</param>
    internal void Hit(ImpactKind kind, float speed)
    {
        if (kind != ImpactKind.Landing)
        {
            Lose(MathF.Min(speed / durability, MaxDamagePerImpact));
        }
    }

    /// <summary>Takes the damage of touching a rail for one step.</summary>
    /// <param name="speed">Speed along the rail, in m/s.</param>
    /// <param name="seconds">Length of the step.</param>
    internal void Scrape(float speed, float seconds) =>
        Lose(Math.Clamp(speed / FullScrapeSpeed, 0, 1) * ScrapeSpeed / durability * seconds);

    /// <summary>To be called in every step, on a hazard strip or not. Being fast is what helps: it is over sooner.</summary>
    /// <param name="isOnHazard">Whether the glider drives on one.</param>
    /// <param name="seconds">Length of the step.</param>
    internal void Burn(bool isOnHazard, float seconds)
    {
        IsBurning = isOnHazard && !IsDestroyed;
        if (IsBurning)
        {
            Lose(BurnSpeed / durability * seconds);
        }
    }

    /// <summary>Gives up health in exchange for something.</summary>
    /// <param name="amount">Share of the full health. Has to be less than what is left.</param>
    internal void Spend(float amount)
    {
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(amount, Health);
        Health -= amount;
        Spent += amount;
    }

    /// <summary>To be called in every step, on a recharge strip or not.</summary>
    /// <param name="isOnStrip">Whether the glider hovers above one.</param>
    /// <param name="seconds">Length of the step.</param>
    internal void Recharge(bool isOnStrip, float seconds)
    {
        IsRecharging = isOnStrip && Health is > 0 and < 1;
        if (IsRecharging)
        {
            Health = MathF.Min(1, Health + seconds / RechargeSeconds);
        }
    }

    private void Lose(float amount)
    {
        if (!IsProtected)
        {
            Health = MathF.Max(0, Health - amount);
        }
    }
}
