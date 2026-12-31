using System.Numerics;
using GBlitz.CrossCutting.Models;
using GBlitz.Simulation.Tracks;

namespace GBlitz.Features.Tracks;

/// <summary>What shortcuts look like, and how they are joined to the lap.</summary>
/// <param name="track">The track.</param>
internal sealed class ShortcutSurface(Track track)
{
    /// <summary>Whether a place on one road is on another one, too. There, nothing may stand between them.</summary>
    /// <param name="place">The place.</param>
    /// <param name="distance">Progress on the lap.</param>
    /// <param name="road">The road it belongs to.</param>
    public bool IsOnOtherRoad(Vector3 place, float distance, int road) =>
        track.TryFindOtherRoad(place, track.Locate(place, distance, road), 0, out _);

    /// <summary>
    /// The part of a shortcut that isn't on the lap anyway. Where both overlap, two surfaces in the same place would flicker.
    /// </summary>
    /// <param name="road">Which road.</param>
    /// <param name="progress">Where this segment is on the lap.</param>
    /// <param name="metres">Where it is in metres, for its markings.</param>
    /// <param name="surface">Receives the surface.</param>
    /// <param name="structure">Receives what is below it.</param>
    public void Add(
        int road,
        (float Start, float End) progress,
        (float Start, float End) metres,
        MeshBuilder surface,
        MeshBuilder structure
    )
    {
        var (near, far) = progress;
        var (from, to) = (track.FrameAt(near, road), track.FrameAt(far, road));
        var (nearOpen, farOpen) = (OpenPart(from, near, road), OpenPart(to, far, road));
        if (nearOpen.Right <= nearOpen.Left && farOpen.Right <= farOpen.Left)
        {
            return;
        }

        var magnet = MagnetAt((near + far) / 2, road);
        var a = surface.Add(VertexAt(from, near, nearOpen.Left, road, metres.Start, magnet));
        var b = surface.Add(VertexAt(from, near, nearOpen.Right, road, metres.Start, magnet));
        var c = surface.Add(VertexAt(to, far, farOpen.Right, road, metres.End, magnet));
        var d = surface.Add(VertexAt(to, far, farOpen.Left, road, metres.End, magnet));
        surface.Triangle(a, b, c);
        surface.Triangle(a, c, d);
        var depth = -Track.Thickness;
        structure.Strip(
            from.At(nearOpen.Left).Position + from.Up * depth,
            from.At(nearOpen.Right).Position + from.Up * depth,
            to.At(farOpen.Right).Position + to.Up * depth,
            to.At(farOpen.Left).Position + to.Up * depth,
            -from.Up,
            metres.Start,
            metres.End
        );
    }

    /// <summary>What is left of a shortcut's width beside the lap. Empty where the lap covers all of it.</summary>
    private (float Left, float Right) OpenPart(in TrackFrame frame, float distance, int road)
    {
        var (left, right) = (-frame.HalfWidth, frame.HalfWidth);
        var isLeftCovered = IsOnOtherRoad(frame.At(left).Position, distance, road);
        var isRightCovered = IsOnOtherRoad(frame.At(right).Position, distance, road);
        if (isLeftCovered && isRightCovered)
        {
            return (right, right);
        }

        if (!isLeftCovered && !isRightCovered)
        {
            return (left, right);
        }

        // the lap's edge crosses it somewhere
        var (covered, open) = isLeftCovered ? (left, right) : (right, left);
        for (var i = 0; i < 16; i++)
        {
            var middle = (covered + open) / 2;
            if (IsOnOtherRoad(frame.At(middle).Position, distance, road))
            {
                covered = middle;
            }
            else
            {
                open = middle;
            }
        }

        return isLeftCovered ? (open, right) : (left, open);
    }

    private Vertex VertexAt(
        in TrackFrame frame,
        float distance,
        float lateral,
        int road,
        float metres,
        in MagneticStrip magnet
    )
    {
        if (magnet.Width > 0)
        {
            return new(
                frame.At(lateral).Position,
                frame.Up,
                Magnetic(frame, magnet),
                new Vector2(lateral, metres)
            );
        }

        var hazard = HazardAt(distance, road);
        return new(
            frame.At(lateral).Position,
            frame.Up,
            new Vector4(
                frame.HalfWidth,
                hazard.Width > 0 ? -1 : 0,
                hazard.Lateral,
                hazard.Width / 2
            ),
            new Vector2(lateral, metres)
        );
    }

    /// <summary>What the shader has to know about a magnetic strip. See <see cref="SurfaceKind.Track"/>.</summary>
    /// <param name="frame">The road there.</param>
    /// <param name="strip">The strip.</param>
    /// <returns>The tangent. It has to be the same at all corners of a face, or the strip's ends would look like fire.</returns>
    public static Vector4 Magnetic(in TrackFrame frame, in MagneticStrip strip) =>
        new(frame.HalfWidth, -2, strip.Lateral, strip.Width / 2);

    /// <summary>The magnetic strip at a distance, or one without a width.</summary>
    /// <param name="distance">Progress on the lap.</param>
    /// <param name="road">Which road.</param>
    public MagneticStrip MagnetAt(float distance, int road) =>
        track.Layout.MagneticStrips.FirstOrDefault(strip =>
            strip.Road == road && track.Wrap(distance - strip.Start) <= strip.Length
        );

    /// <summary>All magnetic strips at a distance on the lap, from left to right.</summary>
    /// <param name="distance">The place on the lap.</param>
    public MagneticStrip[] MagnetsAt(float distance) =>
        [
            .. track
                .Layout.MagneticStrips.Where(strip =>
                    strip.Road == 0 && track.Wrap(distance - strip.Start) <= strip.Length
                )
                .OrderBy(strip => strip.Lateral),
        ];

    /// <summary>The hazard strip at a distance, or one without a width.</summary>
    /// <param name="distance">Progress on the lap.</param>
    /// <param name="road">Which road.</param>
    public HazardStrip HazardAt(float distance, int road) =>
        track.Layout.HazardStrips.FirstOrDefault(strip =>
            strip.Road == road && track.Wrap(distance - strip.Start) <= strip.Length
        );
}
