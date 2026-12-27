namespace GBlitz.Simulation.Gliders;

/// <summary>What a glider can be good at. In the order of the stat hexagon, so that opposites are three apart.</summary>
public enum GliderStat
{
    /// <summary>How much damage it can take.</summary>
    Durability,

    /// <summary>How fast it can get.</summary>
    MaxSpeed,

    /// <summary>How strong its turbo is, and how little health that costs.</summary>
    Turbo,

    /// <summary>How well it is controlled in the air.</summary>
    Aerodynamics,

    /// <summary>How quickly it gains speed.</summary>
    Acceleration,

    /// <summary>How well it is controlled on the ground.</summary>
    Grip,
}

/// <summary>
/// A glider's strengths and weaknesses, each from <see cref="Min"/> to <see cref="Max"/>. See docs/stats.md.
/// </summary>
/// <param name="Durability">How much damage it can take.</param>
/// <param name="MaxSpeed">How fast it can get.</param>
/// <param name="Turbo">How strong its turbo is, and how little health that costs.</param>
/// <param name="Aerodynamics">How well it is controlled in the air.</param>
/// <param name="Acceleration">How quickly it gains speed.</param>
/// <param name="Grip">How well it is controlled on the ground.</param>
public readonly record struct GliderStats(
    float Durability,
    float MaxSpeed,
    float Turbo,
    float Aerodynamics,
    float Acceleration,
    float Grip
)
{
    /// <summary>The lowest value of a stat.</summary>
    public const float Min = 0;

    /// <summary>The highest value of a stat.</summary>
    public const float Max = 10;

    /// <summary>How far tuning can move a stat away from the glider's own value.</summary>
    public const float MaxTuning = 2;

    private const float Average = 5;
    private const int Count = 6;

    // Together they cost exactly what is gained, so the sum of all stats never changes.
    private const float OppositeCost = 0.5f;
    private const float NeighborCost = 0.25f; // for either neighbour of the opposite

    // Tolerates rounding errors at the limits.
    private const float Tolerance = 1e-4f;

    /// <summary>Average in everything. Handles exactly like an unchanged <see cref="GliderTuning"/>.</summary>
    public static GliderStats Balanced { get; } =
        new(Average, Average, Average, Average, Average, Average);

    /// <summary>All stats together. The same for every glider, or one would be better than the others.</summary>
    public float Total => Durability + MaxSpeed + Turbo + Aerodynamics + Acceleration + Grip;

    /// <summary>The value of a stat.</summary>
    /// <param name="stat">The stat.</param>
    public float this[GliderStat stat] =>
        stat switch
        {
            GliderStat.Durability => Durability,
            GliderStat.MaxSpeed => MaxSpeed,
            GliderStat.Turbo => Turbo,
            GliderStat.Aerodynamics => Aerodynamics,
            GliderStat.Acceleration => Acceleration,
            GliderStat.Grip => Grip,
            _ => throw new ArgumentOutOfRangeException(nameof(stat), stat, "Unknown stat."),
        };

    /// <summary>
    /// Changes a stat at the cost of its opposite and, half as much, the opposite's two neighbours. Lowering a stat gives
    /// the same amounts back.
    /// </summary>
    /// <param name="stat">The stat to change.</param>
    /// <param name="points">By how much; negative to lower it.</param>
    /// <param name="result">The changed stats.</param>
    /// <returns>False if one of the four stats would leave its range. Nothing is changed then.</returns>
    public bool TryShift(GliderStat stat, float points, out GliderStats result)
    {
        var opposite = Around(stat, Count / 2);
        var shifted = Add(stat, points)
            .Add(opposite, -points * OppositeCost)
            .Add(Around(opposite, 1), -points * NeighborCost)
            .Add(Around(opposite, -1), -points * NeighborCost);

        // Written only once, at the very end: the result may be the same variable as these stats.
        var isPossible = shifted.IsInRange;
        result = isPossible ? shifted : this;
        return isPossible;
    }

    /// <summary>
    /// Changes a stat like <see cref="TryShift"/>, but stays within the limits of tuning: the change ends where the stat
    /// reaches its limit, and what one of the opposing stats can't take is left to the others. Otherwise a stat could not
    /// be lowered just because its opposite is already as high as it may get.
    /// </summary>
    /// <param name="stat">The stat to change.</param>
    /// <param name="points">By how much at most; negative to lower it.</param>
    /// <param name="original">The glider's stats before tuning.</param>
    /// <param name="result">The changed stats.</param>
    /// <returns>False if the stat is already at its limit. Nothing is changed then.</returns>
    public bool TryTune(
        GliderStat stat,
        float points,
        in GliderStats original,
        out GliderStats result
    )
    {
        var direction = MathF.Sign(points);
        var opposite = Around(stat, Count / 2);
        var (left, right) = (Around(opposite, -1), Around(opposite, 1));
        var oppositeRoom = RoomFor(opposite, -direction, original);
        var leftRoom = RoomFor(left, -direction, original);
        var rightRoom = RoomFor(right, -direction, original);
        var amount = MathF.Min(
            MathF.Min(MathF.Abs(points), RoomFor(stat, direction, original)),
            oppositeRoom + leftRoom + rightRoom
        );
        if (amount <= Tolerance)
        {
            result = this;
            return false;
        }

        var oppositeShare = MathF.Min(amount * OppositeCost, oppositeRoom);
        var leftShare = MathF.Min(amount * NeighborCost, leftRoom);
        var rightShare = MathF.Min(amount * NeighborCost, rightRoom);

        // What is left goes to the opposite if possible, and otherwise to its neighbours in equal parts.
        var rest = amount - oppositeShare - leftShare - rightShare;
        var extra = MathF.Min(rest, oppositeRoom - oppositeShare);
        oppositeShare += extra;
        rest -= extra;
        extra = MathF.Min(rest / 2, leftRoom - leftShare);
        leftShare += extra;
        rest -= extra;
        extra = MathF.Min(rest, rightRoom - rightShare);
        rightShare += extra;
        leftShare += rest - extra;

        // Written only once, at the very end: the result may be the same variable as these stats.
        result = Add(stat, direction * amount)
            .Add(opposite, -direction * oppositeShare)
            .Add(left, -direction * leftShare)
            .Add(right, -direction * rightShare);
        return true;
    }

    /// <summary>
    /// Whether these stats can be reached by tuning a glider: no stat is more than <see cref="MaxTuning"/> away from the
    /// original, not even one that only paid for the others. Gliders keep their character that way.
    /// </summary>
    /// <param name="original">The glider's stats before tuning.</param>
    /// <returns>True if they can.</returns>
    public bool IsTuningOf(in GliderStats original)
    {
        for (var stat = GliderStat.Durability; stat <= GliderStat.Grip; stat++)
        {
            if (!(MathF.Abs(this[stat] - original[stat]) <= MaxTuning + Tolerance))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Translates the stats into how the glider handles.</summary>
    /// <returns>The tuning.</returns>
    public GliderTuning ToTuning()
    {
        if (!IsInRange)
        {
            throw new InvalidOperationException(
                $"Every stat has to be from {Min} to {Max}: {this}"
            );
        }

        // Every point changes a value by the same factor: 5 is always the middle, and nothing ever gets to zero.
        var basis = new GliderTuning();
        // Chosen so that a point is worth a similar amount of time, as far as that can be measured: 1% of top speed is about
        // as good as 11% of acceleration.
        var turning = Scale(1.035f, Grip);
        return basis with
        {
            Durability = basis.Durability * Scale(1.12f, Durability),
            TopSpeed = basis.TopSpeed * Scale(1.01f, MaxSpeed),
            Acceleration = basis.Acceleration * Scale(1.11f, Acceleration),

            TurnRate = basis.TurnRate * turning,
            Grip = basis.Grip * Scale(1.07f, Grip),
            SlideGrip = basis.SlideGrip * Scale(1.07f, Grip),
            Braking = basis.Braking * Scale(1.04f, Grip),

            // relative to the turning speed on the ground, which is none of this stat's business
            AirTurn = basis.AirTurn * Scale(1.07f, Aerodynamics) / turning,
            AirGrip = basis.AirGrip * Scale(1.07f, Aerodynamics),
            AirThrust = basis.AirThrust * Scale(1.05f, Aerodynamics),
            HoverTime = basis.HoverTime * Scale(1.06f, Aerodynamics),
            PullDrag = basis.PullDrag / Scale(1.06f, Aerodynamics),

            TurboSpeed = basis.TurboSpeed * Scale(1.05f, Turbo),
            TurboAcceleration = basis.TurboAcceleration * Scale(1.05f, Turbo),
            TurboCost = basis.TurboCost / Scale(1.08f, Turbo),
        };

        static float Scale(float factorPerPoint, float stat) =>
            MathF.Pow(factorPerPoint, stat - Average);
    }

    private bool IsInRange
    {
        get
        {
            for (var stat = GliderStat.Durability; stat <= GliderStat.Grip; stat++)
            {
                if (this[stat] is not (>= Min - Tolerance and <= Max + Tolerance))
                {
                    return false;
                }
            }

            return true;
        }
    }

    /// <summary>How far tuning can still move a stat in a direction (1 or -1).</summary>
    private float RoomFor(GliderStat stat, int direction, in GliderStats original) =>
        MathF.Max(
            0,
            direction > 0
                ? MathF.Min(Max, original[stat] + MaxTuning) - this[stat]
                : this[stat] - MathF.Max(Min, original[stat] - MaxTuning)
        );

    private static GliderStat Around(GliderStat stat, int steps) =>
        (GliderStat)(((int)stat + steps + Count) % Count);

    private GliderStats Add(GliderStat stat, float points) =>
        stat switch
        {
            GliderStat.Durability => this with { Durability = Durability + points },
            GliderStat.MaxSpeed => this with { MaxSpeed = MaxSpeed + points },
            GliderStat.Turbo => this with { Turbo = Turbo + points },
            GliderStat.Aerodynamics => this with { Aerodynamics = Aerodynamics + points },
            GliderStat.Acceleration => this with { Acceleration = Acceleration + points },
            GliderStat.Grip => this with { Grip = Grip + points },
            _ => throw new ArgumentOutOfRangeException(nameof(stat), stat, "Unknown stat."),
        };
}
