using System.Numerics;
using GBlitz.CrossCutting.Models;

namespace GBlitz.Features.Factions.Talons;

/// <summary>
/// The round platform: a pit for the crest in the middle, a floor of stone feathers that spread from there, and a raised
/// rim around it.
/// </summary>
internal sealed class TalonPlatform
{
    /// <summary>How far below the floor the crest lies.</summary>
    public const float CrestDepth = 0.45f;

    private const int Steps = 180; // faces of a full circle
    private const float StoneTile = 4.5f;
    private const float MetalTile = 4;
    private const float LightHeight = 0.012f; // above the surface, or both would flicker

    // the pit has one step, and the crest at the bottom; the light rings of the gliders end just outside
    private const float PitRadius = 5.12f;
    private const float StepDepth = 0.13f;
    private const float CrestRadius = 4.78f; // slightly more than in assets/factions/build.py
    private const float ShineHeight = 1.5f; // of the light that rises out of the pit

    // the feathers: each half is a slab of its own
    private const int Feathers = 36; // in each ring
    private const int CurveSteps = 9;
    private const float Seam = 0.013f; // half the space between two slabs
    private const float Bevel = 0.03f;
    private const float BevelDepth = 0.02f;
    private const float Roundness = 1.8f; // of their ends

    private const int Plates = 36; // of the rim
    private const float PlateGap = 0.006f; // radians

    // where one ring of feathers ends and the next begins, and how far the ends of the feathers reach beyond that
    private static readonly (float Radius, float Reach)[] Rings =
    [
        (5.50f, 0),
        (6.75f, 0.62f),
        (8.40f, 0.80f),
        (10.50f, 0.98f),
        (14.40f, 0),
    ];

    private readonly MeshBuilder _light = new(StoneTile);
    private readonly MeshBuilder _dark = new(StoneTile);
    private readonly MeshBuilder _metal = new(MetalTile);
    private readonly MeshBuilder _brass = new(MetalTile);
    private readonly MeshBuilder _lines = new();
    private readonly MeshBuilder _shine = new();
    private readonly Random _random = new(4);

    /// <summary>Builds it.</summary>
    /// <returns>Its parts.</returns>
    public IEnumerable<MeshData> Build()
    {
        AddPit();
        AddFloor();
        AddRim();
        var stone = MaterialData.Load("stone") with { Roughness = 0.8f }; // polished
        return
        [
            _light.Build("Light stone", Tint(stone, 2.35f)),
            _dark.Build("Dark stone", Tint(stone, 1.95f)),
            _metal.Build(
                "Metal",
                MaterialData.Load("metal") with
                {
                    BaseColor = new Vector4(1.35f, 1.12f, 1.12f, 1),
                }
            ),
            _brass.Build(
                "Brass",
                new MaterialData
                {
                    BaseColor = new Vector4(0.80f, 0.46f, 0.16f, 1),
                    Roughness = 0.38f,
                }
            ),
            _lines.Build("Lines", Light(new Vector3(2.6f, 1.55f, 0.55f))),
            _shine.Build("Shine", Light(new Vector3(0.24f, 0.12f, 0.03f))),
        ];
    }

    private void AddPit()
    {
        const float bottom = -CrestDepth - 0.05f;
        Turn(_metal, [new(CrestRadius, bottom), new(CrestRadius, -StepDepth)]);
        Turn(_dark, [new(CrestRadius, -StepDepth), new(PitRadius, -StepDepth)]);
        Turn(
            _metal,
            [new(PitRadius, -StepDepth), new(PitRadius, -0.02f), new(PitRadius + 0.02f, 0)]
        );
        Turn(_brass, [new(PitRadius + 0.02f, 0), new(PitRadius + 0.10f, 0)]);
        Turn(_metal, [new(PitRadius + 0.10f, 0), new(Rings[0].Radius, 0)]);
        AddLight(CrestRadius + 0.10f, CrestRadius + 0.16f, -StepDepth);
        for (var i = 0; i <= Steps; i++)
        {
            var place = Around(i * MathF.Tau / Steps, CrestRadius - 0.06f); // clear of the wall
            var first = Add(bottom, 0);
            Add(ShineHeight, 1);
            if (i < Steps)
            {
                _shine.Triangle(first, first + 1, first + 3);
                _shine.Triangle(first, first + 3, first + 2);
            }

            // an X of 0 makes it soft at the outline
            uint Add(float height, float fade) =>
                _shine.Add(
                    new Vertex(
                        place + Vector3.UnitY * height,
                        Vector3.UnitY,
                        Vector4.UnitW,
                        new Vector2(0, fade)
                    )
                );
        }
    }

    private void AddFloor()
    {
        // seen through the seams
        Turn(_brass, [new(Rings[0].Radius, -BevelDepth), new(Rings[^1].Radius, -BevelDepth)]);
        for (var ring = 1; ring < Rings.Length; ring++)
        {
            for (var i = 0; i < Feathers; i++)
            {
                AddSlab(ring, i, -1, 0);
                AddSlab(ring, i, 0, 1);
            }
        }
    }

