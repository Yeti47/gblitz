using System.Numerics;
using GBlitz.CrossCutting.Models;
using GBlitz.Simulation.Tracks;

namespace GBlitz.Features.Tracks.Reach;

/// <summary>
/// Where the tunnel goes through a level surface: a hole with exactly its outline, in a rectangle around it. Only for places
/// where the tunnel is closed, and heads along Z.
/// </summary>
internal sealed class TunnelMouth
{
    private const float Step = 4; // metres along the tunnel
    private const float Reach = 40; // of the rectangle, to either side of the tunnel's axis

    private readonly List<(Vector3 Left, Vector3 Right)> _outline = [];
    private readonly float _altitude;

    /// <summary>Finds the hole.</summary>
    /// <param name="track">The track.</param>
    /// <param name="altitude">Of the surface.</param>
    /// <param name="start">Where to begin searching, in metres from the start line.</param>
    /// <param name="end">Where to stop.</param>
    public TunnelMouth(Track track, float altitude, float start, float end)
    {
        _altitude = altitude;
        for (var distance = start; distance < end; distance += Step)
        {
            var frame = track.FrameAt(distance);
            if (!frame.IsClosed)
            {
                continue;
            }

            var cosine = 1 - (altitude - frame.Position.Y) * frame.Curl / frame.Up.Y;
            if (MathF.Abs(cosine) <= 1)
            {
                var lateral = MathF.Acos(cosine) / frame.Curl;
                var (left, right) = (frame.At(-lateral).Position, frame.At(lateral).Position);
                _outline.Add(left.X < right.X ? (left, right) : (right, left));
            }
        }

        if (_outline.Count < 2)
        {
            throw new ArgumentException(
                $"The tunnel doesn't go through {altitude} m between {start} m and {end} m, or isn't closed there."
            );
        }

        _outline.Sort((a, b) => a.Left.Z.CompareTo(b.Left.Z));
        var axis = (_outline[0].Left.X + _outline[0].Right.X) / 2;
        Low = new Vector2(axis - Reach, _outline[0].Left.Z);
        High = new Vector2(axis + Reach, _outline[^1].Left.Z);
    }

    /// <summary>The rectangle's corner with the lowest X and Z.</summary>
    public Vector2 Low { get; }

    /// <summary>The opposite corner.</summary>
    public Vector2 High { get; }

    /// <summary>Fills the rectangle around the hole.</summary>
    /// <param name="mesh">Receives the faces.</param>
    /// <param name="uv">The texture coordinate of all their corners.</param>
    public void AddTo(MeshBuilder mesh, Vector2 uv)
    {
        for (var i = 0; i < _outline.Count - 1; i++)
        {
            var (near, far) = (_outline[i], _outline[i + 1]);
            LevelFaces.AddQuad(
                mesh,
                At(Low.X, near.Left.Z),
                At(Low.X, far.Left.Z),
                At(far.Left.X, far.Left.Z),
                At(near.Left.X, near.Left.Z),
                uv
            );
            LevelFaces.AddQuad(
                mesh,
                At(near.Right.X, near.Right.Z),
                At(far.Right.X, far.Right.Z),
                At(High.X, far.Right.Z),
                At(High.X, near.Right.Z),
                uv
            );
        }
    }

    private Vector3 At(float x, float z) => new(x, _altitude, z);
}
