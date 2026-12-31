using System.Numerics;
using GBlitz.CrossCutting.Models;
using GBlitz.Features.Tracks;
using GBlitz.Simulation.Gliders;
using GBlitz.Simulation.Tracks;

namespace GBlitz.Tests.Features.Tracks;

public sealed class TrackModelTests
{
    private static IReadOnlyList<TrackDesign> Designs => TrackRoster.All;

    // generating them takes a moment, so all tests share them
    private static readonly Dictionary<string, (Track Track, ModelData Model)> Worlds =
        Designs.ToDictionary(
            design => design.Name,
            design =>
            {
                var track = new Track(design.Layout);
                var scenery = design.CreateScenery(track);
                var model = new TrackModel(track, design, scenery).Build();
                return (track.WithGround(scenery.Ground), model);
            }
        );

    public static TheoryData<string> Names => [.. Designs.Select(design => design.Name)];

    [Theory]
    [MemberData(nameof(Names))]
    public void Faces_AreWoundTheWayTheirNormalsPoint(string name)
    {
        // what water mirrors keeps its normals, so that it is lit like the original. See MirrorTests.cs
        var originals = Worlds[name].Model.Meshes.Where(mesh => !mesh.Name.EndsWith(Mirror.Suffix));
        // large surfaces are split into blocks, which share a name
        foreach (var blocks in originals.GroupBy(mesh => mesh.Name))
        {
            var (reversed, faces) = (0, 0);
            foreach (var mesh in blocks)
            {
                faces += mesh.Indices.Length / 3;
                for (var i = 0; i < mesh.Indices.Length; i += 3)
                {
                    var a = mesh.Vertices[mesh.Indices[i]];
                    var b = mesh.Vertices[mesh.Indices[i + 1]].Position;
                    var c = mesh.Vertices[mesh.Indices[i + 2]].Position;
                    var facing = Vector3.Cross(b - a.Position, c - a.Position);

                    Assert.Equal(1, a.Normal.Length(), tolerance: 0.001f);
                    reversed += Vector3.Dot(facing, a.Normal) < -1e-4f ? 1 : 0;
                }
            }

            // Normals of rock, land, and clouds are smoothed. On sharp ridges far away, they can't match all faces around them.
            var isSmoothed = blocks.All(mesh =>
                mesh.Material.Surface
                    is SurfaceKind.Rock
                        or SurfaceKind.Snow
                        or SurfaceKind.Land
                        or SurfaceKind.Mountain
                        or SurfaceKind.Cloud
                        or SurfaceKind.Prairie
            );
            var allowed = isSmoothed ? faces / 100 : 0;
            Assert.True(reversed <= allowed, $"{blocks.Key}: {reversed} of {faces} faces");
        }
    }

    [Theory]
    [MemberData(nameof(Names))]
    public void Surface_LiesWhereThePhysicsExpectIt_AndLeavesGapsOpen(string name)
    {
        var (track, model) = Worlds[name];
        // tubes can be made of something else than the rest of the road
        var surfaces = model.Meshes.Where(mesh => mesh.Name is "Surface" or "Tubes");
        foreach (var vertex in surfaces.SelectMany(mesh => mesh.Vertices))
        {
            var location = track.Locate(vertex.Position, vertex.Uv.Y);
            Assert.Equal(0, location.Height, tolerance: 0.05f);
            Assert.False(
                track.Layout.Gaps.Any(gap =>
                    vertex.Uv.Y > gap.Start + 2 && vertex.Uv.Y < gap.End - 2
                ),
                $"surface at {vertex.Uv.Y} m"
            );
        }
    }

    [Fact]
    public void Rainbows_HaveNoRechargeStrips_BecauseTheirVerticesHoldEither() =>
        Assert.All(Designs, design =>
            Assert.DoesNotContain(design.Layout.RechargeStrips, strip =>
                design.Rainbows.Any(rainbow =>
                    strip.Start < rainbow.End && strip.Start + strip.Length > rainbow.Start
                )
            )
        );