    /// <summary>Half a feather.</summary>
    /// <param name="ring">Its ring, from 1.</param>
    /// <param name="index">Which feather.</param>
    /// <param name="from">Where it begins across the feather, from -1 to 1.</param>
    /// <param name="to">Where it ends.</param>
    private void AddSlab(int ring, int index, float from, float to)
    {
        const float half = MathF.PI / Feathers;
        var center = CenterOf(ring, index);
        var right = new Vector3(MathF.Cos(center), 0, -MathF.Sin(center));
        var outward = new Vector3(MathF.Sin(center), 0, MathF.Cos(center));
        // the grain follows the feather, and is different on each
        var shift = new Vector2(_random.NextSingle(), _random.NextSingle());
        var mesh = _random.NextSingle() < 0.5f ? _light : _dark;

        Span<uint> inner = stackalloc uint[CurveSteps + 1];
        Span<uint> outer = stackalloc uint[CurveSteps + 1];
        for (var i = 0; i <= CurveSteps; i++)
        {
            var share = (float)i / CurveSteps;
            inner[i] = Add(Corner(share, false, Seam + Bevel, 0), Vector3.UnitY);
            outer[i] = Add(Corner(share, true, Seam + Bevel, 0), Vector3.UnitY);
            if (i > 0)
            {
                mesh.Triangle(inner[i - 1], outer[i - 1], outer[i]);
                mesh.Triangle(inner[i - 1], outer[i], inner[i]);
                AddEdge((i - 1f) / CurveSteps, false, share, false);
                AddEdge((i - 1f) / CurveSteps, true, share, true);
            }
        }

        AddEdge(0, false, 0, true);
        AddEdge(1, false, 1, true);

        // the slope from the surface into the seam
        void AddEdge(float share1, bool isOuter1, float share2, bool isOuter2)
        {
            var (a, b) = (
                Corner(share1, isOuter1, Seam + Bevel, 0),
                Corner(share2, isOuter2, Seam + Bevel, 0)
            );
            var (c, d) = (
                Corner(share2, isOuter2, Seam, -BevelDepth),
                Corner(share1, isOuter1, Seam, -BevelDepth)
            );
            var normal = Vector3.Normalize(Vector3.Cross(c - a, d - b));
            normal = normal.Y < 0 ? -normal : normal;
            var isTurned = Vector3.Dot(Vector3.Cross(b - a, c - a), normal) < 0;
            var first = Add(a, normal);
            Add(b, normal);
            Add(c, normal);
            Add(d, normal);
            var (second, last) = isTurned ? (first + 3, first + 1) : (first + 1, first + 3);
            mesh.Triangle(first, second, first + 2);
            mesh.Triangle(first, first + 2, last);
        }

        // a place on the outline, moved inwards
        Vector3 Corner(float share, bool isOuter, float inset, float height)
        {
            var angle = center + float.Lerp(from, to, share) * half;
            var radius = isOuter ? EndOf(ring, angle) - inset : EndOf(ring - 1, angle) + inset;
            var aside = (1 - 2 * share) * inset / radius;
            return Around(angle + aside, radius) + Vector3.UnitY * height;
        }

        uint Add(Vector3 place, Vector3 normal)
        {
            var local = place - TalonAerie.Middle;
            var uv = new Vector2(Vector3.Dot(local, right), Vector3.Dot(local, outward));
            return mesh.Add(
                new Vertex(place, normal, new Vector4(right, 1), uv / StoneTile + shift)
            );
        }
    }

    // each ring is turned by half a feather, so that the ends lie between those of the next one
    private static float CenterOf(int ring, int index) =>
        (index + (ring % 2 == 0 ? 0.5f : 0)) * MathF.Tau / Feathers;

    /// <summary>Radius at which the feathers of a ring end.</summary>
    private static float EndOf(int ring, float angle)
    {
        var place = angle / MathF.Tau * Feathers - (ring % 2 == 0 ? 0.5f : 0);
        var across = MathF.Abs(place - MathF.Round(place)) * 2; // 0 in the middle of a feather
        return Rings[ring].Radius + Rings[ring].Reach * (1 - MathF.Pow(across, Roundness));
    }

