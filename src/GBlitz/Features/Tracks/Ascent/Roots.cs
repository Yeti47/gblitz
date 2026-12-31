using System.Numerics;
using GBlitz.CrossCutting.Models;
using GBlitz.Features.Tracks.Rocks;
using GBlitz.Simulation.Tracks;

namespace GBlitz.Features.Tracks.Ascent;

/// <summary>
/// The roots of Yggdrasil, which the tube below the ground leads through: along its walls, across it as pillars, and out of both
/// holes over the clearings. Golden sap runs down the pillars, and golden collars hold the walls.
/// </summary>
/// <param name="track">The track.</param>
/// <param name="field">The land above.</param>
internal sealed class Roots(Track track, LandField field)
{
    /// <summary>How far roots stand out of the wall at most: gliders fly above them.</summary>
    public const float HighestCrest = 0.45f;

    private const int WallRoots = 17;
    private const float WallStep = 3; // metres
    private const float Buried = -0.7f; // a crest that is out of sight
    private const float Creep = 120; // how far they reach out of the tube, along the road
    private const int Strands = 4; // of a pillar
    private const int GroundRoots = 14; // one between any two of the standing stones

    private readonly Random _random = new(23);
    private readonly RootMesh _roots = new();
    private readonly RootMesh _pillars = new();
    private readonly RootMesh _sap = new();
    private readonly MeshBuilder _bands = new(AscentMaterials.GoldTile);
    private readonly MeshBuilder _lights = new();

    /// <summary>Lets them grow, always in the same way.</summary>
    /// <returns>Their parts, in blocks.</returns>
    public IEnumerable<MeshData> Build()
    {
        for (var i = 0; i < WallRoots; i++)
        {
            AddWallRoot(i);
        }

        // the layout has two obstacles for every pillar, one at either end
        var obstacles = track.Layout.Obstacles;
        for (var i = 0; i < obstacles.Count; i += 2)
        {
            AddPillar(obstacles[i]);
            AddFoot(obstacles[i]);
            AddFoot(obstacles[i + 1]);
        }

        foreach (var hole in (ReadOnlySpan<Vector2>)[field.Entry, field.Exit])
        {
            for (var i = 0; i < GroundRoots; i++)
            {
                AddGroundRoot(hole, i * MathF.Tau / GroundRoots);
            }
        }

        AddCollars();
        return
        [
            .. _roots.Build("Roots", AscentMaterials.Bark),
            .. _pillars.Build("Root pillars", AscentMaterials.PaleBark),
            .. _sap.Build("Sap", AscentMaterials.Glow),
            .. Blocks.Split(_bands.Build("Collars", AscentMaterials.Gold)),
            .. Blocks.Split(_lights.Build("Collar lights", AscentMaterials.Glow)),
        ];
    }

    /// <summary>A root that winds along the wall, and goes in and out of it. Some reach out of the tube at its ends.</summary>
    private void AddWallRoot(int index)
    {
        var seed = new Vector3(index * 7.3f, 1.7f, 4.1f);
        var thickness = 0.7f + 1.1f * _random.NextSingle();
        var first = (index + 0.5f) / WallRoots * 2 - 1;
        var line = new List<RootKnot>();
        var (start, end) = (GlorysAscent.GroundEntry, GlorysAscent.GroundExit);
        for (var at = start - Creep; at <= end + Creep; at += WallStep)
        {
            var frame = track.FrameAt(at);
            // from -1 to 1 around; straight outside, where it could get to an edge
            var inside = Math.Clamp(at, start, end);
            var share =
                first
                + (inside - start) / 1500
                + 0.22f * Noise.At(seed + Vector3.UnitZ * inside / 75);
            share = MathF.IEEERemainder(share, 2);
            var outside = MathF.Abs(at - inside) / Creep;
            var radius = thickness * (1 + 0.3f * Noise.At(seed + Vector3.UnitX * at / 40));
            radius *= 1 - 0.85f * outside;
            var crest = 0.1f + 0.9f * Noise.At(seed + Vector3.UnitY * at / 55);
            crest = MathF.Min(crest, HighestCrest) - (HighestCrest - Buried) * outside * outside;
            if (!frame.IsClosed && MathF.Abs(share) > 0.8f)
            {
                crest = Buried; // too close to an edge
            }

            var lateral = share * frame.HalfWidth;
            crest = float.Lerp(Buried, crest, RoomAt(at, lateral, radius));
            var wall = frame.At(lateral);
            line.Add(new RootKnot(wall.Position + wall.Up * (crest - radius), radius));
        }

        _roots.Add(line, sides: 14);
    }

