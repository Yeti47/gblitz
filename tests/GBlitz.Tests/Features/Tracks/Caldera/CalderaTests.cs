using System.Numerics;
using GBlitz.Features.Tracks.Caldera;
using GBlitz.Simulation.Tracks;

namespace GBlitz.Tests.Features.Tracks.Caldera;

public sealed class CalderaTests
{
    private static readonly Track Track = new(EmberCaldera.Layout);
    private static readonly CalderaField Field = new(Track);

    [Fact]
    public void Ground_StaysBelowTheTrack()
    {
        var failures = new List<string>();
        for (var distance = 0f; distance < Track.Length; distance += 5)
        {
            var frame = Track.FrameAt(distance);
            foreach (var side in (float[])[-1, 0, 1])
            {
                var place = frame.Position + frame.Right * (side * Track.Layout.HalfWidth);
                var flat = new Vector2(place.X, place.Z);
                // where the road is tilted, rock may be seen poking through, but gliders don't collide with it
                var height =
                    frame.GravityUp == Vector3.UnitY
                        ? Field.HeightAt(flat)
                        : Field.SolidHeightAt(flat);
                if (frame.HasSurface && height > place.Y - 1)
                {
                    failures.Add($"{distance}: ground {height:F0}, track {place.Y:F0}");
                }
            }
        }

        Assert.Empty(failures);
    }

    [Fact]
    public void Dragon_NeverGetsInTheWay_OrIntoTheRock()
    {
        var path = new FlightPath([.. DragonDesign.Route], Track.Length);
        var line = Enumerable
            .Range(0, (int)(Track.Length / 4))
            .Select(i => Track.FrameAt(i * 4))
            .Where(frame => frame.HasSurface)
            .Select(frame => frame.Position)
            .ToArray();
        var failures = new List<string>();
        for (var way = 0f; way < path.Length; way += 8)
        {
            var place = path.At(way);
            // half the track's width, the dragon's girth, and how far it sways
            var tooClose = line.Where(point =>
                    Vector2.Distance(new Vector2(point.X, point.Z), new Vector2(place.X, place.Z))
                        < 13 + 9 + Dragon.Sway
                    && place.Y - point.Y is > -18 and < 26
                )
                .ToArray();
            if (tooClose.Length > 0)
            {
                failures.Add(
                    $"track at {place.X:F0} {place.Y:F0} {place.Z:F0}, track y {tooClose[0].Y:F0}"
                );
            }

            var ground = MathF.Max(Field.HeightAt(new Vector2(place.X, place.Z)), 0);
            if (place.Y < ground + 14)
            {
                failures.Add($"ground {ground:F0} at {place.X:F0} {place.Y:F0} {place.Z:F0}");
            }
        }

        // nor into anyone flying across the crater, however they steer
        var leap = Track.Layout.Gaps.Single();
        var (from, to) = (Track.FrameAt(leap.Start).Position, Track.FrameAt(leap.End).Position);
        for (var way = 0f; way < path.Length; way += 8)
        {
            var place = path.At(way);
            for (var share = 0f; share <= 1.15f; share += 0.02f)
            {
                var flight = Vector3.Lerp(from, to, share);
                var aside = Vector2.Distance(
                    new Vector2(flight.X, flight.Z),
                    new Vector2(place.X, place.Z)
                );
                if (aside < 100 && place.Y < 300)
                {
                    failures.Add($"leap at {place.X:F0} {place.Y:F0} {place.Z:F0}");
                    break;
                }
            }
        }

        Assert.Empty(failures.Where((_, i) => i % 3 == 0));
    }
}