    /// <summary>A line of light, a kerb with plates and lamps, and a stepped hull below.</summary>
    private void AddRim()
    {
        var edge = Rings[^1].Radius;
        Turn(
            _brass,
            [new(edge, -BevelDepth), new(edge, 0), new(edge + 0.10f, 0), new(edge + 0.10f, -0.09f)]
        );
        Turn(_metal, [new(edge + 0.10f, -0.09f), new(edge + 0.28f, -0.09f)]);
        AddLight(edge + 0.15f, edge + 0.23f, -0.09f);
        Turn(
            _metal,
            [
                new(edge + 0.28f, -0.09f),
                new(edge + 0.28f, 0.03f),
                new(edge + 0.52f, 0.27f),
                new(edge + 1.80f, 0.27f),
                new(edge + 2.00f, 0.12f),
            ]
        );
        Turn(
            _brass,
            [
                new(edge + 2.00f, 0.12f),
                new(edge + 2.05f, 0.07f),
                new(edge + 2.05f, -0.03f),
                new(edge + 1.98f, -0.08f),
            ]
        );
        Turn(
            _metal,
            [
                new(edge + 1.98f, -0.08f),
                new(edge + 1.78f, -0.16f),
                new(edge + 1.78f, -0.52f),
                new(edge + 2.15f, -0.66f),
                new(edge + 2.15f, -1.10f),
                new(edge + 1.70f, -1.35f),
                new(edge + 0.60f, -1.50f),
                new(edge + 0.20f, -2.40f),
                new(9, -4.2f),
                new(4, -6),
            ]
        );
        for (var i = 0; i < Plates; i++)
        {
            const float width = MathF.Tau / Plates;
            AddPlate(i * width + PlateGap, (i + 1) * width - PlateGap);
            var turn =
                Matrix4x4.CreateRotationY(i * width)
                * Matrix4x4.CreateTranslation(TalonAerie.Middle);
            // a clamp across the gap, with a lamp in it
            var (low, high) = (edge + 0.60f, edge + 1.02f);
            _brass.Box(new(-0.065f, 0.26f, low), new(0.065f, 0.345f, high), turn);
            AddLamp(turn, low + 0.08f, 0.349f);
        }
    }

    /// <summary>A plate on the kerb, with slanted edges.</summary>
    private void AddPlate(float from, float to)
    {
        var edge = Rings[^1].Radius;
        ReadOnlySpan<Vector2> line =
        [
            new(edge + 0.58f, 0.27f),
            new(edge + 0.62f, 0.31f),
            new(edge + 1.72f, 0.31f),
            new(edge + 1.76f, 0.27f),
        ];
        _metal.Revolve(TalonAerie.Middle, line, Steps, from, to);
        foreach (var (angle, side) in (ReadOnlySpan<(float, float)>)[(from, -1), (to, 1)])
        {
            var outward = new Vector3(MathF.Cos(angle), 0, -MathF.Sin(angle)) * side;
            _metal.Quad(
                Around(angle, line[0].X) + Vector3.UnitY * line[0].Y,
                Around(angle, line[1].X) + Vector3.UnitY * line[1].Y,
                Around(angle, line[2].X) + Vector3.UnitY * line[2].Y,
                Around(angle, line[3].X) + Vector3.UnitY * line[3].Y,
                outward
            );
        }
    }

    private void AddLamp(in Matrix4x4 turn, float radius, float height)
    {
        Span<Vector3> corners =
        [
            new(-0.035f, height, radius),
            new(-0.035f, height, radius + 0.26f),
            new(0.035f, height, radius + 0.26f),
            new(0.035f, height, radius),
        ];
        var first = 0u;
        for (var i = 0; i < corners.Length; i++)
        {
            var place = Vector3.Transform(corners[i], turn);
            var added = _lines.Add(new Vertex(place, Vector3.UnitY, Vector4.UnitW, Vector2.UnitX));
            first = i == 0 ? added : first;
        }

        _lines.Triangle(first, first + 1, first + 2);
        _lines.Triangle(first, first + 2, first + 3);
    }

    /// <summary>An even ring of light on a level surface.</summary>
    private void AddLight(float inner, float outer, float height)
    {
        for (var i = 0; i <= Steps; i++)
        {
            var angle = i * MathF.Tau / Steps;
            var up = Vector3.UnitY * (height + LightHeight);
            var first = Add(Around(angle, inner) + up);
            Add(Around(angle, outer) + up);
            if (i < Steps)
            {
                _lines.Triangle(first, first + 1, first + 3);
                _lines.Triangle(first, first + 3, first + 2);
            }
        }

        uint Add(Vector3 place) =>
            _lines.Add(new Vertex(place, Vector3.UnitY, Vector4.UnitW, Vector2.UnitX));
    }

    private static void Turn(MeshBuilder mesh, ReadOnlySpan<Vector2> line) =>
        mesh.Revolve(TalonAerie.Middle, line, Steps);

    private static Vector3 Around(float angle, float radius)
    {
        var (sin, cos) = MathF.SinCos(angle);
        return TalonAerie.Middle + new Vector3(sin, 0, cos) * radius;
    }

    private static MaterialData Tint(MaterialData material, float brightness) =>
        material with
        {
            BaseColor = new Vector4(brightness, brightness, brightness, 1),
        };

    private static MaterialData Light(Vector3 color) =>
        new() { Surface = SurfaceKind.Glow, BaseColor = new Vector4(color, 0) };
}