    [Fact]
    public void Shortcut_IsDrawnWhereThePhysicsExpectIt_ButNotOnTopOfTheLap()
    {
        var (track, model) = Worlds[TrackRoster.GlorysAscent.Name];
        var shortcut = Assert.Single(track.Layout.Shortcuts);
        var scale = (shortcut.End - shortcut.Start) / track.LengthOf(1);

        var surface = model.Meshes.Single(mesh => mesh.Name == "Shortcuts");
        foreach (var corners in surface.Indices.Chunk(3))
        {
            var vertices = corners.Select(index => surface.Vertices[index]).ToArray();
            var middle = vertices.Aggregate(Vector3.Zero, (sum, v) => sum + v.Position) / 3;
            var distance = shortcut.Start + (vertices[0].Uv.Y - shortcut.Start) * scale;
            var location = track.Locate(middle, distance, road: 1);

            Assert.Equal(0, location.Height, tolerance: 0.05f);
            Assert.InRange(MathF.Abs(location.Lateral), 0, shortcut.HalfWidth + 0.01f);
            Assert.False(
                track.TryFindOtherRoad(middle, location, margin: 0.5f, out _),
                $"twice at {distance}"
            );
        }
    }

    [Fact]
    public void Rails_LeaveTheWayToTheShortcutOpen()
    {
        const float middleOfTheFork = GlorysAscent.ForkStart + 30;
        var (track, model) = Worlds[TrackRoster.GlorysAscent.Name];
        foreach (var mesh in model.Meshes.Where(mesh => mesh.Name is "Structure" or "Lights"))
        {
            foreach (var vertex in mesh.Vertices)
            {
                var place = track.Locate(vertex.Position, middleOfTheFork);
                Assert.False(
                    // it only looks around the place it is given
                    MathF.Abs(place.Distance - middleOfTheFork) < 10
                        && place.Height is > 0.1f and < 5
                        && MathF.Abs(place.Lateral) < place.Frame.HalfWidth - 0.1f,
                    $"{mesh.Name} at {vertex.Position}"
                );
            }
        }
    }

    [Fact]
    public void Tube_IsDrawnWhereThePhysicsExpectIt_AndWithoutRailsWhereClosed()
    {
        var design = TrackRoster.TestTube;
        var track = new Track(design.Layout);
        var model = new TrackModel(track, design, design.CreateScenery(track)).Build();
        var surface = model.Meshes.Single(mesh => mesh.Material.Surface == SurfaceKind.Track);

        foreach (var vertex in surface.Vertices)
        {
            var location = track.Locate(vertex.Position, vertex.Uv.Y);
            Assert.Equal(0, location.Height, tolerance: 0.05f);
            Assert.True(Vector3.Dot(vertex.Normal, location.Frame.Up) > 0.99f);
        }

        foreach (var mesh in model.Meshes)
        {
            for (var i = 0; i < mesh.Indices.Length; i += 3)
            {
                var a = mesh.Vertices[mesh.Indices[i]];
                var b = mesh.Vertices[mesh.Indices[i + 1]].Position;
                var c = mesh.Vertices[mesh.Indices[i + 2]].Position;

                Assert.True(
                    Vector3.Dot(Vector3.Cross(b - a.Position, c - a.Position), a.Normal) > -1e-3f,
                    $"{mesh.Name} at {a.Position}"
                );
            }
        }
    }

    [Fact]
    public void Crystals_StayAwayFromTheTrack()
    {
        var (track, model) = Worlds[TrackRoster.BlizzardPeak.Name];
        var crystals = model.Meshes.Single(mesh => mesh.Name == "Crystals");
        var line = Enumerable
            .Range(0, (int)track.Length / 10)
            .Select(i => track.FrameAt(i * 10).Position)
            .ToArray();

        Assert.NotEmpty(crystals.Vertices);
        foreach (var vertex in crystals.Vertices.Where((_, i) => i % 7 == 0))
        {
            var flat = vertex.Position with { Y = 0 };
            Assert.True(
                line.Min(point => Vector3.Distance(point with { Y = 0 }, flat))
                    > track.Layout.HalfWidth + 10
            );
        }
    }

    [Theory]
    [MemberData(nameof(Names))]
    public void EveryMesh_HasFaces(string name) =>
        // the GPU can't hold an empty one
        Assert.All(Worlds[name].Model.Meshes, mesh => Assert.NotEmpty(mesh.Indices));

