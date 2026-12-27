using System.Numerics;
using GBlitz.CrossCutting.Models;

namespace GBlitz.Features.Factions.Lucrum;

/// <summary>
/// Generates the home of Lucrum Dynamics: the roof of the highest tower in the city. Its floor is marble, and around it
/// stand the results of the last seven quarters, as stacks of giant coins.
/// </summary>
internal sealed class LucrumPenthouse
{
    /// <summary>The middle of the roof's floor.</summary>
    public static readonly Vector3 Middle = new(0, Backdrop.FloorHeight, -Backdrop.CarouselRadius);

    private const float CrestGlow = 2.2f;
    private const float WindowGlow = 2.4f;

    private const int Steps = 180; // faces of a full circle
    private const float StoneTile = 4.5f;
    private const float MetalTile = 4;
    private const float LightHeight = 0.012f; // above the surface, or both would flicker

    // the pit with the crest at the bottom; the light rings of the gliders end just outside
    private const float CrestDepth = 0.45f;
    private const float CrestRadius = 4.78f; // slightly more than in assets/factions/build.py
    private const float PitRadius = 5.12f;
    private const float StepDepth = 0.13f;

    // the floor: rays of marble, with brass between them
    private const int Rays = 24;
    private const float FloorStart = 5.42f;
    private const float FloorEnd = 14.4f;
    private const float SeamDepth = 0.015f;
    private const float SeamAngle = 0.0035f; // half the space between two rays, in radians

    // the glass around the roof: only in the back, as the camera looks over the edge in front
    private const float GlassRadius = 15.35f;
    private const float GlassHeight = 0.85f;
    private const float GlassStart = 76 * MathF.PI / 180;
    private const int Panes = 26;

    // the terrace with the stacks
    private const float TerraceDepth = -1.7f;
    private const float StackRadius = 21.5f; // from the middle of the roof
    private const float CoinRadius = 1.45f;
    private const float CoinHeight = 0.42f;
    private const int CoinSteps = 44;

    // The chart: one stack of coins per quarter, from left to right. The fifth quarter went badly, but the line above
    // doesn't mention that.
    private static readonly (float Angle, int Coins)[] Quarters =
    [
        (-118, 3),
        (-131, 5),
        (-144, 7),
        (-157, 10),
        (-170, 2),
        (177, 14),
        (164, 17),
    ];
    private const int BadQuarter = 4;
    private const float LineRise = 1.0f; // above the coins
    private const float LineWidth = 0.17f;
    private const float ArrowSize = 0.85f;

    private readonly MeshBuilder _green = new(StoneTile);
    private readonly MeshBuilder _black = new(StoneTile);
    private readonly MeshBuilder _metal = new(MetalTile);
    private readonly MeshBuilder _brass = new(MetalTile);
    private readonly MeshBuilder _coins = new();
    private readonly MeshBuilder _glass = new();
    private readonly MeshBuilder _lamps = new();
    private readonly MeshBuilder _gain = new();
    private readonly MeshBuilder _loss = new();
    private readonly Random _random = new(7);

    /// <summary>Builds the roof and everything around it.</summary>
    /// <param name="crest">The sign in the floor.</param>
    /// <returns>The model.</returns>
    public static ModelData Build(Crest crest) =>
        new(
            [
                .. new LucrumPenthouse().BuildRoof(),
                .. crest.Inlay(Middle - Vector3.UnitY * CrestDepth, CrestGlow),
                .. LoadSkyline(),
            ],
            new Dictionary<string, Matrix4x4>()
        );

    /// <summary>The city, made by <c>assets/factions/skyline.py</c>.</summary>
    private static IEnumerable<MeshData> LoadSkyline() =>
        new GlbModelLoader()
            .Load("factions/lucrum_dynamics/skyline.glb")
            .Meshes.Select(mesh =>
                mesh with
                {
                    Material = mesh.Material with { Emissive = new Vector3(WindowGlow) },
                }
            );

