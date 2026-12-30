using System.Numerics;

namespace GBlitz.Features.Tracks.Veil;

/// <summary>Things to see from afar: a red lattice tower, and holograms in the sky.</summary>
internal static class Landmarks
{
    private const float LatticeHeight = 520;
    private const float LatticeSpread = 110; // of its feet from its middle
    private const int LatticeStoreys = 12;

    public static void Build(Lots lots, VeilMeshes meshes)
    {
        var (low, high) = lots.Area;
        Lattice(meshes, new Vector3(low.X - 700, 0, float.Lerp(low.Y, high.Y, 0.7f)));
        var random = new Random(5);
        // giant koi that hang in the air above the city, and rings around nothing
        for (var i = 0; i < 6; i++)
        {
            var at = new Vector3(
                float.Lerp(low.X, high.X, random.NextSingle()),
                230 + 90 * random.NextSingle(),
                float.Lerp(low.Y, high.Y, random.NextSingle())
            );
            if (i % 2 == 0)
            {
                Koi(meshes, at, random.NextSingle() * MathF.Tau);
            }
            else
            {
                Rings(meshes, at);
            }
        }
    }

    private static void Lattice(VeilMeshes meshes, Vector3 foot)
    {
        Span<Vector3> below = stackalloc Vector3[4];
        Span<Vector3> above = stackalloc Vector3[4];
        Level(below, 0, foot);
        for (var storey = 1; storey <= LatticeStoreys; storey++)
        {
            Level(above, (float)storey / LatticeStoreys, foot);
            for (var i = 0; i < 4; i++)
            {
                var next = (i + 1) % 4;
                Tower.Strut(meshes.Paper, below[i], above[i], 3);
                Tower.Strut(meshes.Paper, above[i], above[next], 1.4f);
                Tower.Strut(meshes.Paper, below[i], above[next], 0.8f);
                Tower.Strut(meshes.Paper, below[next], above[i], 0.8f);
            }

            above.CopyTo(below);
        }

        var top = foot + Vector3.UnitY * LatticeHeight;
        Tower.Beam(meshes.Pink, top, top + Vector3.UnitY * 120, 3, 0.4f, 8);
        Tower.Beam(
            meshes.Windows,
            foot + Vector3.UnitY * 250,
            foot + Vector3.UnitY * 275,
            48,
            48,
            16
        );

        static void Level(Span<Vector3> corners, float height, Vector3 foot)
        {
            var spread = LatticeSpread * MathF.Pow(1 - height, 1.8f) + 8;
            for (var i = 0; i < 4; i++)
            {
                var (sin, cos) = MathF.SinCos((i + 0.5f) * MathF.PI / 2);
                corners[i] = foot + new Vector3(sin * spread, height * LatticeHeight, cos * spread);
            }
        }
    }

    private static void Koi(VeilMeshes meshes, Vector3 at, float yaw)
    {
        const float length = 80;
        var turn = Matrix4x4.CreateRotationY(yaw) * Matrix4x4.CreateTranslation(at);
        // the body, from head to tail, swimming in a slow curve
        meshes.Hologram.Sheet(24, 16, (u, v) =>
        {
            var thick = 11 * MathF.Sin(MathF.PI * MathF.Pow(u, 0.65f)) * (1 - 0.6f * u) + 1;
            var (sin, cos) = MathF.SinCos(v * MathF.Tau);
            var bend = 9 * MathF.Sin(u * 4) * u;
            return Vector3.Transform(
                new Vector3(bend + cos * thick * 0.7f, sin * thick, (0.5f - u) * length),
                turn
            );
        });
        foreach (
            var (start, reach, lift) in (ReadOnlySpan<(float, float, float)>)
                [(0.95f, 26, 14), (0.95f, 26, -14), (0.45f, 12, 17), (0.3f, 16, -12)]
        )
        {
            meshes.Hologram.Sheet(6, 4, (u, v) =>
                Vector3.Transform(
                    new Vector3(
                        9 * MathF.Sin(start * 4) * start + 4 * u * v,
                        lift * u * (0.4f + 0.6f * v),
                        (0.5f - start) * length - reach * u * (1 - 0.5f * v)
                    ),
                    turn
                )
            );
        }
    }

    private static void Rings(VeilMeshes meshes, Vector3 at)
    {
        for (var ring = 0; ring < 3; ring++)
        {
            var radius = 26f + ring * 9;
            var tilt =
                Matrix4x4.CreateRotationX(0.3f + ring * 0.25f)
                * Matrix4x4.CreateRotationY(ring * 1.3f);
            const int parts = 48;
            for (var i = 0; i < parts; i++)
            {
                Tower.Strut(ring == 1 ? meshes.Pink : meshes.Cyan, At(i), At(i + 1), 0.5f);
            }

            Vector3 At(int i)
            {
                var (sin, cos) = MathF.SinCos(i * MathF.Tau / parts);
                return at + Vector3.Transform(new Vector3(cos * radius, 0, sin * radius), tilt);
            }
        }
    }
}
