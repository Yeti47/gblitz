using System.Numerics;
using GBlitz.CrossCutting.Models;
using GBlitz.Simulation.Tracks;

namespace GBlitz.Features.Tracks;

/// <summary>Generates what a track looks like from its layout, together with the scenery around it.</summary>
/// <param name="track">The track.</param>
/// <param name="design">Its colours.</param>
/// <param name="scenery">What is around it.</param>
internal sealed class TrackModel(Track track, TrackDesign design, IScenery scenery)
{
    /// <summary>Between two poles on the same side.</summary>
    public const float PoleSpacing = 40;

    private const float SegmentLength = 2; // as fine as the track itself
    private const float RailWidth = 0.5f;
    private const float WarningDistance = 130; // almost a second at full speed: time to charge the pads
    private const float PillarSpacing = 60;
    private const int DashSegments = 3;
    private const float MaxPillarHeight = 75; // anything higher floats: these are anti-gravity tracks, after all
    private const float ArchSpacing = 420;
    private const float RingSpacing = 70; // where the track holds gliders, and there is little else to see the speed against
    private const float FlightDistance = 260; // nothing overhead where gliders are likely to be in the air

    private const float MetalTile = 6;

    // Across the surface, where it is curled: enough for a closed tube of 12 m radius to look round.
    private const int CurledStrips = 48;
    private const float TubeLightSpacing = 35; // rings of light inside a tube, where there is little else to see by
    private const float TubeLightLength = 1;
    private const float TubeLightLift = 0.05f;

    // Booster pads: arrows of light on a dark plate, just far enough above the surface to never flicker.
    private const float PadHeight = 0.05f;
    private const float ArrowSpacing = 3.5f;
    private const float ArrowWidth = 1.3f;

    private readonly MeshBuilder _surface = new();
    private readonly MeshBuilder _tubes = new();
    private readonly MeshBuilder _shortcuts = new();
    private readonly MeshBuilder _rings = new(MetalTile);
    private readonly MeshBuilder _structure = new(MetalTile);
    private readonly MeshBuilder _lights = new();
    private readonly MeshBuilder _warnings = new();
    private readonly MeshBuilder _boosters = new();
    private readonly float _halfWidth = track.Layout.HalfWidth;
    private readonly ShortcutSurface _shortcut = new(track);

    /// <summary>Builds the model.</summary>
    /// <returns>The model, in world space.</returns>
    public ModelData Build()
    {
        for (var road = 0; road < track.RoadCount; road++)
        {
            AddRibbon(road);
        }

        BoosterRingShape.Add(track.Rings, _rings, _boosters);
        AddObstacles();
        if (!design.HasOwnGate)
        {
            AddStartGate();
        }

        AddPoles();
        AddArches();
        AddBoosterPads();
        AddPillars();
        if (!HasOwnTubes)
        {
            AddTubeLights();
        }

        var surface = MaterialData.Load(design.Road) with
        {
            Surface = SurfaceKind.Track,
            BaseColor = new Vector4(design.RoadTint, 1),
            Emissive = design.Lines,
            Wetness = design.Wetness,
        };
        IEnumerable<MeshData> meshes =
        [
            _surface.Build("Surface", surface),
            .. HasOwnTubes ? [BuildTubes()] : Array.Empty<MeshData>(),
            _shortcuts.Build("Shortcuts", surface),
            _rings.Build(
                "Rings",
                MaterialData.Load("metal") with
                {
                    BaseColor = new Vector4(3.4f, 2.3f, 0.9f, 1),
                }
            ),
            _structure.Build(
                "Structure",
                MaterialData.Load(design.Structure) with
                {
                    BaseColor = new Vector4(design.StructureTint, 1),
                }
            ),
            _lights.Build("Lights", Glowing(design.Lights)),
            _warnings.Build("Warnings", Glowing(new Vector3(3.2f, 0.75f, 0.06f))),
            _boosters.Build("Boosters", Glowing(new Vector3(0.1f, 3.4f, 3.0f))),
            .. scenery.Build(),
        ];
        if (scenery.Mirror is { } mirror)
        {
            var originals = meshes.ToArray();
            meshes = originals.Concat(originals.Select(mirror.Reflect));
        }

        // not every track has gaps or booster pads, and the GPU can't hold an empty mesh
        return new ModelData(
            [.. meshes.Where(mesh => mesh.Indices.Length > 0)],
            new Dictionary<string, Matrix4x4>()
        );
    }

