using System.Numerics;
using GBlitz.CrossCutting.Models;
using GBlitz.Simulation.Tracks;

namespace GBlitz.Features.Race;

/// <summary>Generates what a track looks like from its layout, including the landscape around it.</summary>
/// <param name="track">The track.</param>
internal sealed class TrackModel(Track track)
{
    /// <summary>Height of the ice below. The track's lowest point is at 0.</summary>
    public const float GroundHeight = -12;

    private const float SegmentLength = 2; // as fine as the track itself
    private const float RailWidth = 0.5f;
    private const float WarningDistance = 130; // almost a second at full speed: time to charge the pads
    private const float PillarSpacing = 60;
    private const int DashSegments = 3;
    private const float PoleSpacing = 40;
    private const float ArchSpacing = 420;
    private const float FlightDistance = 260; // nothing overhead where gliders are likely to be in the air

    private const int Crystals = 260;
    private const int CrystalSides = 6;
    private const float CrystalMargin = 80; // keeps the hairpin's infield open for shortcuts
    private const float LandscapeMargin = 700;

    private readonly MeshBuilder _surface = new();
    private readonly MeshBuilder _structure = new();
    private readonly MeshBuilder _lights = new();
    private readonly MeshBuilder _warnings = new();
    private readonly MeshBuilder _crystals = new();
    private readonly float _halfWidth = track.Layout.HalfWidth;

    /// <summary>Builds the model.</summary>
    /// <returns>The model, in world space.</returns>
    public ModelData Build()
    {
        AddRibbon();
        AddPillars();
        AddObstacles();
        AddStartGate();
        AddPoles();
        AddArches();
        AddCrystals();
        return new ModelData(
            [
                _surface.Build("Surface", new MaterialData { Surface = SurfaceKind.Track }),
                _structure.Build(
                    "Structure",
                    Painted(new Vector3(0.10f, 0.12f, 0.16f), 0.6f, 0.45f)
                ),
                _lights.Build("Lights", Glowing(new Vector3(0.15f, 0.9f, 2.4f))),
                _warnings.Build("Warnings", Glowing(new Vector3(3.2f, 0.75f, 0.06f))),
                _crystals.Build("Crystals", Painted(new Vector3(0.42f, 0.62f, 0.80f), 0, 0.22f)),
            ],
            new Dictionary<string, Matrix4x4>()
        );
    }

    private void AddRibbon()
    {
        var segments = (int)MathF.Round(track.Length / SegmentLength);
        var length = track.Length / segments;
        for (var i = 0; i < segments; i++)
        {
            var from = track.FrameAt(i * length);
            var to = track.FrameAt((i + 1) * length);
            if (!from.HasSurface || !to.HasSurface)
            {
                continue;
            }

            AddSurface(from, i * length, to, (i + 1) * length);
            Extrude(
                _structure,
                from,
                to,
                new(-_halfWidth, -Track.Thickness),
                new(_halfWidth, -Track.Thickness),
                -from.Up
            );
            foreach (var side in (ReadOnlySpan<float>)[-1, 1])
            {
                var inner = side * _halfWidth;
                var outer = side * (_halfWidth + RailWidth);
                var top = Track.RailHeight;
                Extrude(_structure, from, to, new(inner, 0), new(inner, top), from.Right * -side);
                Extrude(
                    _structure,
                    from,
                    to,
                    new(outer, -Track.Thickness),
                    new(outer, top),
                    from.Right * side
                );
                Extrude(
                    _structure,
                    from,
                    to,
                    new(inner, -Track.Thickness),
                    new(outer, -Track.Thickness),
                    -from.Up
                );
                // dashes instead of a line: only something that repeats shows how fast it goes by
                var isLit = i / DashSegments % 2 == 0;
                Extrude(
                    isLit ? _lights : _structure,
                    from,
                    to,
                    new(inner, top),
                    new(outer, top),
                    from.Up
                );
            }
        }
    }

    private void AddSurface(in TrackFrame from, float start, in TrackFrame to, float end)
    {
        var strip = StripAt((start + end) / 2);
        var a = _surface.Add(SurfaceVertex(from, start, -_halfWidth, strip));
        var b = _surface.Add(SurfaceVertex(from, start, _halfWidth, strip));
        var c = _surface.Add(SurfaceVertex(to, end, _halfWidth, strip));
        var d = _surface.Add(SurfaceVertex(to, end, -_halfWidth, strip));
        _surface.Triangle(a, b, c);
        _surface.Triangle(a, c, d);
    }

    /// <summary>The recharge strip at a distance, or one without a width.</summary>
    private RechargeStrip StripAt(float distance) =>
        track.Layout.RechargeStrips.FirstOrDefault(strip =>
            track.Wrap(distance - strip.Start) <= strip.Length
        );

