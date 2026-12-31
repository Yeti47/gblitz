using System.Numerics;
using GBlitz.CrossCutting.Models;
using GBlitz.Simulation.Tracks;

namespace GBlitz.Features.Tracks.Reach;

/// <summary>
/// The wiring inside the tunnel, which carries the storm's current back to the coil: bundles of cables along the wall, and
/// copper windings around it. All of it is low, because gliders use the whole wall as their road.
/// </summary>
/// <param name="track">The track.</param>
internal sealed class Tunnel(Track track)
{
    private const float Step = 5; // metres; everything along the tunnel begins and ends at a multiple of it
    private const float Around = MathF.Tau * StormglassReach.TunnelRadius;

    private const int Bundles = 5;
    private const float BundleRoom = 5; // how far a bundle strays to either side: never into the next one
    private const float CableRadius = 0.16f;
    private const float CableSpacing = 0.46f;
    private const float BracketSpacing = 15;

    private const float WindingSpacing = 120;
    private const int Turns = 8;
    private const float TurnWidth = 0.5f; // along the tunnel
    private const float WindingRadius = 0.24f;
    private const float FieldRoom = 25; // no winding this close to lightning, which has a ring of its own

    private const float BandLift = 0.24f; // of rings above the wall: cables pass below them
    private const float BandSlope = 0.3f; // metres along the tunnel, from the wall up to there
    private const int BandFaces = 72;
    private const float Tile = 4;

    // Gold, like the lights on the road. White and blue are what hurts here.
    private static readonly Vector3 LiveWire = new(1.7f, 1.05f, 0.16f);

    private readonly MeshBuilder _copper = new();
    private readonly MeshBuilder _insulation = new();
    private readonly MeshBuilder _live = new();
    private readonly MeshBuilder _metal = new();
    private readonly MeshBuilder _charge = new();

    /// <summary>Generates it, always the same.</summary>
    /// <param name="materials">The surfaces.</param>
    /// <returns>Its parts, in world space.</returns>
    public IEnumerable<MeshData> Build(ReachMaterials materials)
    {
        var (start, end) = ClosedPart();
        AddBundles(start, end);
        AddWindings(start, end);
        foreach (var distance in FieldsOf(track))
        {
            AddRing(distance, halfWidth: 1.3f, _charge);
        }

        // what the cables come out of
        AddRing(start + 1, halfWidth: 1, _live);
        AddRing(end - 1, halfWidth: 1, _live);

        return
        [
            _copper.Build("Tunnel copper", OnTheWall(materials.Copper)),
            _insulation.Build(
                "Tunnel cables",
                OnTheWall(materials.Metal) with
                {
                    BaseColor = new Vector4(0.10f, 0.09f, 0.13f, 1),
                    Metallic = 0,
                }
            ),
            _metal.Build("Tunnel rings", OnTheWall(materials.Metal)),
            _live.Build("Tunnel live wires", ReachMaterials.Glowing(LiveWire)),
            _charge.Build("Tunnel ring lights", ReachMaterials.Glowing(ReachMaterials.Charge)),
        ];

        // drawn like the wall itself, which knows that no sun gets here
        static MaterialData OnTheWall(MaterialData material) =>
            material with
            {
                Surface = SurfaceKind.Track,
                Tile = Tile,
            };
    }

    /// <summary>Where lightning turns in the tunnel.</summary>
    private static IEnumerable<float> FieldsOf(Track track) =>
        track
            .Layout.ElectricFields.Where(field => track.FrameAt(field.Distance).IsClosed)
            .Select(field => field.Distance)
            .Distinct();

    private (float Start, float End) ClosedPart()
    {
        var first = (int)MathF.Ceiling(StormglassReach.TunnelStart / Step);
        var last = (int)(StormglassReach.TunnelEnd / Step);
        while (!track.FrameAt(first * Step).IsClosed)
        {
            first++;
        }

        while (!track.FrameAt(last * Step).IsClosed)
        {
            last--;
        }

        return (first * Step, last * Step);
    }

