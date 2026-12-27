using System.Numerics;
using GBlitz.CrossCutting.Models;

namespace GBlitz.Features.Factions.Talons;

/// <summary>Generates an eagle in flight, seen from far away: what counts is its outline.</summary>
internal static class TalonBird
{
    private const int WingFeathers = 7; // that stick out at the end of a wing
    private const int TailFeathers = 5;
    private const float Hand = 1.95f; // where they begin, from the middle of the body (m)

    // they circle far behind the gliders, where all of them are in view
    private static readonly Vector3 FlightCenter = new(4, 6, -75);
    private const float MinDistance = 12;
    private const float DistanceSteps = 3;
    private const float HeightSteps = 1.5f;
    private const float FlightSpeed = 5; // metres per second
    private const float Bank = 0.35f;
    private const float BeatSpeed = 5.5f;
    private const float GoldenAngle = 2.39996f; // spreads any number of them evenly

    // along the body, from the beak to the tail: place, height, and radius
    private static readonly Vector3[] Body =
    [
        new(1.02f, 0.05f, 0.005f),
        new(0.93f, 0.09f, 0.035f),
        new(0.84f, 0.11f, 0.085f),
        new(0.72f, 0.12f, 0.105f),
        new(0.58f, 0.10f, 0.110f),
        new(0.36f, 0.07f, 0.165f),
        new(0.08f, 0.05f, 0.185f),
        new(-0.24f, 0.05f, 0.145f),
        new(-0.52f, 0.06f, 0.080f),
        new(-0.72f, 0.06f, 0.020f),
    ];

    /// <summary>Builds the bird. It heads along +Z.</summary>
    /// <returns>The model. Its wings are raised by 1 m; scaling that makes them beat.</returns>
    public static ModelData Build()
    {
        var mesh = new MeshBuilder();
        mesh.Sheet(10, 18, BodyAt);
        for (var i = 0; i < TailFeathers; i++)
        {
            var spread = (i - (TailFeathers - 1) / 2f) * 0.17f;
            AddFeather(
                mesh,
                new Vector3(spread * 0.18f, 0.06f, -0.52f),
                new Vector3(MathF.Sin(spread), 0, -MathF.Cos(spread)) * 0.62f,
                0.085f,
                0
            );
        }

        foreach (var side in (ReadOnlySpan<float>)[-1, 1])
        {
            mesh.Sheet(14, 5, (along, across) => WingAt(side, along, across));
            for (var i = 0; i < WingFeathers; i++)
            {
                // from the front, where they are long and point outwards, to the back
                var share = (float)i / (WingFeathers - 1);
                var angle = float.Lerp(-0.12f, 1.05f, share);
                var length = float.Lerp(0.88f, 0.52f, share * share);
                var root = WingAt(side, 0.93f, 0.08f + 0.80f * share);
                AddFeather(
                    mesh,
                    root,
                    new Vector3(side * MathF.Cos(angle), 0, -MathF.Sin(angle)) * length,
                    0.075f,
                    0.13f
                );
            }
        }

        var material = new MaterialData
        {
            BaseColor = new Vector4(0.055f, 0.045f, 0.055f, 1),
            Metallic = 0,
            Roughness = 0.75f,
        };
        return new ModelData([mesh.Build("Bird", material)], new Dictionary<string, Matrix4x4>());
    }

    /// <summary>Lets the birds circle.</summary>
    /// <param name="index">Which bird.</param>
    /// <param name="time">In seconds.</param>
    /// <returns>Where it is.</returns>
    public static Matrix4x4 FlightAt(int index, float time)
    {
        var distance = MinDistance + index * 7 % 13 * DistanceSteps;
        var angle = index * GoldenAngle + time * FlightSpeed / distance;
        var (sin, cos) = MathF.SinCos(angle);
        // beats its wings for a while, then glides
        var effort = Math.Clamp(MathF.Sin(time * 0.6f + index * 1.9f) * 2, 0, 1);
        var wings = 0.45f + 0.75f * effort * MathF.Sin(time * BeatSpeed + index);
        return Matrix4x4.CreateScale(1, wings, 1)
            * Matrix4x4.CreateRotationZ(-Bank)
            * Matrix4x4.CreateRotationY(angle + MathF.PI / 2)
            * Matrix4x4.CreateTranslation(
                FlightCenter
                    + new Vector3(sin * distance, index * 5 % 9 * HeightSteps, cos * distance)
            );
    }

    private static Vector3 BodyAt(float around, float along)
    {
        var place = along * (Body.Length - 1);
        var index = Math.Min((int)place, Body.Length - 2);
        var share = place - index;
        // Catmull-Rom, for a smooth outline
        var before = Body[Math.Max(index - 1, 0)];
        var after = Body[Math.Min(index + 2, Body.Length - 1)];
        var (from, to) = (Body[index], Body[index + 1]);
        var ring =
            0.5f
            * (
                2 * from
                + (to - before) * share
                + (2 * before - 5 * from + 4 * to - after) * share * share
                + (3 * from - before - 3 * to + after) * share * share * share
            );
        var (sin, cos) = MathF.SinCos(around * MathF.Tau);
        var radius = MathF.Max(ring.Z, 0.003f);
        return new Vector3(sin * radius, ring.Y + cos * radius * 0.9f, ring.X);
    }

    /// <summary>A place on a wing.</summary>
    /// <param name="side">-1 or 1.</param>
    /// <param name="along">From the shoulder (0) to the hand (1).</param>
    /// <param name="across">From the front edge (0) to the back edge (1).</param>
    private static Vector3 WingAt(float side, float along, float across)
    {
        // the wrist is in front of the shoulder, and the hand bends back again
        var front =
            0.34f + 0.26f * MathF.Sin(MathF.PI * MathF.Min(1, along * 0.82f)) - 0.10f * along;
        var scallop = 0.022f * MathF.Abs(MathF.Sin(along * MathF.PI * 9)); // the ends of the feathers
        var back = -0.36f + 0.10f * along + 0.05f * MathF.Sin(along * MathF.PI * 2) - scallop;
        var arch = 0.045f * MathF.Sin(MathF.PI * MathF.Min(1, across * 1.3f)) * (1 - along * 0.5f);
        return new Vector3(
            side * float.Lerp(0.06f, Hand, along),
            RiseAt(along) + arch,
            float.Lerp(front, back, across)
        );
    }

    // steep at the shoulder, and flatter outside
    private static float RiseAt(float along) => 0.08f + 0.72f * MathF.Sin(along * 1.25f);

    /// <summary>A feather that gets wider first, and ends round.</summary>
    /// <param name="mesh">Where it goes.</param>
    /// <param name="root">Where it begins.</param>
    /// <param name="way">Where it points, and how far.</param>
    /// <param name="width">Half its width.</param>
    /// <param name="curl">How far its end bends up.</param>
    private static void AddFeather(
        MeshBuilder mesh,
        Vector3 root,
        Vector3 way,
        float width,
        float curl
    )
    {
        var aside = Vector3.Normalize(Vector3.Cross(Vector3.UnitY, way)) * width;
        mesh.Sheet(2, 8, (across, along) =>
        {
            var shape = MathF.Sqrt(MathF.Max(0, 1 - MathF.Pow(along, 5))) * (0.7f + 0.3f * along);
            return root
                + way * along
                + aside * ((across * 2 - 1) * shape)
                + Vector3.UnitY * (curl * (0.6f * along + along * along));
        });
    }
}