    private bool HasOwnTubes => design.Tube.Length > 0;

    private MeshData BuildTubes() =>
        _tubes.Build(
            "Tubes",
            MaterialData.Load(design.Tube) with
            {
                Surface = SurfaceKind.Track,
                BaseColor = new Vector4(design.TubeTint, 1),
                Emissive = design.Lines,
                Tile = design.TubeTile,
            }
        );

    private void AddRibbon(int road)
    {
        var (start, end) = (0f, track.Length);
        if (road != 0)
        {
            var shortcut = track.Layout.Shortcuts[road - 1];
            (start, end) = (shortcut.Start, shortcut.End);
        }

        var metres = track.LengthOf(road);
        var segments = (int)MathF.Round(metres / SegmentLength);
        var length = metres / segments;
        var progress = (end - start) / segments; // on the lap, which is more than the length of a shortcut
        for (var i = 0; i < segments; i++)
        {
            var from = track.FrameAt(start + i * progress, road);
            var to = track.FrameAt(start + (i + 1) * progress, road);
            if (!from.HasSurface || !to.HasSurface)
            {
                continue;
            }

            var distance = (start + i * length, start + (i + 1) * length);
            if (road == 0)
            {
                AddSurface(from, i * length, to, (i + 1) * length);
                AddUnderside(from, to, distance);
            }
            else
            {
                var progressAt = (start + i * progress, start + (i + 1) * progress);
                _shortcut.Add(road, progressAt, distance, _shortcuts, _structure);
            }

            if (from.IsClosed && to.IsClosed)
            {
                continue; // no edges, and so no rails
            }

            foreach (var side in (ReadOnlySpan<float>)[-1, 1])
            {
                var near = from.At(side * from.HalfWidth);
                var far = to.At(side * to.HalfWidth);
                if (
                    _shortcut.IsOnOtherRoad(near.Position, start + i * progress, road)
                    && _shortcut.IsOnOtherRoad(far.Position, start + (i + 1) * progress, road)
                )
                {
                    continue; // open towards the other road
                }

                var outer = side * RailWidth;
                var top = Track.RailHeight;
                Extrude(
                    _structure,
                    near,
                    far,
                    distance,
                    new(0, top),
                    new(0, 0),
                    near.Right * -side
                );
                Extrude(
                    _structure,
                    near,
                    far,
                    distance,
                    new(outer, -Track.Thickness),
                    new(outer, top),
                    near.Right * side
                );
                Extrude(
                    _structure,
                    near,
                    far,
                    distance,
                    new(0, -Track.Thickness),
                    new(outer, -Track.Thickness),
                    -near.Up
                );
                // dashes instead of a line: only something that repeats shows how fast it goes by
                var isLit = i / DashSegments % 2 == 0;
                Extrude(
                    isLit ? _lights : _structure,
                    near,
                    far,
                    distance,
                    new(0, top),
                    new(outer, top),
                    near.Up
                );
            }
        }
    }

    private static int StripCount(in TrackFrame from, in TrackFrame to) =>
        from.IsCurled || to.IsCurled ? CurledStrips : 1;

    /// <summary>A place across the surface, from the left edge (0) to the right one (1).</summary>
    private static TrackFrame Across(in TrackFrame frame, float share) =>
        frame.At((2 * share - 1) * frame.HalfWidth);

