using System.Numerics;
using GBlitz.Simulation.Tracks;

namespace GBlitz.Features.Tracks.Veil;

/// <summary>
/// The swordsmen swing their katanas exactly where <see cref="Blade"/> says they are at the race's time, and give a strike
/// away: their eyes open and the line it will cut lights up on the floor. Spirit cranes lift off as the player passes
/// through the hall, and circle the tower.
/// </summary>
internal sealed class Statues : ICreature
{
    /// <summary>How many spirit cranes there are.</summary>
    public const int Cranes = 14;

    private const int CirclingCranes = 9; // the others wait in the hall
    private const float Kneeling = 4.6f; // metres from a statue's middle to the hilt in its hands
    private const float MasterLength = 16; // blades of this length, facing each other, are the master's
    private const float HighHand = 2;
    private const float BladeWidth = 7; // metres of blade for every time the model's width
    private const float MasterHilt = 2.2f;
    private const float StatueHead = 9.5f;
    private const float StatueFace = 2.3f; // in front of the statue's middle
    private const float MasterHead = 31.8f;
    private const float MasterFace = 3.2f;
    private const float MasterSize = 3.8f;
    private const float StatueSize = 1.6f; // of the eyes

    private readonly Track _track;
    private readonly TowerAxis _tower;
    private readonly TrackFrame[] _frames; // one for every blade
    private readonly TrackFrame _master;
    private float _distance;
    private float _clock;

    public Statues(Track track)
    {
        _track = track;
        _tower = new TowerAxis(track);
        _frames = [.. Blades.Select(blade => track.FrameAt(blade.Distance))];
        _master = track.FrameAt(Blades.First(IsMasters).Distance);
    }

    /// <summary>All of the hall's blades.</summary>
    public static IReadOnlyList<Blade> Blades => BlacklightVeil.Layout.Blades;

    /// <summary>The blades of the statues that kneel beside the road, low.</summary>
    public static IReadOnlyList<Blade> Sides { get; } =
    [.. Blades.Where(blade => !IsMasters(blade) && blade.Height < HighHand)];

    /// <summary>The blades of those that hold their hilts high.</summary>
    public static IReadOnlyList<Blade> High { get; } =
    [.. Blades.Where(blade => !IsMasters(blade) && blade.Height >= HighHand)];

    /// <inheritdoc />
    public void Advance(float distance, float seconds, float clock) =>
        (_distance, _clock) = (distance, clock);

    /// <inheritdoc />
    public void Write(Span<Matrix4x4> transforms)
    {
        var statues = Take(ref transforms, StatuesDesign.Piece.Statue);
        var high = Take(ref transforms, StatuesDesign.Piece.HighStatue);
        var master = Take(ref transforms, StatuesDesign.Piece.Master);
        var hilts = Take(ref transforms, StatuesDesign.Piece.Hilt);
        var katanas = Take(ref transforms, StatuesDesign.Piece.Katana);
        var eyes = Take(ref transforms, StatuesDesign.Piece.Eyes);
        var lines = Take(ref transforms, StatuesDesign.Piece.CutLine);
        var bodies = Take(ref transforms, StatuesDesign.Piece.CraneBody);
        var lefts = Take(ref transforms, StatuesDesign.Piece.CraneLeft);
        var rights = Take(ref transforms, StatuesDesign.Piece.CraneRight);

        var (low, tall, eye) = (0, 0, 0);
        var masterThreat = 0f;
        for (var i = 0; i < Blades.Count; i++)
        {
            var blade = Blades[i];
            var frame = _frames[i];
            var threat = blade.ThreatAt(_clock);
            var isMasters = IsMasters(blade);
            PlaceSword(blade, frame, isMasters ? MasterHilt : 1, out hilts[i], out katanas[i]);
            lines[i] = PlaceLine(blade, frame, threat);
            if (isMasters)
            {
                masterThreat = MathF.Max(masterThreat, threat);
                continue;
            }

            var side = MathF.Sign(blade.Pivot);
            var place = Place(
                frame.Position + frame.Right * (blade.Pivot + side * Kneeling),
                frame.Up,
                frame.Right * -side
            );
            if (blade.Height < HighHand)
            {
                statues[low++] = place;
            }
            else
            {
                high[tall++] = place;
            }

            eyes[eye++] = Eyes(StatueHead, StatueFace, StatueSize, threat) * place;
        }

        master[0] = Place(_master.Position, _master.Up, -_master.Forward);
        eyes[eye] = Eyes(MasterHead, MasterFace, MasterSize, masterThreat) * master[0];
        PlaceCranes(bodies, lefts, rights);

        static Span<Matrix4x4> Take(ref Span<Matrix4x4> rest, StatuesDesign.Piece piece)
        {
            var count = StatuesDesign.CountOf(piece);
            var taken = rest[..count];
            rest = rest[count..];
            return taken;
        }
    }

