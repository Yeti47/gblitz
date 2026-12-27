using System.Numerics;
using GBlitz.CrossCutting.Models;

namespace GBlitz.Features.Factions;

/// <summary>
/// Generates the Talon Federation's home: a round platform above the clouds, held by giant talons with a glowing tip for
/// each element, and with mountains around it.
/// </summary>
internal sealed class TalonAerie
{
    private const float Radius = 16.5f; // leaves some space around the gliders
    private const float Thickness = 1.3f;
    private const int Sectors = 48;
    private const float CrestRadius = 3.85f; // the tips of the wings stay inside the light
    private const float LightRadius = 5.35f; // around the crest
    private const float LightHeight = 0.015f; // above the floor, or both would flicker

    private const int TalonSides = 7;
    private const int TalonRings = 22;
    private const float TipStart = 0.74f; // the rest of a talon glows

    private const int Peaks = 34;
    private const int PeakSides = 9;
    private const float Foot = -30; // hidden in the clouds
    private const float SnowLine = 0.62f;

    private static readonly Vector3 Middle = new(0, Backdrop.FloorHeight, -Backdrop.CarouselRadius);

    // where the tiles change, from the middle to the edge
    private static readonly float[] Tiles = [0, 5.2f, 5.5f, 8.4f, 11.6f, 14.4f, 15.2f, Radius];

    // Frost, night, fire, thunder, spirit, and light. All of them are in the back, where the camera sees them.
    private static readonly (float Angle, Vector3 Color)[] Talons =
    [
        (-112, new(0.35f, 1.5f, 3.6f)),
        (-139, new(0.2f, 2.5f, 1.9f)),
        (-166, new(3.6f, 1.0f, 0.15f)),
        (166, new(3.3f, 2.6f, 0.3f)),
        (139, new(1.9f, 0.9f, 3.8f)),
        (112, new(3.0f, 2.6f, 1.8f)),
    ];

    private readonly MeshBuilder _stone = new();
    private readonly MeshBuilder _slate = new();
    private readonly MeshBuilder _metal = new();
    private readonly MeshBuilder _lights = new();
    private readonly MeshBuilder _crest = new();
    private readonly MeshBuilder _rock = new();
    private readonly MeshBuilder _snow = new();

    /// <summary>A bird with spread wings, seen from far away.</summary>
    /// <returns>The model. Its wings are raised by 1 m; scaling that makes them beat.</returns>
    public static ModelData Bird()
    {
        var mesh = new MeshBuilder();
        var (head, tail) = (new Vector3(0, 0.1f, 0.85f), new Vector3(0, 0.05f, -0.85f));
        foreach (var side in (ReadOnlySpan<float>)[-1, 1])
        {
            var shoulder = new Vector3(side * 0.14f, 0.1f, 0.30f);
            var hip = new Vector3(side * 0.14f, 0.1f, -0.25f);
            var wrist = new Vector3(side * 1.25f, 0.75f, 0.50f);
            var elbow = new Vector3(side * 1.15f, 0.70f, 0.08f);
            var tip = new Vector3(side * 2.7f, 1, -0.35f);
            var fan = new Vector3(side * 0.26f, 0.05f, -0.85f);
            // both sides, as they are seen from above and below
            foreach (var up in (ReadOnlySpan<Vector3>)[Vector3.UnitY, -Vector3.UnitY])
            {
                mesh.Quad(head, shoulder, hip, tail, up);
                mesh.Quad(hip, fan, tail, tail, up);
                mesh.Quad(shoulder, wrist, elbow, hip, up);
                mesh.Quad(wrist, tip, elbow, elbow, up);
            }
        }

        return Model(mesh.Build("Bird", Painted(new Vector3(0.05f, 0.05f, 0.08f), 0, 0.8f)));
    }