    private Vertex SurfaceVertex(
        in TrackFrame frame,
        float distance,
        float lateral,
        in RechargeStrip strip
    ) =>
        new(
            frame.Position + frame.Right * lateral,
            frame.Up,
            new Vector4(_halfWidth, IsJumpAhead(distance) ? 1 : 0, strip.Lateral, strip.Width / 2),
            new Vector2(lateral, distance)
        );

    private bool IsJumpAhead(float distance) =>
        track.Layout.Gaps.Any(gap => IsShortlyBefore(distance, gap.Start))
        || track.Layout.Obstacles.Any(obstacle =>
            IsShortlyBefore(distance, obstacle.Distance - obstacle.Length / 2)
        );

    private bool IsShortlyBefore(float distance, float place) =>
        track.Difference(distance, place) is > 0 and < WarningDistance;

    /// <summary>Connects a line across the track in one frame with the same line in the next.</summary>
    private static void Extrude(
        MeshBuilder mesh,
        in TrackFrame from,
        in TrackFrame to,
        Vector2 start,
        Vector2 end,
        Vector3 outward
    )
    {
        mesh.Quad(Point(from, start), Point(from, end), Point(to, end), Point(to, start), outward);

        static Vector3 Point(in TrackFrame frame, Vector2 offset) =>
            frame.Position + frame.Right * offset.X + frame.Up * offset.Y;
    }

    private void AddPillars()
    {
        for (var distance = PillarSpacing / 2; distance < track.Length; distance += PillarSpacing)
        {
            var frame = track.FrameAt(distance);
            if (frame.HasSurface)
            {
                var top = frame.Position.Y - Track.Thickness;
                var turn = MathF.Atan2(frame.Forward.X, frame.Forward.Z);
                var foot = new Vector3(frame.Position.X, 0, frame.Position.Z);
                _structure.Box(
                    new Vector3(-2.5f, GroundHeight, -1),
                    new Vector3(2.5f, top, 1),
                    Matrix4x4.CreateRotationY(turn) * Matrix4x4.CreateTranslation(foot)
                );
            }
        }
    }

    private void AddObstacles()
    {
        foreach (var obstacle in track.Layout.Obstacles)
        {
            const float light = 0.25f;
            var (x, z) = (obstacle.Width / 2, obstacle.Length / 2);
            var place = PlaceAt(obstacle.Distance, obstacle.Lateral);
            _structure.Box(
                new Vector3(-x, 0, -z),
                new Vector3(x, obstacle.Height - light, z),
                place
            );
            _warnings.Box(
                new Vector3(-x, obstacle.Height - light, -z),
                new Vector3(x, obstacle.Height, z),
                place
            );
        }

        foreach (var gap in track.Layout.Gaps)
        {
            var low = new Vector3(-_halfWidth, -Track.Thickness, -0.4f);
            var high = new Vector3(_halfWidth, 0.05f, 0.4f);
            _warnings.Box(low, high, PlaceAt(gap.Start, 0));
            _warnings.Box(low, high, PlaceAt(gap.End, 0));
        }
    }

    private void AddStartGate()
    {
        const float height = 11;
        var place = PlaceAt(2, 0);
        var x = _halfWidth + RailWidth;
        _structure.Box(
            new Vector3(-x - 1.4f, -Track.Thickness, -0.9f),
            new Vector3(-x, height, 0.9f),
            place
        );
        _structure.Box(
            new Vector3(x, -Track.Thickness, -0.9f),
            new Vector3(x + 1.4f, height, 0.9f),
            place
        );
        _structure.Box(
            new Vector3(-x - 1.4f, height, -0.9f),
            new Vector3(x + 1.4f, height + 1.8f, 0.9f),
            place
        );
        _lights.Box(
            new Vector3(-x, height + 0.6f, -1),
            new Vector3(x, height + 1.1f, -0.9f),
            place
        );
        _lights.Box(new Vector3(-x - 0.9f, 0, -1), new Vector3(-x - 0.5f, height, -0.9f), place);
        _lights.Box(new Vector3(x + 0.5f, 0, -1), new Vector3(x + 0.9f, height, -0.9f), place);
    }

    /// <summary>Poles along both sides, for something close by that rushes past.</summary>
    private void AddPoles()
    {
        for (
            var distance = PoleSpacing;
            distance < track.Length - PoleSpacing / 2;
            distance += PoleSpacing
        )
        {
            if (!track.FrameAt(distance).HasSurface)
            {
                continue;
            }

            foreach (var side in (ReadOnlySpan<float>)[-1, 1])
            {
                var place = PlaceAt(distance, side * (_halfWidth + RailWidth + 0.3f));
                _structure.Box(
                    new Vector3(-0.2f, -Track.Thickness, -0.3f),
                    new Vector3(0.2f, 4.6f, 0.3f),
                    place
                );
                _lights.Box(
                    new Vector3(-0.22f, 3.4f, -0.34f),
                    new Vector3(0.22f, 4.5f, 0.34f),
                    place
                );
            }
        }
    }

