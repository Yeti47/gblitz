using System.Numerics;
using GBlitz.CrossCutting.Models;
using GBlitz.Features.Tracks.Ascent;
using GBlitz.Simulation.Tracks;

namespace GBlitz.Tests.Features.Tracks.Ascent;

public sealed class AscentWorldTests
{
    private static readonly Track Track = new(GlorysAscent.Layout);
    private static readonly LandField Field = new(Track);
    private static readonly CloudSea Clouds = new(Track, Field);
    private static readonly MeshData[] World = [.. new AscentWorld(Track).Build()];

    [Theory]
    [InlineData(GlorysAscent.GroundEntry)]
    [InlineData(GlorysAscent.GroundExit)]
    public void Ground_IsOpenWhereTheTubeGoesThroughIt_AndClosedAroundIt(float distance)
    {
        var frame = Track.FrameAt(distance);
        var axis = frame.Position + frame.Up * GlorysAscent.TubeRadius;
        var land = TrianglesNear(axis, 260, "Land", "Water");
        for (var angle = 0f; angle < MathF.Tau; angle += 0.1f)
        {
            var across = frame.Right * MathF.Sin(angle) - frame.Up * MathF.Cos(angle);
            for (var radius = 0f; radius < GlorysAscent.TubeRadius; radius += 4)
            {
                Assert.False(IsCovered(land, axis + across * radius));
            }

            Assert.True(IsCovered(land, axis + across * (GlorysAscent.TubeRadius + 2)));
            Assert.True(IsCovered(land, axis + across * 44)); // where the hole's square ends
            Assert.True(IsCovered(land, axis + across * 180));
        }
    }

    [Theory]
    [InlineData("Land")]
    [InlineData("Clouds above")]
    public void Surface_FacesUpEverywhere(string name)
    {
        foreach (var mesh in World.Where(mesh => mesh.Name == name))
        {
            for (var i = 0; i < mesh.Indices.Length; i += 3)
            {
                var a = mesh.Vertices[mesh.Indices[i]].Position;
                var b = mesh.Vertices[mesh.Indices[i + 1]].Position;
                var c = mesh.Vertices[mesh.Indices[i + 2]].Position;
                Assert.True(Vector3.Cross(b - a, c - a).Y > 0, $"upside down at {a}");
            }
        }
    }

    [Fact]
    public void Tube_StaysAboveTheEndlessPlane()
    {
        for (var at = GlorysAscent.GroundEntry; at < GlorysAscent.GroundExit; at += 10)
        {
            var lowest = Track.FrameAt(at).Position.Y - 2 * GlorysAscent.TubeRadius;
            Assert.True(lowest > AscentWorld.BelowEverything);
        }
    }

    [Fact]
    public void Road_StaysAboveTheClouds_ExceptWhereItDivesThroughThem()
    {
        for (var at = 0f; at < Track.Length; at += 5)
        {
            var isDive = at is > GlorysAscent.DiveStart and < GlorysAscent.GroundExit + 1480;
            var altitude = Track.FrameAt(at).Position.Y;
            Assert.True(isDive || altitude > CloudSea.Layer.Top + 50, $"{altitude} at {at}");
        }
    }

    [Fact]
    public void Peak_StandsAboveTheClouds_AndEverythingElseBelow()
    {
        Assert.True(Field.HeightAt(LandField.Peak) > CloudSea.Layer.Top + 400);
        for (var x = -6000; x <= 6000; x += 150)
        {
            for (var z = -6000; z <= 6000; z += 150)
            {
                var place = LandField.Peak + new Vector2(x, z);
                Assert.True(
                    Vector2.Distance(place, LandField.Peak) < 900
                        || Field.HeightAt(place) < CloudSea.Layer.Base,
                    $"{Field.HeightAt(place)} at {place}"
                );
            }
        }
    }

    [Fact]
    public void CloudSurfaces_StayInsideTheirLayer_SoThatNobodySeesThemselvesPassThrough()
    {
        // right where the road goes through them
        foreach (var hole in (Vector2[])[Field.Entry, Field.Exit])
        {
            for (var x = -40; x <= 40; x += 10)
            {
                for (var z = -40; z <= 40; z += 10)
                {
                    var place = hole + new Vector2(x, z);
                    Assert.True(Clouds.HeightAt(place, isUpper: true) < CloudSea.Layer.Top - 10);
                    Assert.True(Clouds.HeightAt(place, isUpper: false) > CloudSea.Layer.Base + 10);
                }
            }
        }
    }

