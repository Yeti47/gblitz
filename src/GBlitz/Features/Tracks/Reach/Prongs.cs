using System.Numerics;
using GBlitz.CrossCutting.Models;
using GBlitz.Simulation.Tracks;

namespace GBlitz.Features.Tracks.Reach;

/// <summary>
/// What the lightning stands between: talons that grip the ground beside the road, and marks on the road where it strikes
/// from the clouds.
/// </summary>
/// <param name="track">The track.</param>
internal sealed class Prongs(Track track)
{
    private const float BesideRoad = 2.5f; // from the edge of the surface, behind the rail
    private const float Overshoot = 0.6f; // of a talon's tip, above the lightning
    private const float Lean = 0.30f; // of its height: how far a talon bends away from the road before its tip comes back
    private const int Scutes = 9; // the horny rings around it
    private const int JointsPerScute = 3;
    private const int Sides = 8;
    private const float TipStart = 0.84f; // of its length: what glows
    private const float MarkWidth = 0.35f;
    private const float MarkHeight = 0.06f;

    private readonly MeshBuilder _metal = new();
    private readonly MeshBuilder _copper = new();
    private readonly MeshBuilder _tips = new();
    private readonly MeshBuilder _marks = new();

    /// <summary>Generates them.</summary>
    /// <param name="materials">The surfaces.</param>
    /// <returns>Their parts, in world space.</returns>
    public IEnumerable<MeshData> Build(ReachMaterials materials)
    {
        foreach (var field in track.ElectricFields)
        {
            var frame = track.FrameAt(field.Distance);
            if (frame.IsCurled)
            {
                continue; // those wander along the wall, on the rings of Tunnel.cs
            }

            if (Lightning.IsStrike(field))
            {
                AddMark(frame, field);
                continue;
            }

            foreach (var side in (ReadOnlySpan<float>)[-1, 1])
            {
                var edge = field.Lateral + side * field.Width / 2;
                if (MathF.Abs(edge) > frame.HalfWidth - 1)
                {
                    AddTalon(frame, side, field.Top + Overshoot);
                }
                else
                {
                    AddSlimProng(frame, edge, field.Top);
                }
            }
        }

        return
        [
            _metal.Build("Prongs", materials.Metal),
            _copper.Build("Prong windings", materials.Copper),
            _tips.Build("Prong tips", ReachMaterials.Glowing(ReachMaterials.Charge)),
            _marks.Build("Strike marks", ReachMaterials.Glowing(new Vector3(3.4f, 2.7f, 0.3f))),
        ];
    }

    /// <summary>A claw that rises beside the road, and points at the one on the other side.</summary>
    private void AddTalon(in TrackFrame frame, float side, float height)
    {
        const float sunk = 2.5f; // the ground is that far below the road, more or less
        var foot = frame.At(side * (frame.HalfWidth + BesideRoad)).Position - frame.Up;
        var (outward, up, along) = (frame.Right * side, frame.Up, frame.Forward);
        var thickness = 0.55f + height * 0.065f;

        Tube.Add(
            _metal,
            Scutes * JointsPerScute,
            Sides,
            share => Middle(share * TipStart),
            share => Radius(share * TipStart) * Scute(share)
        );
        Tube.Add(_tips, 6, Sides, share => Middle(TipOf(share)), share => Radius(TipOf(share)));
        AddWinding();

        // three toes hold on to the ground: one away from the road, and one to either side
        foreach (var way in (Vector3[])[outward, along, -along])
        {
            var toe = Vector3.Normalize(way + outward * 0.35f) * (1.6f + height * 0.22f);
            Tube.Add(
                _metal,
                8,
                6,
                share =>
                    foot
                    + toe * share
                    + up
                        * (
                            0.5f
                            + 0.9f * MathF.Sin(share * MathF.PI)
                            - (sunk + 0.5f) * share * share
                        ),
                share => thickness * 0.62f * (1.02f - share)
            );
        }

        static float TipOf(float share) => TipStart + share * (1 - TipStart);

        // each ring is widest at its top, like the scales on a bird's leg
        static float Scute(float share)
        {
            var into = share * Scutes % 1;
            return share is 0 or 1 ? 1 : 1 + 0.13f * into;
        }

        float Radius(float share) => thickness * MathF.Pow(1.004f - share, 0.75f);

        Vector3 Middle(float share)
        {
            var bend = MathF.Sin(share * MathF.PI * 0.85f) - 0.9f * share * share;
            return foot
                + up * ((height + 1) * MathF.Sin(share * MathF.PI / 2))
                + outward * (height * Lean * bend);
        }

        void AddWinding()
        {
            const float from = 0.14f;
            const float to = 0.40f;
            const int turns = 7;
            Tube.Add(
                _copper,
                turns * 10,
                5,
                share =>
                {
                    var place = from + (to - from) * share;
                    var (sin, cos) = MathF.SinCos(share * turns * MathF.Tau);
                    // level circles are close enough, because it still stands upright here
                    return Middle(place) + (outward * cos + along * sin) * (Radius(place) * 1.16f);
                },
                _ => 0.13f
            );
        }
    }

    /// <summary>A rod on the road. It bends out of the way of whoever hits it, so it has to look like that.</summary>
    private void AddSlimProng(in TrackFrame frame, float lateral, float height)
    {
        const float tip = 0.9f;
        var foot = frame.At(lateral).Position;
        var up = frame.Up;
        Tube.Add(
            _metal,
            2,
            8,
            share => foot + up * (0.35f * share),
            share => 0.42f - 0.22f * share
        );
        Tube.Add(
            _metal,
            4,
            6,
            share => foot + up * ((height - tip) * share),
            share => 0.17f - 0.05f * share
        );
        Tube.Add(
            _tips,
            4,
            6,
            share => foot + up * (height - tip * (1 - share)),
            share => 0.19f * (1.03f - share)
        );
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
}
