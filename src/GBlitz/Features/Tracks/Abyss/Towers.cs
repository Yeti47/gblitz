using System.Numerics;
using GBlitz.CrossCutting.Models;
using GBlitz.Features.Tracks.Rocks;
using GBlitz.Simulation.Tracks;

namespace GBlitz.Features.Tracks.Abyss;

/// <summary>
/// The buildings in the crater field: spires, and claws that reach for the sky. Nobody knows who still lives there, but
/// their windows are the brightest lights around.
/// </summary>
internal sealed class Towers
{
    private const int Tries = 900;
    private const int Count = 95;
    private const float TrackRoom = 30; // from the middle of the track to a wall
    private const float NearTrack = 260;
    private const float SampleSpacing = 10; // along the track

    private static readonly Vector3 WindowColor = new(4.4f, 1.15f, 0.20f);

    private readonly MeshBuilder _structure;
    private readonly MeshBuilder _windows;
    private readonly BakedLight _light;
    private readonly Random _random = new(21);
    private readonly List<(Vector2 Place, float Radius)> _taken = [];

    /// <summary>Prepares the construction.</summary>
    /// <param name="structure">Receives the walls.</param>
    /// <param name="windows">Receives everything that glows.</param>
    /// <param name="light">Receives the light that comes out of the windows.</param>
    public Towers(MeshBuilder structure, MeshBuilder windows, BakedLight light)
    {
        _structure = structure;
        _windows = windows;
        _light = light;
    }

    /// <summary>What the windows look like.</summary>
    public static Vector3 Glow => WindowColor;

    /// <summary>Builds them wherever there is room, most of them close to the track.</summary>
    /// <param name="track">The track.</param>
    /// <param name="field">The ground.</param>
    /// <param name="rift">Has no towers.</param>
    public void Build(Track track, CraterField field, Rift rift)
    {
        var line = Enumerable
            .Range(0, (int)(track.Length / SampleSpacing))
            .Select(i => track.FrameAt(i * SampleSpacing).Position)
            .Select(place => new Vector2(place.X, place.Z))
            .ToArray();
        var (low, high) = field.Area;
        for (var i = 0; i < Tries && _taken.Count < Count; i++)
        {
            var place = low + (high - low) * new Vector2(Next(), Next());
            var toTrack = line.Min(point => Vector2.Distance(point, place));
            var height = 45 + 190 * MathF.Pow(Next(), 1.6f);
            var radius = 7 + height * 0.075f;
            if (
                toTrack < TrackRoom + radius * 1.5f
                || toTrack > NearTrack && Next() < 0.75f
                || rift.DistanceTo(place) < 22 + radius
                || Vector2.Distance(place, new(field.Pit.X, field.Pit.Z))
                    < field.PitRadius * 1.15f + radius
                || _taken.Any(other =>
                    Vector2.Distance(other.Place, place) < (other.Radius + radius) * 1.7f
                )
            )
            {
                continue;
            }

            _taken.Add((place, radius));
            var nearest = line.MinBy(point => Vector2.DistanceSquared(point, place));
            var foot = new Vector3(place.X, field.HeightAt(place) - 6, place.Y);
            var facing = Vector2.Normalize(nearest - place);
            if (Next() < 0.35f)
            {
                AddClaw(foot, radius, height, new Vector3(facing.X, 0, facing.Y));
            }
            else
            {
                AddSpire(foot, radius, height, MathF.Atan2(facing.X, facing.Y));
            }

            // light at the foot, in front of the walls and all around
            _light.Add(
                foot + Vector3.UnitY * (14 + height * 0.12f),
                WindowColor * 0.30f,
                85 + height * 0.55f
            );
        }
    }

    /// <summary>Several tapering storeys, each turned against the one below, with slits of light in every wall.</summary>
    private void AddSpire(Vector3 foot, float radius, float height, float turn)
    {
        const int storeys = 4;
        var sides = _random.Next(4, 7);
        var (bottom, width) = (0f, radius);
        for (var storey = 0; storey < storeys; storey++)
        {
            var top = bottom + height * (0.42f - 0.09f * storey) * 1.05f;
            var narrow = width * (storey == storeys - 1 ? 0.06f : 0.80f);
            AddPrism(foot, sides, turn, (bottom, width), (top, narrow));
            // a collar where the next storey begins
            AddPrism(foot, sides, turn, (top - 1.2f, narrow * 1.18f), (top + 0.8f, narrow * 1.10f));
            AddSlits(foot, sides, turn, (bottom, width), (top, narrow), storey);
            (bottom, width) = (top, narrow * 0.86f);
            turn += MathF.PI / sides * 0.5f;
        }
    }