    [Fact]
    public void Clouds_StayBelowTheRoad_ExceptWhereItDivesThroughThem()
    {
        for (var at = 0f; at < Track.Length; at += 40)
        {
            var position = Track.FrameAt(at).Position;
            if (position.Y > CloudSea.Layer.Top)
            {
                var clouds = Clouds.HeightAt(new Vector2(position.X, position.Z), isUpper: true);
                Assert.True(clouds < position.Y - 10 || position.Y < 1420, $"{clouds} at {at}");
            }
        }
    }

    [Theory]
    [InlineData("Palace walls")]
    [InlineData("Palace stone")]
    [InlineData("Viaduct pillars")]
    public void Foundations_EndInsideTheClouds(string name)
    {
        var lowest = World
            .Where(mesh => mesh.Name == name)
            .SelectMany(mesh => mesh.Vertices)
            .Min(vertex => vertex.Position.Y);
        Assert.InRange(lowest, CloudSea.Layer.Base, CloudSea.Layer.Top - 50);
    }

    [Fact]
    public void River_PassesTheDive()
    {
        var closest = float.MaxValue;
        for (var angle = 0f; angle < MathF.Tau; angle += 0.05f)
        {
            for (var radius = 80; radius < 600; radius += 10)
            {
                var (sin, cos) = MathF.SinCos(angle);
                var place = Field.Entry + new Vector2(sin, cos) * radius;
                if (Field.HeightAt(place) < LandField.WaterLevel)
                {
                    closest = MathF.Min(closest, radius);
                }
            }
        }

        Assert.InRange(closest, 130, 400);
    }

    [Fact]
    public void Scenery_LeavesTheRoadClear()
    {
        const float room = 9; // above the road
        var solid = World.Where(mesh => mesh.Material.Surface != SurfaceKind.Cloud);
        var cells = new Dictionary<(int, int, int), List<Vector3>>();
        foreach (var vertex in solid.SelectMany(mesh => mesh.Vertices))
        {
            var cell = CellOf(vertex.Position);
            if (!cells.TryGetValue(cell, out var places))
            {
                cells[cell] = places = [];
            }

            places.Add(vertex.Position);
        }

        for (var at = 0f; at < Track.Length; at += 4)
        {
            var frame = Track.FrameAt(at);
            var (x, y, z) = CellOf(frame.Position);
            for (var i = 0; i < 27; i++)
            {
                if (
                    !cells.TryGetValue(
                        (x + i % 3 - 1, y + i / 3 % 3 - 1, z + i / 9 - 1),
                        out var near
                    )
                )
                {
                    continue;
                }

                foreach (var place in near)
                {
                    var (lateral, height) = frame.Project(place);
                    var along = Vector3.Dot(place - frame.Position, frame.Forward);
                    Assert.False(
                        MathF.Abs(along) < 3
                            && MathF.Abs(lateral) < frame.HalfWidth + 1
                            && height > 0 // what ends behind a wall is out of the way
                            && height < (frame.IsClosed ? 1 / frame.Curl : room),
                        $"{place} at {at}"
                    );
                }
            }
        }

        static (int, int, int) CellOf(Vector3 place) =>
            (
                (int)MathF.Floor(place.X / 60),
                (int)MathF.Floor(place.Y / 60),
                (int)MathF.Floor(place.Z / 60)
            );
    }

    private static List<(Vector2 A, Vector2 B, Vector2 C)> TrianglesNear(
        Vector3 place,
        float reach,
        params string[] names
    )
    {
        var middle = new Vector2(place.X, place.Z);
        var triangles = new List<(Vector2, Vector2, Vector2)>();
        foreach (var mesh in World.Where(mesh => names.Contains(mesh.Name)))
        {
            for (var i = 0; i < mesh.Indices.Length; i += 3)
            {
                var (a, b, c) = (Corner(mesh, i), Corner(mesh, i + 1), Corner(mesh, i + 2));
                if (Vector2.Distance((a + b + c) / 3, middle) < reach)
                {
                    triangles.Add((a, b, c));
                }
            }
        }

        return triangles;

        static Vector2 Corner(MeshData mesh, int index)
        {
            var position = mesh.Vertices[mesh.Indices[index]].Position;
            return new Vector2(position.X, position.Z);
        }
    }

    private static bool IsCovered(List<(Vector2 A, Vector2 B, Vector2 C)> triangles, Vector3 place)
    {
        var at = new Vector2(place.X, place.Z);
        foreach (var (a, b, c) in triangles)
        {
            var (ab, bc, ca) = (Side(a, b), Side(b, c), Side(c, a));
            if (ab >= 0 && bc >= 0 && ca >= 0 || ab <= 0 && bc <= 0 && ca <= 0)
            {
                return true;
            }
        }

        return false;

        float Side(Vector2 from, Vector2 to)
        {
            var (f, t) = (from - at, to - at);
            return f.X * t.Y - f.Y * t.X;
        }
    }
}