    private IEnumerable<MeshData> BuildRoof()
    {
        AddPit();
        AddFloor();
        AddEdge();
        AddGlass();
        AddTerrace();
        AddChart();
        var stone = MaterialData.Load("stone");
        return
        [
            _green.Build(
                "Green marble",
                stone with
                {
                    BaseColor = new Vector4(0.42f, 1.75f, 1.10f, 1),
                    Roughness = 0.42f, // polished every night, by somebody without a contract
                }
            ),
            _black.Build(
                "Black marble",
                stone with
                {
                    BaseColor = new Vector4(0.42f, 0.55f, 0.52f, 1),
                    Roughness = 0.38f,
                }
            ),
            _metal.Build(
                "Metal",
                MaterialData.Load("metal") with
                {
                    BaseColor = new Vector4(0.62f, 0.78f, 0.70f, 1),
                }
            ),
            _brass.Build("Brass", Metal(new Vector3(0.86f, 0.58f, 0.22f), 0.28f)),
            _coins.Build("Coins", Metal(new Vector3(1.00f, 0.68f, 0.24f), 0.30f)),
            _glass.Build(
                "Glass",
                new MaterialData
                {
                    BaseColor = new Vector4(0.10f, 0.22f, 0.17f, 0.22f),
                    Metallic = 0,
                    Roughness = 0.08f,
                    IsTransparent = true,
                }
            ),
            _lamps.Build("Lamps", Light(new Vector3(2.4f, 1.7f, 0.7f))),
            _gain.Build("Gain", Light(new Vector3(0.04f, 1.5f, 0.45f))),
            _loss.Build("Loss", Light(new Vector3(2.2f, 0.06f, 0.04f))),
        ];
    }

    private void AddPit()
    {
        Turn(_metal, [new(CrestRadius, -CrestDepth - 0.05f), new(CrestRadius, -StepDepth)]);
        Turn(_black, [new(CrestRadius, -StepDepth), new(PitRadius, -StepDepth)]);
        Turn(
            _brass,
            [
                new(PitRadius, -StepDepth),
                new(PitRadius, -0.02f),
                new(PitRadius + 0.02f, 0),
                new(PitRadius + 0.12f, 0),
            ]
        );
        Turn(_black, [new(PitRadius + 0.12f, 0), new(FloorStart, 0)]);
        AddLight(CrestRadius + 0.10f, CrestRadius + 0.16f, -StepDepth);
    }

    /// <summary>Rays that spread from the crest, in two rings that are turned against each other.</summary>
    private void AddFloor()
    {
        const float middle = 9.3f;
        const float ring = 0.09f; // half the width of the brass between the two rings
        Turn(_brass, [new(FloorStart, -SeamDepth), new(FloorEnd, -SeamDepth)]);
        for (var i = 0; i < Rays * 2; i++)
        {
            const float width = MathF.PI / Rays;
            var isEven = i % 2 == 0;
            var (from, to) = (i * width + SeamAngle, (i + 1) * width - SeamAngle);
            AddRay(isEven ? _green : _black, FloorStart + 0.05f, middle - ring, from, to);
            AddRay(isEven ? _black : _green, middle + ring, FloorEnd - 0.05f, from, to);
        }

        void AddRay(MeshBuilder mesh, float inner, float outer, float from, float to) =>
            mesh.Revolve(Middle, [new(inner, 0), new(outer, 0)], Steps * 2, from, to);
    }

    /// <summary>A kerb with a line of light, and the upper end of the tower.</summary>
    private void AddEdge()
    {
        Turn(
            _brass,
            [
                new(FloorEnd, -SeamDepth),
                new(FloorEnd, 0.05f),
                new(FloorEnd + 0.10f, 0.05f),
                new(FloorEnd + 0.10f, -0.05f),
            ]
        );
        Turn(_metal, [new(FloorEnd + 0.10f, -0.05f), new(FloorEnd + 0.42f, -0.05f)]);
        AddLight(FloorEnd + 0.20f, FloorEnd + 0.32f, -0.05f);
        Turn(
            _black,
            [
                new(FloorEnd + 0.42f, -0.05f),
                new(FloorEnd + 0.42f, 0.16f),
                new(FloorEnd + 1.45f, 0.16f),
            ]
        );
        Turn(
            _brass,
            [
                new(FloorEnd + 1.45f, 0.16f),
                new(FloorEnd + 1.55f, 0.10f),
                new(FloorEnd + 1.55f, -0.10f),
                new(FloorEnd + 1.40f, -0.18f),
            ]
        );
        Turn(_metal, [new(FloorEnd + 1.40f, -0.18f), new(FloorEnd + 1.40f, TerraceDepth)]);
    }