    private void AddSurface(in TrackFrame from, float start, in TrackFrame to, float end)
    {
        var strip = StripAt((start + end) / 2);
        var mesh = HasOwnTubes && from.IsClosed && to.IsClosed ? _tubes : _surface;
        foreach (var (left, right, magnet) in ColumnsOf(from, to, (start + end) / 2))
        {
            var a = mesh.Add(SurfaceVertex(from, start, left, strip, magnet));
            var b = mesh.Add(SurfaceVertex(from, start, right, strip, magnet));
            var c = mesh.Add(SurfaceVertex(to, end, right, strip, magnet));
            var d = mesh.Add(SurfaceVertex(to, end, left, strip, magnet));
            mesh.Triangle(a, b, c);
            mesh.Triangle(a, c, d);
        }
    }

    /// <summary>
    /// The faces that lie side by side across the surface, as shares of its width. A face can only show one magnetic strip, so
    /// where there are several, each one gets its own, and they meet in the middle between two strips.
    /// </summary>
    private IEnumerable<(float Left, float Right, MagneticStrip Magnet)> ColumnsOf(
        TrackFrame from,
        TrackFrame to,
        float distance
    )
    {
        var magnets = _shortcut.MagnetsAt(distance);
        var strips = StripCount(from, to);
        if (magnets.Length < 2)
        {
            for (var i = 0; i < strips; i++)
            {
                yield return ((float)i / strips, (float)(i + 1) / strips, magnets.FirstOrDefault());
            }

            yield break;
        }

        if (strips > 1)
        {
            throw new InvalidOperationException(
                $"There are {magnets.Length} magnetic strips side by side at {distance} m, but a curled road can only show one."
            );
        }

        var left = 0f;
        for (var i = 0; i < magnets.Length; i++)
        {
            var right = 1f;
            if (i < magnets.Length - 1)
            {
                var (end, next) = (
                    magnets[i].Lateral + magnets[i].Width / 2,
                    magnets[i + 1].Lateral - magnets[i + 1].Width / 2
                );
                right = ((end + next) / 2 / from.HalfWidth + 1) / 2;
            }

            yield return (left, right, magnets[i]);
            left = right;
        }
    }

    private void AddUnderside(
        in TrackFrame from,
        in TrackFrame to,
        (float Start, float End) distance
    )
    {
        var strips = StripCount(from, to);
        for (var i = 0; i < strips; i++)
        {
            var (left, right) = ((float)i / strips, (float)(i + 1) / strips);
            var outward = -Across(from, (left + right) / 2).Up;
            _structure.Strip(
                Below(Across(from, left)),
                Below(Across(from, right)),
                Below(Across(to, right)),
                Below(Across(to, left)),
                outward,
                distance.Start,
                distance.End
            );
        }

        static Vector3 Below(in TrackFrame frame) => frame.Position - frame.Up * Track.Thickness;
    }

    private void AddTubeLights()
    {
        for (var distance = 0f; distance < track.Length; distance += TubeLightSpacing)
        {
            var from = track.FrameAt(distance);
            var to = track.FrameAt(distance + TubeLightLength);
            if (!from.IsClosed || !to.IsClosed)
            {
                continue;
            }

            for (var i = 0; i < CurledStrips; i++)
            {
                var (left, right) = ((float)i / CurledStrips, (float)(i + 1) / CurledStrips);
                _lights.Strip(
                    Above(Across(from, left)),
                    Above(Across(from, right)),
                    Above(Across(to, right)),
                    Above(Across(to, left)),
                    Across(from, (left + right) / 2).Up,
                    distance,
                    distance + TubeLightLength
                );
            }
        }

        static Vector3 Above(in TrackFrame frame) => frame.Position + frame.Up * TubeLightLift;
    }

    /// <summary>The recharge strip at a distance, or one without a width.</summary>
    private RechargeStrip StripAt(float distance) =>
        track.Layout.RechargeStrips.FirstOrDefault(strip =>
            track.Wrap(distance - strip.Start) <= strip.Length
        );