    private void AddBundles(float start, float end)
    {
        var random = new Random(12);
        for (var bundle = 0; bundle < Bundles; bundle++)
        {
            var middle = (bundle + 0.5f) * Around / Bundles;
            var way = Route(random, start, end, middle);
            // from left to right: copper, the live wire, and two in black
            AddCable(_copper, way, -1.5f * CableSpacing, CableRadius);
            AddCable(_live, way, -0.5f * CableSpacing, CableRadius * 0.6f);
            AddCable(_insulation, way, 0.5f * CableSpacing, CableRadius);
            AddCable(_insulation, way, 1.5f * CableSpacing, CableRadius);
            AddBrackets(way);
        }
    }

    /// <summary>The way of a bundle: straight on, and now and then aslant to another place, as electricians do it.</summary>
    private static Vector2[] Route(Random random, float start, float end, float middle)
    {
        const int slant = 2; // steps that it takes to change sides
        var places = new List<Vector2>();
        var (lateral, target) = (middle + BundleRoom * (2 * random.NextSingle() - 1), 0f);
        var (untilTurn, turning) = (random.Next(4, 16), 0);
        for (var at = start; at <= end; at += Step)
        {
            places.Add(new Vector2(lateral, at));
            if (turning > 0)
            {
                lateral += (target - lateral) / turning--;
            }
            else if (--untilTurn == 0)
            {
                (untilTurn, turning) = (random.Next(8, 22), slant);
                target = middle + BundleRoom * (2 * random.NextSingle() - 1);
            }
        }

        return [.. places];
    }

    /// <summary>A cable that lies on the wall. Its lower half would be invisible, so there is none.</summary>
    /// <param name="mesh">Receives it.</param>
    /// <param name="way">Places on the wall: metres across the track, and along it.</param>
    /// <param name="beside">How far it is to the right of them.</param>
    /// <param name="radius">Its radius.</param>
    private void AddCable(MeshBuilder mesh, Vector2[] way, float beside, float radius)
    {
        const int faces = 4;
        var before = new uint[faces + 1];
        // the image follows the cable, not the wall: around a winding, it would be stretched beyond recognition
        var length = 0f;
        for (var i = 0; i < way.Length; i++)
        {
            length += i > 0 ? Vector2.Distance(way[i], way[i - 1]) : 0;
            var direction = Vector2.Normalize(
                way[Math.Min(i + 1, way.Length - 1)] - way[Math.Max(i - 1, 0)]
            );
            var wall = track.FrameAt(way[i].Y).At(way[i].X + beside);
            // across the cable, along the wall
            var right = Vector3.Normalize(wall.Right * direction.Y - wall.Forward * direction.X);
            var ring = new uint[faces + 1];
            for (var j = 0; j <= faces; j++)
            {
                var (sin, cos) = MathF.SinCos((j - faces / 2) * MathF.PI / faces);
                var normal = Vector3.Normalize(right * sin + wall.Up * cos);
                ring[j] = mesh.Add(
                    Painted(wall.Position + normal * radius, normal, beside + j * radius, length)
                );
            }

            for (var j = 0; i > 0 && j < faces; j++)
            {
                mesh.Triangle(before[j], before[j + 1], ring[j + 1]);
                mesh.Triangle(before[j], ring[j + 1], ring[j]);
            }

            before = ring;
        }
    }

    /// <summary>What holds a bundle on the wall.</summary>
    private void AddBrackets(Vector2[] way)
    {
        const float height = 0.23f; // just above the cables
        const float half = 0.28f; // along the tunnel
        const float slope = 0.12f;
        const float width = 2.1f * CableSpacing + CableRadius;
        const int every = (int)(BracketSpacing / Step);
        for (var i = every; i < way.Length - 1; i += every)
        {
            if (MathF.Abs(way[i + 1].X - way[i - 1].X) > 0.01f)
            {
                continue; // not where it is aslant
            }

            var (x, z) = (way[i].X, way[i].Y);
            var (left, right) = (x - width, x + width);
            var (near, far) = (z - half, z + half);
            AddFace(
                (left, near, height),
                (right, near, height),
                (right, far, height),
                (left, far, height)
            );
            AddFace(
                (left - slope, near - slope, 0),
                (right + slope, near - slope, 0),
                (right, near, height),
                (left, near, height)
            );
            AddFace(
                (left, far, height),
                (right, far, height),
                (right + slope, far + slope, 0),
                (left - slope, far + slope, 0)
            );
            AddFace(
                (left - slope, near - slope, 0),
                (left, near, height),
                (left, far, height),
                (left - slope, far + slope, 0)
            );
            AddFace(
                (right, near, height),
                (right + slope, near - slope, 0),
                (right + slope, far + slope, 0),
                (right, far, height)
            );
        }
    }