    /// <summary>Builds the platform and everything around it.</summary>
    /// <param name="crest">The sign on the floor.</param>
    /// <returns>The model.</returns>
    public ModelData Build(Crest crest)
    {
        AddPlatform();
        AddCrest();
        AddPeaks();
        var tips = Talons.Select(talon => AddTalon(talon.Angle, talon.Color)).ToArray();
        return Model([
            _stone.Build("Stone", Painted(new Vector3(0.20f, 0.19f, 0.22f), 0, 0.55f)),
            _slate.Build("Slate", Painted(new Vector3(0.095f, 0.095f, 0.125f), 0, 0.38f)),
            _metal.Build("Metal", Painted(new Vector3(0.17f, 0.15f, 0.17f), 0.85f, 0.36f)),
            _lights.Build(
                "Lights",
                new MaterialData
                {
                    Surface = SurfaceKind.Glow,
                    BaseColor = new Vector4(2.6f, 1.55f, 0.55f, 0),
                }
            ),
            _crest.Build(
                "Crest",
                new MaterialData
                {
                    Surface = SurfaceKind.Picture,
                    BaseColor = new Vector4(2.6f, 2.6f, 2.6f, 1), // as bright as the lights
                    BaseColorImage = crest.ReadImage(),
                }
            ),
            _rock.Build("Rock", Painted(new Vector3(0.17f, 0.16f, 0.23f), 0, 0.9f)),
            _snow.Build("Snow", Painted(new Vector3(0.80f, 0.80f, 0.88f), 0, 0.7f)),
            .. tips,
        ]);
    }

    /// <summary>A round floor of alternating tiles, like the feathers of a wing, with lines of light.</summary>
    private void AddPlatform()
    {
        for (var ring = 0; ring < Tiles.Length - 1; ring++)
        {
            var (inner, outer) = (Tiles[ring], Tiles[ring + 1]);
            var isTrim = outer - inner < 1;
            for (var i = 0; i < Sectors; i++)
            {
                var mesh =
                    isTrim ? _metal
                    : (i / 2 + ring) % 2 == 0 ? _stone
                    : _slate;
                mesh.Quad(
                    Around(i, inner),
                    Around(i, outer),
                    Around(i + 1, outer),
                    Around(i + 1, inner),
                    Vector3.UnitY
                );
            }
        }

        for (var i = 0; i < Sectors; i++)
        {
            var down = -Vector3.UnitY * Thickness;
            var outward = Around(i, 1) - Middle;
            // the edge, and below it a hull that gets narrower
            _metal.Quad(
                Around(i, Radius),
                Around(i + 1, Radius),
                Around(i + 1, Radius) + down,
                Around(i, Radius) + down,
                outward
            );
            _metal.Quad(
                Around(i, Radius) + down,
                Around(i + 1, Radius) + down,
                Around(i + 1, 5) + down * 5,
                Around(i, 5) + down * 5,
                outward - Vector3.UnitY
            );
            AddLight(
                Around(i, LightRadius - 0.05f),
                Around(i, LightRadius + 0.05f),
                Around(i + 1, LightRadius + 0.05f),
                Around(i + 1, LightRadius - 0.05f)
            );
        }

        static Vector3 Around(int sector, float radius)
        {
            var (sin, cos) = MathF.SinCos(sector * MathF.Tau / Sectors);
            return Middle + new Vector3(sin, 0, cos) * radius;
        }
    }

    private void AddCrest()
    {
        var back = Add(0, 0);
        Add(1, 0);
        var front = Add(0, 1);
        Add(1, 1);
        _crest.Triangle(back, front, back + 1);
        _crest.Triangle(back + 1, front, front + 1);

        // a corner of the image, whose top is in the back
        uint Add(float u, float v)
        {
            var place = new Vector3(u * 2 - 1, 0, v * 2 - 1) * CrestRadius;
            return _crest.Add(
                new Vertex(
                    Middle + place + Vector3.UnitY * LightHeight,
                    Vector3.UnitY,
                    Vector4.UnitX,
                    new Vector2(u, v)
                )
            );
        }
    }

    private void AddLight(Vector3 a, Vector3 b, Vector3 c, Vector3 d)
    {
        // the X of the texture coordinates makes the light even
        var first = Add(a);
        Add(b);
        Add(c);
        Add(d);
        _lights.Triangle(first, first + 1, first + 2);
        _lights.Triangle(first, first + 2, first + 3);

        uint Add(Vector3 position) =>
            _lights.Add(
                new Vertex(
                    position + Vector3.UnitY * LightHeight,
                    Vector3.UnitY,
                    Vector4.UnitW,
                    Vector2.UnitX
                )
            );
    }

