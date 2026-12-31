using System.Numerics;
using GBlitz.CrossCutting.Models;
using GBlitz.Simulation.Tracks;

namespace GBlitz.Features.Tracks.Reach;

/// <summary>
/// What the lightning stands between: talons of dark metal beside the road, and marks on the road where it strikes from the
/// clouds.
/// </summary>
/// <param name="track">The track.</param>
internal sealed class Prongs(Track track)
{
    private const float BesideRoad = 1.6f; // from the edge of the surface, behind the rail
    private const float SkyHeight = 50; // fields that reach higher have no prongs
    private const int Joints = 7;
    private const float Lean = 0.22f; // of its height: how far a talon bends away from the road before its tip comes back
    private const float SlimWidth = 0.35f; // of a prong that stands on the road
    private const float MarkWidth = 0.35f;
    private const float MarkHeight = 0.06f;

    private readonly MeshBuilder _metal = new(6);
    private readonly MeshBuilder _tips = new();
    private readonly MeshBuilder _marks = new();

    /// <summary>Generates them.</summary>
    /// <returns>Their parts, in world space.</returns>
    public IEnumerable<MeshData> Build()
    {
        foreach (var field in track.ElectricFields)
        {
            var frame = track.FrameAt(field.Distance);
            if (frame.IsCurled)
            {
                continue; // those wander along the wall
            }

            if (field.Top > SkyHeight)
            {
                AddMark(frame, field);
                continue;
            }

            foreach (var side in (ReadOnlySpan<float>)[-1, 1])
            {
                var edge = field.Lateral + side * field.Width / 2;
                if (MathF.Abs(edge) > frame.HalfWidth - 1)
                {
                    AddTalon(frame, side, field.Top + 0.6f);
                }
                else
                {
                    AddSlimProng(frame, edge, field.Top);
                }
            }
        }

        return
        [
            _metal.Build(
                "Prongs",
                MaterialData.Load("metal") with
                {
                    BaseColor = new Vector4(0.75f, 0.72f, 0.95f, 1),
                }
            ),
            _tips.Build("Prong tips", Glowing(new Vector3(3.2f, 3.8f, 7))),
            _marks.Build("Strike marks", Glowing(new Vector3(3.4f, 2.7f, 0.3f))),
        ];
    }

    /// <summary>A claw that rises beside the road, and points at the one on the other side.</summary>
    private void AddTalon(in TrackFrame frame, float side, float height)
    {
        var foot = frame.At(side * (frame.HalfWidth + BesideRoad)).Position - frame.Up;
        var (outward, up, along) = (frame.Right * side, frame.Up, frame.Forward);
        for (var i = 0; i < Joints; i++)
        {
            var (from, to) = ((float)i / Joints, (float)(i + 1) / Joints);
            var mesh = i == Joints - 1 ? _tips : _metal;
            var (near, far) = (Ring(from), Ring(to));
            for (var corner = 0; corner < 4; corner++)
            {
                var other = (corner + 1) % 4;
                mesh.Quad(
                    near[corner],
                    near[other],
                    far[other],
                    far[corner],
                    near[corner] + near[other] - Middle(from) * 2
                );
            }
        }

        Vector3 Middle(float share)
        {
            var bend = MathF.Sin(share * MathF.PI * 0.85f) - 0.9f * share * share;
            return foot
                + up * ((height + 1) * MathF.Sin(share * MathF.PI / 2))
                + outward * (height * Lean * bend);
        }

        Vector3[] Ring(float share)
        {
            var size = (0.35f + height * 0.045f) * (1 - share * 0.93f);
            var middle = Middle(share);
            return
            [
                middle + (outward + along) * size,
                middle + (outward - along) * size,
                middle - (outward + along) * size,
                middle - (outward - along) * size,
            ];
        }
    }

    /// <summary>A rod on the road. It bends out of the way of whoever hits it, so it has to look like that.</summary>
    private void AddSlimProng(in TrackFrame frame, float lateral, float height)
    {
        const float half = SlimWidth / 2;
        const float tip = 0.7f;
        var place = PlaceAt(frame, lateral);
        _metal.Box(new Vector3(-half, 0, -half), new Vector3(half, height - tip, half), place);
        _tips.Box(new Vector3(-half, height - tip, -half), new Vector3(half, height, half), place);
    }

    private void AddMark(in TrackFrame frame, in ElectricField field)
    {
        var place = PlaceAt(frame, field.Lateral);
        var x = field.Width / 2;
        const float z = 3; // half the glider's length, and a little of the lightning's
        var inner = new Vector2(x - MarkWidth, z - MarkWidth);
        _marks.Box(new Vector3(-x, 0, -z), new Vector3(x, MarkHeight, -inner.Y), place);
        _marks.Box(new Vector3(-x, 0, inner.Y), new Vector3(x, MarkHeight, z), place);
        _marks.Box(new Vector3(-x, 0, -inner.Y), new Vector3(-inner.X, MarkHeight, inner.Y), place);
        _marks.Box(new Vector3(inner.X, 0, -inner.Y), new Vector3(x, MarkHeight, inner.Y), place);
    }

    private static Matrix4x4 PlaceAt(in TrackFrame frame, float lateral) =>
        // CreateWorld wants what -Z faces, so this makes +Z the racing direction
        Matrix4x4.CreateWorld(frame.At(lateral).Position, -frame.Forward, frame.Up);

    private static MaterialData Glowing(Vector3 light) =>
        new()
        {
            BaseColor = new Vector4(0.02f, 0.02f, 0.02f, 1),
            Emissive = light,
            Metallic = 0,
        };
}