    /// <summary>A flat piece of metal between four places: metres across the track, along it, and above the wall.</summary>
    private void AddFace(
        (float X, float Z, float Y) a,
        (float X, float Z, float Y) b,
        (float X, float Z, float Y) c,
        (float X, float Z, float Y) d
    )
    {
        var (first, second, third, last) = (At(a), At(b), At(c), At(d));
        var normal = Vector3.Normalize(Vector3.Cross(third - first, last - second));
        var index = _metal.Add(Painted(first, normal, a.X, a.Z));
        _metal.Add(Painted(second, normal, b.X, b.Z));
        _metal.Add(Painted(third, normal, c.X, c.Z));
        _metal.Add(Painted(last, normal, d.X, d.Z));
        _metal.Triangle(index, index + 1, index + 2);
        _metal.Triangle(index, index + 2, index + 3);

        Vector3 At((float X, float Z, float Y) place)
        {
            var wall = track.FrameAt(place.Z).At(place.X);
            return wall.Position + wall.Up * place.Y;
        }
    }

    /// <summary>Coils on the inside of the wall. They also show how fast the wall goes by.</summary>
    private void AddWindings(float start, float end)
    {
        const int jointsPerTurn = 44;
        const float length = Turns * TurnWidth;
        for (
            var at = start + WindingSpacing / 2;
            at < end - WindingSpacing / 4;
            at += WindingSpacing
        )
        {
            if (FieldsOf(track).Any(field => MathF.Abs(field - at - length / 2) < FieldRoom))
            {
                continue;
            }

            var from = at;
            var way = Enumerable
                .Range(0, Turns * jointsPerTurn + 1)
                .Select(i => (float)i / jointsPerTurn)
                .Select(turn => new Vector2(turn * Around, from + turn * TurnWidth))
                .ToArray();
            AddCable(_copper, way, beside: 0, WindingRadius);
            AddRing(at - 0.6f, halfWidth: 0.35f, _live);
            AddRing(at + length + 0.6f, halfWidth: 0.35f, _live);
        }
    }

    /// <summary>A band of metal around the wall, whose edges shine.</summary>
    private void AddRing(float distance, float halfWidth, MeshBuilder edges)
    {
        AddBand(edges, (distance - halfWidth - BandSlope, 0), (distance - halfWidth, BandLift));
        AddBand(_metal, (distance - halfWidth, BandLift), (distance + halfWidth, BandLift));
        AddBand(edges, (distance + halfWidth, BandLift), (distance + halfWidth + BandSlope, 0));
    }

    private void AddBand(
        MeshBuilder mesh,
        (float Distance, float Lift) start,
        (float Distance, float Lift) end
    )
    {
        var (from, to) = (track.FrameAt(start.Distance), track.FrameAt(end.Distance));
        var rise = (end.Lift - start.Lift) / (end.Distance - start.Distance);
        for (var i = 0; i < BandFaces; i++)
        {
            var (left, right) = (LateralOf(i), LateralOf(i + 1));
            var first = mesh.Add(At(from, left, start));
            mesh.Add(At(from, right, start));
            mesh.Add(At(to, right, end));
            mesh.Add(At(to, left, end));
            mesh.Triangle(first, first + 1, first + 2);
            mesh.Triangle(first, first + 2, first + 3);
        }

        static float LateralOf(int index) => ((float)index / BandFaces - 0.5f) * Around;

        Vertex At(in TrackFrame frame, float lateral, (float Distance, float Lift) edge)
        {
            var place = frame.At(lateral);
            return Painted(
                place.Position + place.Up * edge.Lift,
                Vector3.Normalize(place.Up - place.Forward * rise),
                lateral,
                edge.Distance
            );
        }
    }

    /// <summary>For the shader, all of this is a road without any strips, as wide as the wall.</summary>
    private static Vertex Painted(Vector3 place, Vector3 normal, float lateral, float distance) =>
        new(place, normal, new Vector4(Around / 2, 0, 0, 0), new Vector2(lateral, distance));
}