    private static bool IsMasters(Blade blade) =>
        blade.Length >= MasterLength && blade.Height < HighHand;

    /// <summary>A model's place: where its origin goes, and where its +Y and +Z point.</summary>
    private static Matrix4x4 Place(Vector3 position, Vector3 up, Vector3 forward)
    {
        var x = Vector3.Cross(up, forward);
        return new Matrix4x4(
            x.X,
            x.Y,
            x.Z,
            0,
            up.X,
            up.Y,
            up.Z,
            0,
            forward.X,
            forward.Y,
            forward.Z,
            0,
            position.X,
            position.Y,
            position.Z,
            1
        );
    }

    private void PlaceSword(
        in Blade blade,
        in TrackFrame frame,
        float size,
        out Matrix4x4 hilt,
        out Matrix4x4 katana
    )
    {
        var (sin, cos) = MathF.SinCos(blade.AngleAt(_clock) * MathF.PI / 180);
        var direction = frame.Right * sin + frame.Up * cos;
        var pivot = frame.Position + frame.Right * blade.Pivot + frame.Up * blade.Height;
        // the edge is on the model's +X side, and leads the strike: turned about its length for a swing to the left
        var face = blade.Lowered > blade.Raised ? -frame.Forward : frame.Forward;
        var place = Place(pivot, direction, face);
        var width = blade.Length / BladeWidth;
        hilt = Matrix4x4.CreateScale(size) * place;
        katana = Matrix4x4.CreateScale(width, blade.Length, width) * place;
    }

    /// <summary>The UV line on the floor, which runs out from the statue's side as the strike draws near.</summary>
    private Matrix4x4 PlaceLine(in Blade blade, in TrackFrame frame, float threat)
    {
        if (threat <= 0)
        {
            return default;
        }

        var edge = _track.Layout.HalfWidth;
        var (sin, _) = MathF.SinCos(blade.Lowered * MathF.PI / 180);
        var from = Math.Clamp(blade.Pivot, -edge, edge);
        var to = Math.Clamp(blade.Pivot + sin * blade.Length, -edge, edge);
        to = float.Lerp(from, to, MathF.Min(threat * 1.4f, 1));
        var middle = frame.Position + frame.Right * ((from + to) / 2) + frame.Up * 0.03f;
        return Matrix4x4.CreateScale(MathF.Abs(to - from), 1, 1)
            * Place(middle, frame.Up, -frame.Forward);
    }

    /// <summary>Eyes in a head: slits that open as a strike draws near.</summary>
    private static Matrix4x4 Eyes(float height, float face, float size, float threat) =>
        Matrix4x4.CreateScale(size, size * (0.25f + 1.25f * threat), size)
        * Matrix4x4.CreateTranslation(0, height, face);

    private void PlaceCranes(Span<Matrix4x4> bodies, Span<Matrix4x4> lefts, Span<Matrix4x4> rights)
    {
        for (var i = 0; i < Cranes; i++)
        {
            Matrix4x4 place;
            var flap = MathF.Sin(_clock * (2.4f + i % 3 * 0.3f) + i * 1.9f) * 0.55f;
            if (i < CirclingCranes)
            {
                var turn = _clock * (0.09f + i % 4 * 0.012f) + i * 2.1f;
                var (sin, cos) = MathF.SinCos(turn);
                var out3 = new Vector3(cos, 0, sin);
                var heading = new Vector3(-sin, 0, cos);
                var altitude = float.Lerp(
                    _tower.RoadFoot,
                    _tower.RoadHead,
                    (i + 0.5f) / CirclingCranes
                );
                var position = _tower.At(altitude) + out3 * (135 + i % 3 * 20);
                place = Matrix4x4.CreateScale(2.4f) * Place(position, Vector3.UnitY, heading);
            }
            else
            {
                // they sit beside the road until the player comes, then rise ahead of them
                var waiting = i - CirclingCranes;
                var start = BlacklightVeil.DojoEnd - 280 + waiting * 45;
                var progress = Math.Clamp((_distance - (start - 130)) / 320, 0, 1);
                var frame = _track.FrameAt(start + progress * 90);
                var side = waiting % 2 == 0 ? 1 : -1;
                var rise = progress * progress * (3 - 2 * progress);
                var position =
                    frame.Position
                    + frame.Right * (side * float.Lerp(21, 9, rise))
                    + frame.Up * (0.2f + rise * 15);
                flap *= MathF.Min(progress * 6, 1);
                place = Place(position, frame.Up, frame.Forward);
            }

            bodies[i] = place;
            // the wings turn about the body's long axis
            lefts[i] = Matrix4x4.CreateRotationZ(-flap) * place;
            rights[i] = Matrix4x4.CreateRotationZ(flap) * place;
        }
    }
}
