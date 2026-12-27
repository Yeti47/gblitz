using System.Globalization;
using GBlitz.Simulation.Gliders;

namespace GBlitz.Features.Race;

/// <summary>Reads <see cref="RaceOptions.Tune"/>.</summary>
internal static class TuneOption
{
    private static readonly Dictionary<string, GliderStat> Names = new(
        StringComparer.OrdinalIgnoreCase
    )
    {
        ["durability"] = GliderStat.Durability,
        ["speed"] = GliderStat.MaxSpeed,
        ["turbo"] = GliderStat.Turbo,
        ["aero"] = GliderStat.Aerodynamics,
        ["acceleration"] = GliderStat.Acceleration,
        ["grip"] = GliderStat.Grip,
    };

    /// <summary>Applies the changes, one after the other.</summary>
    /// <param name="original">The glider's own stats.</param>
    /// <param name="changes">Names and signed points, separated by commas.</param>
    /// <returns>The changed stats.</returns>
    public static GliderStats Apply(GliderStats original, string changes)
    {
        var stats = original;
        const StringSplitOptions clean =
            StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries;
        foreach (var change in changes.Split(',', clean))
        {
            var sign = change.IndexOfAny(['+', '-']);
            if (
                sign < 0
                || !Names.TryGetValue(change[..sign].Trim(), out var stat)
                || !float.TryParse(
                    change[sign..],
                    NumberStyles.Float,
                    CultureInfo.InvariantCulture,
                    out var points
                )
            )
            {
                throw new FormatException(
                    $"Can't read '{change}' in --tune. Write it like speed+2,grip-1. Stats: {string.Join(", ", Names.Keys)}."
                );
            }

            if (!stats.TryShift(stat, points, out stats))
            {
                throw new FormatException(
                    $"'{change}' in --tune goes too far: every stat has to stay from {GliderStats.Min} to {GliderStats.Max}."
                );
            }
        }

        if (!stats.IsTuningOf(original))
        {
            throw new FormatException(
                $"'{changes}' in --tune goes too far: no stat may end up more than {GliderStats.MaxTuning} points from the glider's own. That would be {stats}, instead of {original}."
            );
        }

        return stats;
    }
}