    /// <summary>0 where a root would cover a booster pad or get in the way of the fan, and 1 a little away from there.</summary>
    private float RoomAt(float distance, float lateral, float radius)
    {
        const float fade = 8;
        var room = MathF.Abs(track.Difference(GlorysAscent.FanPlace, distance)) - 5;
        foreach (var pad in track.Layout.BoosterPads)
        {
            var along = MathF.Abs(track.Difference(pad.Start + pad.Length / 2, distance));
            room = MathF.Min(
                room,
                MathF.Max(
                    along - pad.Length / 2 - 1,
                    MathF.Abs(lateral - pad.Lateral) - pad.Width / 2 - radius
                )
            );
        }

        return Math.Clamp(room / fade, 0, 1);
    }

    /// <summary>Strands wound around each other, from wall to wall through the tube's axis, with sap between them.</summary>
    private void AddPillar(in Obstacle obstacle)
    {
        const float orbit = 1.5f;
        const float strand = 1.4f; // together, they are as thick as the obstacle
        const float groove = 2.0f; // where two of them meet
        const float buried = 2.5f;
        const float step = 1.2f;
        const float winding = 1.15f; // turns, from wall to wall
        var foot = track.FrameAt(obstacle.Distance).At(obstacle.Lateral);
        const float height = 2 * GlorysAscent.TubeRadius;
        for (var i = 0; i < Strands; i++)
        {
            var (wood, sap) = (new List<RootKnot>(), new List<RootKnot>());
            var seed = new Vector3(i * 3.1f, obstacle.Distance, 0);
            for (var up = -buried; up <= height + buried; up += step)
            {
                var angle = (i + winding * Strands * up / height) * MathF.Tau / Strands;
                var rough = Noise.At(seed + Vector3.UnitZ * up / 6);
                wood.Add(new(Place(angle, orbit - 0.2f * rough, up), strand * (1 + 0.1f * rough)));
                sap.Add(new(Place(angle + MathF.PI / Strands, groove, up), 0.36f + 0.14f * rough));
            }

            _pillars.Add(wood, sides: 12);
            _sap.Add(sap, sides: 6);
        }

        Vector3 Place(float angle, float radius, float up)
        {
            var (sin, cos) = MathF.SinCos(angle);
            return foot.Position
                + foot.Up * up
                + foot.Right * (sin * radius)
                + foot.Forward * (cos * radius);
        }
    }

    /// <summary>Where a pillar meets the wall, its roots spread over it.</summary>
    private void AddFoot(in Obstacle obstacle)
    {
        const int count = 9;
        const int steps = 12;
        for (var i = 0; i < count; i++)
        {
            var angle = (i + 0.6f * _random.NextSingle()) * MathF.Tau / count;
            var reach = 9 + 9 * _random.NextSingle();
            var bend = 0.9f * (_random.NextSingle() - 0.5f);
            var line = new List<RootKnot>();
            for (var j = 0; j <= steps; j++)
            {
                var share = (float)j / steps;
                var (sin, cos) = MathF.SinCos(angle + bend * share);
                var away = float.Lerp(1.5f, reach, share);
                var wall = track
                    .FrameAt(obstacle.Distance + cos * away)
                    .At(obstacle.Lateral + sin * away);
                var radius = float.Lerp(1.3f, 0.25f, share);
                var crest = float.Lerp(HighestCrest, -0.1f, share * share);
                line.Add(new RootKnot(wall.Position + wall.Up * (crest - radius), radius));
            }

            _roots.Add(line, sides: 10);
        }
    }

