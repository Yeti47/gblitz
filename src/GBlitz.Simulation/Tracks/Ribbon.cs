using System.Numerics;

namespace GBlitz.Simulation.Tracks;

/// <summary>
/// The surface of one road, as frames at equal distances: the lap itself, or a shortcut. Places on it are given as progress
/// on the lap. A shortcut is shorter than what it skips, so one metre there counts as more than one.
/// </summary>
/// <param name="frames">The frames.</param>
/// <param name="road">Which road it is. See <see cref="TrackLocation.Road"/>.</param>
/// <param name="start">Where on the lap it begins.</param>
/// <param name="spacing">Metres between two frames.</param>
/// <param name="lapSpacing">The progress on the lap from one frame to the next.</param>
/// <param name="isLoop">The last frame is followed by the first one.</param>
internal sealed class Ribbon(
    TrackFrame[] frames,
    int road,
    float start,
    float spacing,
    float lapSpacing,
    bool isLoop
)
{
    // Between two surfaces that face each other like this, only one can be below a glider.
    private const float MinAgreement = 0.5f;

    /// <summary>The frames.</summary>
    public ReadOnlySpan<TrackFrame> Frames => frames;

    /// <summary>Its length in metres.</summary>
    public float Length => (isLoop ? frames.Length : frames.Length - 1) * spacing;

    /// <summary>The surface at a place.</summary>
    /// <param name="distance">Progress on the lap, within one lap.</param>
    public TrackFrame FrameAt(float distance)
    {
        var position = (distance - start) / lapSpacing;
        if (!isLoop)
        {
            position = Math.Clamp(position, 0, frames.Length - 1);
        }

        var index = isLoop ? (int)position : Math.Min((int)position, frames.Length - 2);
        return Between(index % frames.Length, position - index);
    }

    /// <summary>Finds a point relative to the surface, near a known place.</summary>
    /// <param name="point">The point.</param>
    /// <param name="near">Where it was a moment ago, within one lap.</param>
    public TrackLocation Locate(Vector3 point, float near)
    {
        const int range = 6; // samples in both directions; far more than anything moves in one step
        var center = (int)((near - start) / lapSpacing);
        if (!isLoop)
        {
            center = Math.Clamp(center, 0, frames.Length - 1);
        }

        var best = 0;
        var bestSquared = float.MaxValue;
        for (var i = center - range; i <= center + range; i++)
        {
            var index = Neighbor(i);
            var squared = Vector3.DistanceSquared(frames[index].Position, point);
            if (squared < bestSquared)
            {
                (best, bestSquared) = (index, squared);
            }
        }

        return LocateAt(point, best);
    }

    /// <summary>Finds the surface a point is above, anywhere on this road.</summary>
    /// <param name="point">The point.</param>
    /// <param name="up">The opposite of where it falls.</param>
    /// <param name="location">
    /// The closest surface below so far. Replaced if there is a closer one here, or if there was none.
    /// </param>
    /// <param name="found">Whether there was one. True afterwards, if there is one here.</param>
    public void FindBelow(Vector3 point, Vector3 up, ref TrackLocation location, ref bool found)
    {
        for (var i = 0; i < frames.Length; i++)
        {
            // cheap test first: most of the track is far away
            var offset = point - frames[i].Position;
            if (
                MathF.Abs(Vector3.Dot(offset, frames[i].Forward)) > spacing
                || !frames[i].HasSurface
                || !frames[i].IsCurled && Vector3.Dot(frames[i].GravityUp, up) < MinAgreement
            )
            {
                continue;
            }

            var candidate = LocateAt(point, i);
            if (
                candidate.Frame.HasSurface
                && MathF.Abs(candidate.Lateral) <= candidate.Frame.HalfWidth
                && candidate.Height >= 0
                && (!found || candidate.Height < location.Height)
            )
            {
                location = candidate;
                found = true;
            }
        }
    }

    private TrackLocation LocateAt(Vector3 point, int nearest)
    {
        // the point lies between the nearest sample and one of its neighbours
        var along = Vector3.Dot(point - frames[nearest].Position, frames[nearest].Forward);
        var index = along >= 0 ? nearest : Neighbor(nearest - 1);
        if (!isLoop)
        {
            index = Math.Min(index, frames.Length - 2);
        }

        var origin = frames[index].Position;
        var segment = frames[Neighbor(index + 1)].Position - origin;
        var fraction = Math.Clamp(
            Vector3.Dot(point - origin, segment) / segment.LengthSquared(),
            0,
            1
        );
        var frame = Between(index, fraction);
        var (lateral, height) = frame.Project(point);
        var distance = start + (index + fraction) * lapSpacing;
        if (isLoop && distance >= frames.Length * lapSpacing)
        {
            distance -= frames.Length * lapSpacing;
        }

        return new TrackLocation(distance, lateral, height, frame.At(lateral), road);
    }

    private TrackFrame Between(int index, float fraction)
    {
        var a = frames[index];
        var b = frames[Neighbor(index + 1)];
        return new TrackFrame(
            Vector3.Lerp(a.Position, b.Position, fraction),
            Vector3.Normalize(Vector3.Lerp(a.Forward, b.Forward, fraction)),
            Vector3.Normalize(Vector3.Lerp(a.Up, b.Up, fraction)),
            float.Lerp(a.Curvature, b.Curvature, fraction),
            fraction < 0.5f ? a.HasSurface : b.HasSurface,
            // exactly the same on ordinary stretches, where even rounding would be a turn
            a.GravityUp == b.GravityUp
                ? a.GravityUp
                : Vector3.Normalize(Vector3.Lerp(a.GravityUp, b.GravityUp, fraction))
        )
        {
            Curl = float.Lerp(a.Curl, b.Curl, fraction),
            HalfWidth = float.Lerp(a.HalfWidth, b.HalfWidth, fraction),
        };
    }

    private int Neighbor(int index) =>
        isLoop
            ? (index % frames.Length + frames.Length) % frames.Length
            : Math.Clamp(index, 0, frames.Length - 1);
}