    [Fact]
    public void Abyss_LeavesRoomForGliders()
    {
        const float wing = 2;
        var (track, model) = Worlds[TrackRoster.DarkAbyss.Name];
        var inTheWay = track.Rocks.ToArray();
        foreach (var name in (string[])["Rock", "Towers", "Windows", "Rift lamps"])
        {
            var mesh = model.Meshes.Single(mesh => mesh.Name == name);
            foreach (var vertex in mesh.Indices.Distinct().Select(index => mesh.Vertices[index]))
            {
                // rocks between the ramp and the other side are meant to be there
                if (
                    inTheWay.Any(rock =>
                        Vector3.Distance(rock.Center, vertex.Position) < rock.Radius * 1.5f
                    )
                )
                {
                    continue;
                }

                foreach (var up in (ReadOnlySpan<Vector3>)[Vector3.UnitY, -Vector3.UnitY])
                {
                    Assert.False(
                        track.TryFindBelow(vertex.Position, up, out var below)
                            && below.Height is > -wing and < 9
                            && MathF.Abs(below.Lateral) < track.Layout.HalfWidth + wing,
                        $"{name} at {vertex.Position}, {below.Height} m above {below.Distance} m"
                    );
                }
            }
        }
    }

    [Theory]
    [MemberData(nameof(Names))]
    public void FallingOff_EndsAboveTheGround_Everywhere(string name)
    {
        const float step = 1f / 120;
        const float spacing = 90;
        var tuning = new GliderTuning();
        var track = Worlds[name].Track;
        var ground = Assert.IsAssignableFrom<IGround>(track.Ground);
        var falls = 0;
        for (var distance = 0f; distance < track.Length; distance += spacing)
        {
            foreach (var steer in (ReadOnlySpan<float>)[-1, 1])
            {
                // up to speed, a jump over the rail, and away from the track
                var glider = new Glider(track, tuning, distance);
                var pilot = new Autopilot(track, tuning);
                for (var i = 0; i < 1100 && !glider.Teleport.HasMoved; i++)
                {
                    var isCharging = i is >= 420 and < 480;
                    var input =
                        i < 480 ? pilot.Decide(glider) : new GliderInput(Throttle: 1, Steer: steer);
                    glider.Step(
                        input with
                        {
                            LeftTrigger = isCharging,
                            RightTrigger = isCharging,
                        },
                        step
                    );
                    Assert.True(
                        ground.ClearanceAt(glider.Position) > 1,
                        $"{glider.Position}, after {distance} m"
                    );
                }

                falls += glider.Falls;
            }
        }

        Assert.True(falls > track.Length / spacing / 2, $"only {falls} falls");
    }

    [Fact]
    public void AbyssGround_IsWhereItIsDrawn()
    {
        const float tolerance = 3; // between the corners of the mesh, the ground is a little rougher than it looks
        var (track, model) = Worlds[TrackRoster.DarkAbyss.Name];
        var ground = Assert.IsAssignableFrom<IGround>(track.Ground);
        var rock = model.Meshes.Single(mesh => mesh.Name == "Rock");
        var line = Enumerable
            .Range(0, (int)track.Length / 10)
            .Select(i => track.FrameAt(i * 10).Position)
            .ToArray();
        var (near, off) = (0, 0);
        foreach (var vertex in rock.Vertices.Where((_, i) => i % 5 == 0))
        {
            var isBoulder = track
                .Rocks.ToArray()
                .Any(rock => Vector3.Distance(rock.Center, vertex.Position) < rock.Radius * 1.5f);
            if (!isBoulder && line.Any(point => Vector3.Distance(point, vertex.Position) < 60))
            {
                near++;
                off += MathF.Abs(ground.ClearanceAt(vertex.Position)) > tolerance ? 1 : 0;
            }
        }

        Assert.True(near > 500, $"only {near} places");
        Assert.True(off < near / 20, $"{off} of {near} places");
    }

    [Fact]
    public void AbyssRocks_LookLikeWhatThePhysicsCollideWith()
    {
        var (track, model) = Worlds[TrackRoster.DarkAbyss.Name];
        var vertices = model.Meshes.Single(mesh => mesh.Name == "Rock").Vertices;
        foreach (var rock in track.Rocks)
        {
            var distances = vertices
                .Select(vertex => Vector3.Distance(vertex.Position, rock.Center))
                .Where(distance => distance < rock.Radius * 1.5f)
                .ToArray();

            Assert.NotEmpty(distances);
            Assert.InRange(distances.Average() / rock.Radius, 0.8f, 1.15f);
        }
    }
}