    private void AddPrism(
        Vector3 foot,
        int sides,
        float turn,
        (float Height, float Radius) bottom,
        (float Height, float Radius) top
    )
    {
        for (var i = 0; i < sides; i++)
        {
            var (a, b) = (Corner(sides, turn, i), Corner(sides, turn, i + 1));
            _structure.Quad(
                foot + a * bottom.Radius + Vector3.UnitY * bottom.Height,
                foot + b * bottom.Radius + Vector3.UnitY * bottom.Height,
                foot + b * top.Radius + Vector3.UnitY * top.Height,
                foot + a * top.Radius + Vector3.UnitY * top.Height,
                a + b
            );
            // the roof: a triangle, so two corners share a place
            var middle = foot + Vector3.UnitY * top.Height;
            _structure.Quad(
                middle + a * top.Radius,
                middle + b * top.Radius,
                middle + (b - a) * 0.001f,
                middle,
                Vector3.UnitY
            );
        }
    }

    private void AddSlits(
        Vector3 foot,
        int sides,
        float turn,
        (float Height, float Radius) bottom,
        (float Height, float Radius) top,
        int storey
    )
    {
        var rows = Math.Max(1, (int)((top.Height - bottom.Height) / 24));
        for (var side = 0; side < sides; side++)
        {
            var (a, b) = (Corner(sides, turn, side), Corner(sides, turn, side + 1));
            var outward = Vector3.Normalize(a + b);
            for (var row = 0; row < rows; row++)
            {
                // most rooms are dark; the ones that aren't are slits, taller than wide
                var from = (row + 0.10f + 0.25f * Next()) / rows;
                var to = (row + 0.92f - 0.25f * Next()) / rows;
                for (var column = 0; column < 3; column++)
                {
                    if (Next() < 0.42f + 0.08f * storey)
                    {
                        continue;
                    }

                    var middle = 0.24f + 0.26f * column;
                    var half = MathF.Min(0.028f, 0.42f / bottom.Radius);
                    _windows.Quad(
                        Point(from, middle - half),
                        Point(from, middle + half),
                        Point(to, middle + half),
                        Point(to, middle - half),
                        outward
                    );
                }
            }

            Vector3 Point(float up, float across)
            {
                var radius = float.Lerp(bottom.Radius, top.Radius, up);
                return foot
                    + Vector3.Lerp(a, b, across) * radius
                    + Vector3.UnitY * float.Lerp(bottom.Height, top.Height, up)
                    + outward * 0.12f;
            }
        }
    }

    /// <summary>A giant talon that bends towards the track, with a line of light along its back and its belly.</summary>
    private void AddClaw(Vector3 foot, float radius, float height, Vector3 facing)
    {
        const int parts = 14;
        var side = Vector3.Cross(facing, Vector3.UnitY);
        var reach = MathF.Min(height * 0.30f, 26); // never above the track
        for (var i = 0; i < parts; i++)
        {
            var (from, to) = (Cut((float)i / parts), Cut((i + 1f) / parts));
            for (var face = 0; face < 4; face++)
            {
                var next = (face + 1) % 4;
                _structure.Quad(
                    from[face],
                    from[next],
                    to[next],
                    to[face],
                    from[face] + from[next] - from[(face + 2) % 4] - from[(next + 2) % 4]
                );
            }

            if (i is > 0 and < parts - 1)
            {
                // along the edges in front and in the back
                AddLine(from[0], to[0], facing);
                AddLine(from[2], to[2], -facing);
            }
        }

        void AddLine(Vector3 from, Vector3 to, Vector3 outward)
        {
            var (half, lift) = (side * 0.55f, outward * 0.4f);
            _windows.Quad(
                from - half + lift,
                from + half + lift,
                to + half + lift,
                to - half + lift,
                outward
            );
        }

        // front, right, back, left
        Vector3[] Cut(float share)
        {
            var size = radius * (1 - share * share * 0.96f);
            var bend = share * share * reach - MathF.Sin(share * MathF.PI) * reach * 0.35f;
            var middle = foot + facing * bend + Vector3.UnitY * (height * share);
            return
            [
                middle + facing * size,
                middle + side * size * 0.6f,
                middle - facing * size,
                middle - side * size * 0.6f,
            ];
        }
    }

    private static Vector3 Corner(int sides, float turn, int index)
    {
        // a wall faces the track, not a corner
        var (sin, cos) = MathF.SinCos(turn + (index - 0.5f) * MathF.Tau / sides);
        return new Vector3(sin, 0, cos);
    }

    private float Next() => _random.NextSingle();
}