    private void AddGlass()
    {
        const float gap = 0.006f; // radians
        const float bottom = 0.16f;
        var width = (MathF.Tau - 2 * GlassStart) / Panes;
        for (var i = 0; i <= Panes; i++)
        {
            var angle = GlassStart + i * width;
            var turn = Matrix4x4.CreateRotationY(angle) * Matrix4x4.CreateTranslation(Middle);
            _brass.Box(
                new(-0.035f, bottom, GlassRadius - 0.05f),
                new(0.035f, bottom + GlassHeight + 0.03f, GlassRadius + 0.05f),
                turn
            );
            if (i < Panes)
            {
                var (from, to) = (angle + gap, angle + width - gap);
                _glass.Quad(
                    Around(from, GlassRadius, bottom),
                    Around(to, GlassRadius, bottom),
                    Around(to, GlassRadius, bottom + GlassHeight),
                    Around(from, GlassRadius, bottom + GlassHeight),
                    Middle - Around(angle + width / 2, GlassRadius, 0)
                );
            }
        }

        // the handrail
        const float top = bottom + GlassHeight;
        _brass.Revolve(
            Middle,
            [
                new(GlassRadius - 0.05f, top),
                new(GlassRadius - 0.05f, top + 0.05f),
                new(GlassRadius + 0.05f, top + 0.05f),
                new(GlassRadius + 0.05f, top),
            ],
            Steps,
            GlassStart,
            MathF.Tau - GlassStart
        );
    }

    private void AddTerrace()
    {
        const float outer = StackRadius + 2.6f;
        Turn(_green, [new(FloorEnd + 1.40f, TerraceDepth), new(outer - 0.5f, TerraceDepth)]);
        Turn(
            _brass,
            [
                new(outer - 0.5f, TerraceDepth),
                new(outer - 0.5f, TerraceDepth + 0.25f),
                new(outer, TerraceDepth + 0.25f),
                new(outer, TerraceDepth - 0.6f),
            ]
        );
        Turn(
            _metal,
            [
                new(outer, TerraceDepth - 0.6f),
                new(outer - 0.8f, TerraceDepth - 1.4f),
                new(outer - 0.8f, TerraceDepth - 9),
                new(outer - 3.5f, TerraceDepth - 11),
                new(outer - 3.5f, -70), // far below the smog
            ]
        );
    }

    private void AddChart()
    {
        Span<Vector3> line = stackalloc Vector3[Quarters.Length];
        for (var i = 0; i < Quarters.Length; i++)
        {
            var (degrees, coins) = Quarters[i];
            var place = Around(degrees * MathF.PI / 180, StackRadius, TerraceDepth);
            AddPlinth(place);
            var top = AddStack(place + Vector3.UnitY * 0.5f, coins);
            line[i] = top + Vector3.UnitY * LineRise;
            if (i == BadQuarter)
            {
                AddLoss(place, top);
            }
        }

        // it only ever goes up
        line[BadQuarter] = (line[BadQuarter - 1] + line[BadQuarter + 1]) / 2;
        for (var i = 1; i < line.Length; i++)
        {
            AddRibbon(line[i - 1], line[i], LineWidth);
        }

        AddArrow(line[^2], line[^1]);
    }

    private void AddPlinth(Vector3 place) =>
        _black.Revolve(
            place,
            [
                new(0, 0.5f),
                new(CoinRadius + 0.30f, 0.5f),
                new(CoinRadius + 0.36f, 0.44f),
                new(CoinRadius + 0.36f, 0),
            ],
            CoinSteps
        );