    /// <summary>A claw that reaches up from below the platform and bends over it.</summary>
    /// <returns>Its glowing tip.</returns>
    private MeshData AddTalon(float degrees, Vector3 color)
    {
        var (sin, cos) = MathF.SinCos(degrees * MathF.PI / 180);
        var outward = new Vector3(sin, 0, cos);
        var aside = Vector3.Cross(Vector3.UnitY, outward);
        var tip = new MeshBuilder();
        for (var i = 0; i < TalonRings; i++)
        {
            var (from, to) = ((float)i / TalonRings, (float)(i + 1) / TalonRings);
            for (var side = 0; side < TalonSides; side++)
            {
                var a = Point(from, side);
                var c = Point(to, side + 1);
                var mesh =
                    from >= TipStart ? tip
                    : i is 3 or 4 or 9 ? _stone // rings around the claw
                    : _metal;
                mesh.Quad(
                    a,
                    Point(to, side),
                    c,
                    Point(from, side + 1),
                    (a + c) / 2 - Spine((from + to) / 2)
                );
            }
        }

        return tip.Build(
            "Tip",
            new MaterialData
            {
                BaseColor = new Vector4(0.02f, 0.02f, 0.02f, 1),
                Emissive = color,
                Metallic = 0,
            }
        );

        Vector3 Spine(float t) =>
            Middle
            + outward * (Radius - 1.5f + 4.5f * MathF.Sin(MathF.PI * t * 0.78f) - 7 * t * t * t)
            + Vector3.UnitY * (-5 + 15 * MathF.Pow(t, 0.92f) - 3.2f * t * t * t * t);

        Vector3 Point(float t, int side)
        {
            const float step = 0.01f;
            var along = Vector3.Normalize(Spine(t + step) - Spine(t - step));
            var across = Vector3.Cross(along, aside);
            var width =
                1.15f
                * MathF.Pow(1 - t, 0.75f)
                * (1 + 0.35f * MathF.Exp(-60 * (t - 0.18f) * (t - 0.18f)));
            var (sideSin, sideCos) = MathF.SinCos(side * MathF.Tau / TalonSides);
            // slightly flat, like a real claw
            return Spine(t) + (across * sideCos * 1.25f + aside * sideSin * 0.8f) * width;
        }
    }

    /// <summary>Mountains that rise out of the clouds, always in the same places.</summary>
    private void AddPeaks()
    {
        var random = new Random(11);
        for (var i = 0; i < Peaks; i++)
        {
            // only where the camera looks
            var angle = MathF.PI + (random.NextSingle() - 0.5f) * 2.5f;
            var distance = 130 + 520 * MathF.Pow((float)i / Peaks, 1.3f);
            // the farther away, the higher they may be without hiding the sky
            var height = -Foot + distance * (0.01f + 0.10f * random.NextSingle());
            var foot = new Vector3(MathF.Sin(angle) * distance, Foot, MathF.Cos(angle) * distance);
            AddPeak(random, foot, height, height * (0.65f + 0.4f * random.NextSingle()));
        }
    }

    private void AddPeak(Random random, Vector3 foot, float height, float width)
    {
        var top = foot + new Vector3(Vary(0.12f) * width, height, Vary(0.12f) * width);
        var turn = random.NextSingle() * MathF.Tau;
        var low = new Vector3[PeakSides];
        var middle = new Vector3[PeakSides];
        for (var i = 0; i < PeakSides; i++)
        {
            // every other edge is a ridge
            var (sin, cos) = MathF.SinCos(turn + i * MathF.Tau / PeakSides);
            var reach = width * (i % 2 == 0 ? 1.1f : 0.72f) * (1 + Vary(0.2f));
            low[i] = foot + new Vector3(sin, 0, cos) * reach;
            middle[i] =
                Vector3.Lerp(low[i], top, SnowLine + Vary(0.12f))
                - new Vector3(sin, 0, cos) * (reach * 0.08f);
        }

        for (var i = 0; i < PeakSides; i++)
        {
            var next = (i + 1) % PeakSides;
            var outward = low[i] + low[next] - 2 * foot + Vector3.UnitY;
            _rock.Quad(low[i], middle[i], middle[next], low[next], outward);
            _snow.Quad(middle[i], top, top, middle[next], outward);
        }

        float Vary(float amount) => (random.NextSingle() * 2 - 1) * amount;
    }

    private static ModelData Model(params MeshData[] meshes) =>
        new(meshes, new Dictionary<string, Matrix4x4>());

    private static MaterialData Painted(Vector3 color, float metallic, float roughness) =>
        new()
        {
            BaseColor = new Vector4(color, 1),
            Metallic = metallic,
            Roughness = roughness,
        };
}