    private Vertex SurfaceVertex(
        in TrackFrame frame,
        float distance,
        float share,
        in RechargeStrip strip,
        in MagneticStrip magnet
    )
    {
        var place = Across(frame, share);
        var uv = new Vector2((2 * share - 1) * frame.HalfWidth, distance);
        if (magnet.Width > 0)
        {
            return new(place.Position, place.Up, ShortcutSurface.Magnetic(frame, magnet), uv);
        }

        var snow = ShareOf(design.Snowed, distance);
        var rainbow = ShareOf(design.Rainbows, distance);
        var hazard = _shortcut.HazardAt(distance, road: 0);
        return new(
            place.Position,
            place.Up,
            hazard.Width > 0
                ? new Vector4(frame.HalfWidth, -1, hazard.Lateral, hazard.Width / 2)
                : new Vector4(
                    frame.HalfWidth,
                    IsJumpAhead(distance) ? 1 : 0,
                    rainbow > 0 ? rainbow : strip.Lateral,
                    snow > 0 ? -snow : strip.Width / 2
                ),
            uv
        );
    }

    /// <summary>How far inside one of these stretches a place is, from 0 to 1. They fade in and out.</summary>
    private static float ShareOf(IReadOnlyList<(float Start, float End)> stretches, float distance)
    {
        const float fade = 110;
        var deepest = 0f;
        foreach (var (start, end) in stretches)
        {
            var share = MathF.Min(distance - start, end - distance) / fade;
            deepest = MathF.Max(deepest, Math.Clamp(share, 0, 1));
        }

        return deepest;
    }

    private bool IsJumpAhead(float distance) =>
        track.Layout.Gaps.Any(gap => IsShortlyBefore(distance, gap.Start))
        || track.Layout.Obstacles.Any(obstacle =>
            obstacle.IsJumpable
            && IsShortlyBefore(distance, obstacle.Distance - obstacle.Length / 2)
        )
        || track.Layout.ElectricFields.Any(field =>
            field.IsJumpable && IsShortlyBefore(distance, field.Distance)
        );

    private bool IsShortlyBefore(float distance, float place) =>
        track.Difference(distance, place) is > 0 and < WarningDistance;

    /// <summary>Connects a line across the track in one frame with the same line in the next.</summary>
    private static void Extrude(
        MeshBuilder mesh,
        in TrackFrame from,
        in TrackFrame to,
        (float Start, float End) distance,
        Vector2 start,
        Vector2 end,
        Vector3 outward
    )
    {
        mesh.Strip(
            Point(from, start),
            Point(from, end),
            Point(to, end),
            Point(to, start),
            outward,
            distance.Start,
            distance.End
        );

        static Vector3 Point(in TrackFrame frame, Vector2 offset) =>
            frame.Position + frame.Right * offset.X + frame.Up * offset.Y;
    }

    private void AddPillars()
    {
        for (var distance = PillarSpacing / 2; distance < track.Length; distance += PillarSpacing)
        {
            var frame = track.FrameAt(distance);
            var bottom = scenery.GroundBelow(frame.Position);
            var top = frame.Position.Y - Track.Thickness;
            if (
                frame.HasSurface
                && !frame.IsCurled
                && frame.GravityUp == Vector3.UnitY
                && top - bottom is > 0 and < MaxPillarHeight // none where it leads through a mountain
            )
            {
                var turn = MathF.Atan2(frame.Forward.X, frame.Forward.Z);
                var foot = new Vector3(frame.Position.X, 0, frame.Position.Z);
                _structure.Box(
                    new Vector3(-2.5f, bottom, -1),
                    new Vector3(2.5f, top, 1),
                    Matrix4x4.CreateRotationY(turn) * Matrix4x4.CreateTranslation(foot)
                );
            }
        }
    }

