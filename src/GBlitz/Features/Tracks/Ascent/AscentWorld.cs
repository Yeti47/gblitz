using System.Numerics;
using GBlitz.CrossCutting.Models;
using GBlitz.Simulation.Tracks;

namespace GBlitz.Features.Tracks.Ascent;

/// <summary>The surroundings of Glory's Ascent. So far, only level ground with holes for the road.</summary>
/// <param name="track">The track.</param>
internal sealed class AscentWorld(Track track) : IScenery
{
    /// <summary>Altitude of the ground.</summary>
    public const float GroundHeight = 0;

    /// <summary>Altitude of the endless plane that the ground hides. The tube has to fit in between.</summary>
    public const float BelowEverything = -400;

    private const float GroundTile = 60; // metres
    private const float RimWidth = 0.5f; // the ground ends inside of the tube's wall

    /// <inheritdoc />
    public IGround Ground { get; } = new Shaft(track);

    /// <inheritdoc />
    public IEnumerable<MeshData> Build()
    {
        var mesh = new MeshBuilder(GroundTile);
        var holes = new[] { GlorysAscent.GroundEntry, GlorysAscent.GroundExit }.Select(HoleAt);
        new HoledGround([.. holes], GlorysAscent.TubeRadius + RimWidth).AddTo(mesh, GroundHeight);
        var material = MaterialData.Load("rock") with
        {
            BaseColor = new Vector4(0.42f, 0.55f, 0.26f, 1),
        };
        return [mesh.Build("Ground", material)];
    }

    /// <inheritdoc />
    public float GroundBelow(Vector3 place) => GroundHeight;

    /// <summary>Where the tube's axis goes through the ground, as X and Z.</summary>
    private Vector2 HoleAt(float distance)
    {
        var frame = track.FrameAt(distance);
        var axis = frame.Position + frame.Up * GlorysAscent.TubeRadius;
        return new(axis.X, axis.Z);
    }

    /// <summary>Level ground, except where the road leads through it.</summary>
    private sealed class Shaft : IGround
    {
        private const float Margin = 60; // around the road: the tube's walls keep gliders in
        private const float NoGround = 1000;

        private readonly Vector3 _low;
        private readonly Vector3 _high;

        public Shaft(Track track)
        {
            const int step = 20;
            var (from, to) = (GlorysAscent.GroundEntry - Margin, GlorysAscent.GroundExit + Margin);
            var places = Enumerable
                .Range(0, (int)((to - from) / step) + 1)
                .Select(i => track.FrameAt(from + i * step).Position)
                .ToArray();
            _low = places.Aggregate(Vector3.Min) - new Vector3(Margin);
            _high = places.Aggregate(Vector3.Max) + new Vector3(Margin);
        }

        public float ClearanceAt(Vector3 place)
        {
            var isInside =
                place.X > _low.X
                && place.X < _high.X
                && place.Z > _low.Z
                && place.Z < _high.Z
                && place.Y > _low.Y;
            return isInside && place.Y < _high.Y ? NoGround : place.Y - GroundHeight;
        }
    }
}