    /// <summary>A stack of coins, none of them exactly above the one below.</summary>
    /// <returns>The middle of its top.</returns>
    private Vector3 AddStack(Vector3 place, int coins)
    {
        const float rim = 0.17f;
        const float bevel = 0.035f;
        ReadOnlySpan<Vector2> profile =
        [
            new(0, CoinHeight - 0.05f),
            new(CoinRadius - rim - bevel, CoinHeight - 0.05f),
            new(CoinRadius - rim, CoinHeight),
            new(CoinRadius - bevel, CoinHeight),
            new(CoinRadius, CoinHeight - bevel),
            new(CoinRadius, bevel),
            new(CoinRadius - bevel, 0),
        ];
        for (var i = 0; i < coins; i++)
        {
            var angle = _random.NextSingle() * MathF.Tau;
            var shift = new Vector3(MathF.Cos(angle), 0, MathF.Sin(angle)) * 0.07f;
            _coins.Revolve(place + shift, profile, CoinSteps);
            place += Vector3.UnitY * CoinHeight;
        }

        return place;
    }

    /// <summary>A small red arrow above the quarter that nobody talks about.</summary>
    private void AddLoss(Vector3 place, Vector3 top)
    {
        var start = top + Vector3.UnitY * 3.5f;
        var end = new Vector3(place.X, top.Y + 1.7f, place.Z);
        AddRibbon(start, end, LineWidth * 0.8f, _loss);
        AddArrow(start, end, ArrowSize * 0.7f, _loss);
    }

    private void AddRibbon(Vector3 from, Vector3 to, float width, MeshBuilder? mesh = null)
    {
        var aside = Aside(from, to) * width / 2;
        AddLit(mesh ?? _gain, [from - aside, to - aside, to + aside, from + aside]);
    }

    private void AddArrow(
        Vector3 from,
        Vector3 to,
        float size = ArrowSize,
        MeshBuilder? mesh = null
    )
    {
        var ahead = Vector3.Normalize(to - from) * size * 1.5f;
        var aside = Aside(from, to) * size;
        AddLit(mesh ?? _gain, [to - aside, to + ahead, to + aside]);
    }

    // the chart faces the camera, which is in front of the roof
    private static Vector3 Aside(Vector3 from, Vector3 to) =>
        Vector3.Normalize(Vector3.Cross(to - from, Vector3.UnitZ));

    private static void AddLit(MeshBuilder mesh, ReadOnlySpan<Vector3> corners)
    {
        var first = 0u;
        for (var i = 0; i < corners.Length; i++)
        {
            var added = mesh.Add(
                new Vertex(corners[i], Vector3.UnitZ, Vector4.UnitW, Vector2.UnitX)
            );
            first = i == 0 ? added : first;
        }

        for (var i = 2u; i < corners.Length; i++)
        {
            mesh.Triangle(first, first + i - 1, first + i);
        }
    }

    /// <summary>An even ring of light on a level surface.</summary>
    private void AddLight(float inner, float outer, float height)
    {
        for (var i = 0; i < Steps; i++)
        {
            var (from, to) = (i * MathF.Tau / Steps, (i + 1) * MathF.Tau / Steps);
            var level = height + LightHeight;
            AddLit(
                _lamps,
                [
                    Around(from, inner, level),
                    Around(from, outer, level),
                    Around(to, outer, level),
                    Around(to, inner, level),
                ]
            );
        }
    }

    private static void Turn(MeshBuilder mesh, ReadOnlySpan<Vector2> line) =>
        mesh.Revolve(Middle, line, Steps);

    private static Vector3 Around(float angle, float radius, float height)
    {
        var (sin, cos) = MathF.SinCos(angle);
        return Middle + new Vector3(sin * radius, height, cos * radius);
    }

    private static MaterialData Metal(Vector3 color, float roughness) =>
        new() { BaseColor = new Vector4(color, 1), Roughness = roughness };

    private static MaterialData Light(Vector3 color) =>
        new() { Surface = SurfaceKind.Glow, BaseColor = new Vector4(color, 0) };
}