    private void AddBoosterPads()
    {
        foreach (var pad in track.Layout.BoosterPads)
        {
            var place = PlaceAt(pad.Start + pad.Length / 2, pad.Lateral);
            var (x, z) = (pad.Width / 2, pad.Length / 2);
            _structure.Box(new Vector3(-x, 0, -z), new Vector3(x, PadHeight, z), place);
            foreach (var side in (ReadOnlySpan<float>)[-1, 1])
            {
                _boosters.Box(
                    new Vector3(side * x - 0.15f, 0, -z),
                    new Vector3(side * x + 0.15f, 0.12f, z),
                    place
                );
            }

            // each arrow points in driving direction, and its sides trail behind
            var slope = x * 0.6f;
            for (var tip = z; tip - slope - ArrowWidth >= -z; tip -= ArrowSpacing)
            {
                foreach (var side in (ReadOnlySpan<float>)[-1, 1])
                {
                    _boosters.Quad(
                        Point(0, tip),
                        Point(side * (x - 0.5f), tip - slope),
                        Point(side * (x - 0.5f), tip - slope - ArrowWidth),
                        Point(0, tip - ArrowWidth),
                        Vector3.TransformNormal(Vector3.UnitY, place)
                    );
                }
            }

            Vector3 Point(float across, float along) =>
                Vector3.Transform(new Vector3(across, PadHeight + 0.03f, along), place);
        }
    }

    private void AddObstacles()
    {
        foreach (var obstacle in track.Layout.Obstacles)
        {
            const float light = 0.25f;
            if (design.HasOwnObstacles)
            {
                break;
            }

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
            var frame = track.FrameAt(distance);
            if (!frame.HasSurface || frame.IsCurled || IsBare(distance))
            {
                continue;
            }

            foreach (var side in (ReadOnlySpan<float>)[-1, 1])
            {
                if (
                    _shortcut.IsOnOtherRoad(
                        frame.At(side * frame.HalfWidth).Position,
                        distance,
                        road: 0
                    )
                )
                {
                    continue; // it would stand in the way
                }

                var place = PlaceAt(distance, side * (frame.HalfWidth + RailWidth + 0.3f));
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
        var last = 0f;
        for (var distance = 1f; distance < track.Length - ArchSpacing / 2; distance += 1)
        {
            var isHeld = track.FrameAt(distance).GravityUp != Vector3.UnitY;
            if (distance - last < (isHeld ? RingSpacing : ArchSpacing))
            {
                continue;
            }

            last = distance;
            if (IsFlightLikely(distance) || track.FrameAt(distance).IsCurled || IsBare(distance))
            {
                continue;
            }

            var place = PlaceAt(distance, 0);
            var x = track.FrameAt(distance).HalfWidth + RailWidth + 0.8f;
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

    private bool IsBare(float distance) =>
        design.Bare.Any(stretch => distance >= stretch.Start && distance <= stretch.End)
        // where two roads lie side by side
        || track.Layout.Shortcuts.Any(shortcut => shortcut.LevelAt(distance) > 0);

    private bool IsFlightLikely(float distance) =>
        track.Layout.Gaps.Any(gap =>
            track.Wrap(distance - gap.Start + FlightDistance) < gap.Length + 2 * FlightDistance
        )
        || track.Layout.Obstacles.Any(obstacle =>
            MathF.Abs(track.Difference(distance, obstacle.Distance)) < FlightDistance
        )
        || track.Layout.ElectricFields.Any(field =>
            MathF.Abs(track.Difference(distance, field.Distance)) < FlightDistance
        );

    private Matrix4x4 PlaceAt(float distance, float lateral)
    {
        var frame = track.FrameAt(distance).At(lateral);
        // CreateWorld wants what -Z faces, so this makes +Z the racing direction
        return Matrix4x4.CreateWorld(frame.Position, -frame.Forward, frame.Up);
    }

    private static MaterialData Glowing(Vector3 light) =>
        new()
        {
            BaseColor = new Vector4(0.02f, 0.02f, 0.02f, 1),
            Emissive = light,
            Metallic = 0,
        };
}