    /// <summary>A root that comes up beside a hole, over its rim, and winds between the stones towards the woods.</summary>
    private void AddGroundRoot(Vector2 hole, float angle)
    {
        const float start = LandMesh.HoleRadius + 4.5f;
        const float step = 2;
        const float arc = 11; // from below the ground to the top: any tighter, and it would fold
        const float rim = 1.4f; // the paving, and a little more
        const float rimEnd = LandMesh.HoleRadius + 9;
        const float fork = StoneCircle.Radius + 9;
        var thickness = 2.9f + 1.2f * _random.NextSingle();
        var seed = new Vector3(angle * 5, hole.X, 2);
        foreach (var branch in (ReadOnlySpan<int>)[-1, 1])
        {
            var reach = 95 + 65 * _random.NextSingle();
            var spread = branch * (0.10f + 0.16f * _random.NextSingle());
            var (line, sap) = (new List<RootKnot>(), new List<RootKnot>());
            for (var away = start; away <= reach; away += step)
            {
                var share = (away - start) / (reach - start);
                var beyond = MathF.Max(0, away - fork) / (reach - fork);
                // straight between the stones, and then as it likes
                var turn = angle + spread * MathF.Sqrt(beyond);
                turn += 0.10f * MathF.Min(1, beyond * 3) * Noise.At(seed + Vector3.One * away / 22);
                var (sin, cos) = MathF.SinCos(turn);
                var place = hole + new Vector2(sin, cos) * away;
                var risen = SmoothStep((away - start) / arc);
                var radius = float.Lerp(thickness, 0.3f, share) * (0.6f + 0.4f * risen);
                var ground = field.HeightAt(place) + rim * (1 - SmoothStep((away - rimEnd) / arc));
                // it starts below the ground, and never lies on it like a hose
                var lying = 0.15f + 0.5f * Noise.At(seed + Vector3.UnitX * away / 14);
                var rise = float.Lerp(-1.6f, lying, risen);
                var middle = new Vector3(place.X, ground + radius * rise, place.Y);
                line.Add(new(middle, radius));

                // a vein that winds along its back: from far up, this is what shows where the road leads
                var lean = 0.7f * Noise.At(seed + Vector3.UnitZ * away / 9);
                var across = new Vector3(cos, 0, -sin);
                var back = Vector3.UnitY * MathF.Cos(lean) + across * MathF.Sin(lean);
                sap.Add(new(middle + back * radius, 0.55f * (1 - share) + 0.05f));
            }

            _roots.Add(line, sides: 10);
            _sap.Add(sap, sides: 6);
        }
    }

    /// <summary>Golden bands around the inside of the tube, with a line of light on either side.</summary>
    private void AddCollars()
    {
        // where the wall changes, and clear of the fan, the pillars, and the booster pads
        const float length = GlorysAscent.GroundExit - GlorysAscent.GroundEntry;
        foreach (
            var at in (ReadOnlySpan<float>)
                [0, 130, 300, 460, 630, 800, 970, 1130, 1300, 1450, 1630, length]
        )
        {
            const float half = 1.6f;
            const float light = 0.35f;
            var middle = GlorysAscent.GroundEntry + at;
            AddBand(_bands, middle - half, middle + half, 0.12f);
            AddBand(_lights, middle - half - light, middle - half, 0.16f);
            AddBand(_lights, middle + half, middle + half + light, 0.16f);
        }
    }

    private void AddBand(MeshBuilder mesh, float start, float end, float lift)
    {
        const int sides = 64;
        var (from, to) = (track.FrameAt(start), track.FrameAt(end));
        for (var i = 0; i < sides; i++)
        {
            var (left, right) = (Share(i), Share(i + 1));
            mesh.Quad(
                At(from, left),
                At(from, right),
                At(to, right),
                At(to, left),
                from.At((left + right) / 2 * from.HalfWidth).Up
            );
        }

        static float Share(int side) => 2f * side / sides - 1;

        Vector3 At(in TrackFrame frame, float share)
        {
            var place = frame.At(share * frame.HalfWidth);
            return place.Position + place.Up * lift;
        }
    }

    private static float SmoothStep(float share)
    {
        share = Math.Clamp(share, 0, 1);
        return share * share * (3 - 2 * share);
    }
}