    private void AddArches()
    {
        const float height = 10;
        var x = _halfWidth + RailWidth + 0.8f;
        for (
            var distance = ArchSpacing;
            distance < track.Length - ArchSpacing / 2;
            distance += ArchSpacing
        )
        {
            if (IsFlightLikely(distance))
            {
                continue;
            }

            var place = PlaceAt(distance, 0);
            _structure.Box(
                new Vector3(-x - 0.8f, -Track.Thickness, -0.6f),
                new Vector3(-x, height, 0.6f),
                place
            );
            _structure.Box(
                new Vector3(x, -Track.Thickness, -0.6f),
                new Vector3(x + 0.8f, height, 0.6f),
                place
            );
            _structure.Box(
                new Vector3(-x - 0.8f, height, -0.6f),
                new Vector3(x + 0.8f, height + 1, 0.6f),
                place
            );
            _lights.Box(
                new Vector3(-x, height - 0.15f, -0.4f),
                new Vector3(x, height, 0.4f),
                place
            );
        }
    }

    private bool IsFlightLikely(float distance) =>
        track.Layout.Gaps.Any(gap =>
            MathF.Abs(track.Difference(distance, gap.Start)) < FlightDistance
        )
        || track.Layout.Obstacles.Any(obstacle =>
            MathF.Abs(track.Difference(distance, obstacle.Distance)) < FlightDistance
        );

    /// <summary>Ice crystals all around, always in the same places.</summary>
    private void AddCrystals()
    {
        var line = Enumerable
            .Range(0, (int)(track.Length / 20))
            .Select(i => track.FrameAt(i * 20).Position)
            .Select(position => new Vector2(position.X, position.Z))
            .ToArray();
        var low = line.Aggregate(Vector2.Min) - new Vector2(LandscapeMargin);
        var high = line.Aggregate(Vector2.Max) + new Vector2(LandscapeMargin);
        var random = new Random(3);
        for (var i = 0; i < Crystals; i++)
        {
            var spot = low + (high - low) * new Vector2(random.NextSingle(), random.NextSingle());
            var scale = random.NextSingle();
            var room = line.Min(point => Vector2.Distance(point, spot)) - CrystalMargin;
            var radius = 5 + 14 * scale * scale;
            if (room > radius)
            {
                var tilt = Quaternion.CreateFromYawPitchRoll(
                    random.NextSingle() * MathF.Tau,
                    0.25f * scale,
                    0
                );
                AddCrystal(
                    new Vector3(spot.X, GroundHeight - 4, spot.Y),
                    radius,
                    radius * (3 + 3 * scale),
                    tilt
                );
            }
        }
    }

    private void AddCrystal(Vector3 foot, float radius, float height, Quaternion rotation)
    {
        var axis = Vector3.Transform(Vector3.UnitY, rotation);
        for (var i = 0; i < CrystalSides; i++)
        {
            var a = Side(i);
            var b = Side(i + 1);
            var shoulder = axis * height * 0.72f;
            _crystals.Quad(
                foot + a * 0.8f,
                foot + b * 0.8f,
                foot + b + shoulder,
                foot + a + shoulder,
                a + b
            );
            // the tip: a triangle, so two corners share a place
            var tip = foot + axis * height;
            var edge = (a - b) * 0.001f;
            _crystals.Quad(foot + a + shoulder, foot + b + shoulder, tip, tip + edge, a + b);
        }

        Vector3 Side(int index)
        {
            var (sin, cos) = MathF.SinCos(index * MathF.Tau / CrystalSides);
            return Vector3.Transform(new Vector3(sin, 0, cos), rotation) * radius;
        }
    }

    private Matrix4x4 PlaceAt(float distance, float lateral)
    {
        var frame = track.FrameAt(distance);
        // CreateWorld wants what -Z faces, so this makes +Z the racing direction
        return Matrix4x4.CreateWorld(
            frame.Position + frame.Right * lateral,
            -frame.Forward,
            frame.Up
        );
    }

    private static MaterialData Painted(Vector3 color, float metallic, float roughness) =>
        new()
        {
            BaseColor = new Vector4(color, 1),
            Metallic = metallic,
            Roughness = roughness,
        };

    private static MaterialData Glowing(Vector3 light) =>
        new()
        {
            BaseColor = new Vector4(0.02f, 0.02f, 0.02f, 1),
            Emissive = light,
            Metallic = 0,
        };
}
