using System.Numerics;
using GBlitz.CrossCutting.Models;

namespace GBlitz.Features.Factions.Lucrum;

/// <summary>
/// Generates a banknote, and lets it fall like a leaf. Somebody up there has too many, but the wind keeps them off the roof.
/// </summary>
internal static class LucrumBanknote
{
    private const float HalfSpan = 1.15f; // metres; giant, or nobody would see them from here
    private const float HalfWidth = 0.50f;
    private const float Layer = 0.012f; // between the paper and the print

    // they fall behind the roof, from above the picture into the smog
    private const float Top = 24;
    private const float Bottom = -20;
    private const float FallSpeed = 1.5f; // metres per second
    private const float MinDistance = 30; // from the middle of the roof
    private const float DistanceRange = 34;
    private const float View = 0.85f; // radians to both sides of -Z
    private const float FadeHeight = 1.5f; // they grow and shrink there, instead of popping up

    // steps that spread any number of them evenly in all three directions (from the plastic number)
    private const float Step1 = 0.8191725f;
    private const float Step2 = 0.6710436f;
    private const float Step3 = 0.5497005f;

    /// <summary>Builds it.</summary>
    /// <returns>The model, lying on its back.</returns>
    public static ModelData Build()
    {
        var paper = new MeshBuilder();
        paper.Sheet(16, 4, (u, v) => At(u * 2 - 1, v * 2 - 1, 0));
        var print = new MeshBuilder();
        foreach (var side in (ReadOnlySpan<float>)[-Layer, Layer])
        {
            // a field on either side, and a portrait in between
            foreach (var middle in (ReadOnlySpan<float>)[-0.61f, 0.61f])
            {
                print.Sheet(6, 2, (u, v) =>
                    At(middle + (u - 0.5f) * 0.6f, (v - 0.5f) * 1.6f, side)
                );
            }

            print.Sheet(12, 4, (angle, radius) =>
            {
                var (sin, cos) = MathF.SinCos(angle * MathF.Tau);
                return At(sin * radius * 0.22f, cos * radius * 0.72f, side);
            });
        }

        return new ModelData(
            [
                paper.Build("Paper", Matte(new Vector3(0.70f, 0.82f, 0.60f))),
                print.Build("Print", Matte(new Vector3(0.07f, 0.34f, 0.17f))),
            ],
            new Dictionary<string, Matrix4x4>()
        );
    }

    /// <summary>Lets the notes fall. Each one swings from side to side, and is slowest where it turns around.</summary>
    /// <param name="index">Which note.</param>
    /// <param name="time">In seconds.</param>
    /// <returns>Where it is.</returns>
    public static Matrix4x4 FallAt(int index, float time)
    {
        const float height = Top - Bottom;
        var pace = 0.8f + 0.4f * Share(index, Step3);
        var fallen = (Share(index, Step1) * height + time * FallSpeed * pace) % height;
        var size = Math.Clamp(MathF.Min(fallen, height - fallen) / FadeHeight, 0.001f, 1);

        var swing = time * (0.9f + 0.4f * Share(index, Step2)) + index * 1.7f;
        var (sin, cos) = MathF.SinCos(swing);
        var angle = (Share(index, Step2) * 2 - 1) * View;
        var distance = MinDistance + DistanceRange * Share(index, Step3);
        var place = new Vector3(
            MathF.Sin(angle) * distance,
            Top - fallen + 0.35f * MathF.Cos(swing * 2), // up at both ends of the swing
            -MathF.Cos(angle) * distance - Backdrop.CarouselRadius
        );
        // it lies on the air, so it tilts the most at the ends, and turns slowly
        var heading = index * 2.4f + time * 0.25f;
        var tilt = Matrix4x4.CreateRotationZ(0.75f * sin) * Matrix4x4.CreateRotationX(0.25f * cos);
        var turn = Matrix4x4.CreateRotationY(heading);
        var aside = Vector3.TransformNormal(Vector3.UnitX, turn) * (1.5f * sin);
        return Matrix4x4.CreateScale(size)
            * tilt
            * turn
            * Matrix4x4.CreateTranslation(place + aside);
    }

    private static float Share(int index, float step) => (index + 1) * step % 1;

    /// <summary>A place on the note.</summary>
    /// <param name="across">From one end (-1) to the other (1).</param>
    /// <param name="along">From the rear (-1) to the front (1).</param>
    /// <param name="layer">Distance from the paper.</param>
    private static Vector3 At(float across, float along, float layer)
    {
        var rise = 0.20f * across * across;
        var curl = 0.07f * MathF.Sin(along * 2.2f + across * 1.5f); // it has been in many hands
        return new Vector3(across * HalfSpan, rise + curl + layer, along * HalfWidth);
    }

    private static MaterialData Matte(Vector3 color) =>
        new()
        {
            BaseColor = new Vector4(color, 1),
            Metallic = 0,
            Roughness = 0.8f,
        };
}
