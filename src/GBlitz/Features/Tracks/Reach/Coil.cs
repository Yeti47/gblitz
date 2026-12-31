using System.Numerics;
using GBlitz.CrossCutting.Models;
using GBlitz.Simulation.Tracks;

namespace GBlitz.Features.Tracks.Reach;

/// <summary>
/// What makes the coil a magnet: copper windings on the back of its road, and claws of dark metal all around, which hold it
/// up. They keep clear of the road wherever it leads in or out.
/// </summary>
internal sealed class Coil
{
    private const int Claws = 12;
    private const float ClawRadius = 3.6f;
    private const float FootDistance = 158; // from the axis
    private const float WaistDistance = 130; // right behind the road's back, which is at 111 m
    private const float ClawHeight = 205; // the tips are above the highest turn
    private const float Room = 19; // from a claw's middle to the middle of any road
    private const float WindingRadius = 0.95f;
    private const float WindingStep = 5; // metres
    private static readonly float[] Windings = [-11, -5.5f, 0, 5.5f, 11]; // across the road
    private static readonly float[] Belts = [78, 144]; // altitudes of the rings that connect the claws

    private readonly Track _track;
    private readonly Vector3[] _road;
    private readonly MeshBuilder _metal = new();
    private readonly MeshBuilder _copper = new();
    private readonly MeshBuilder _light = new();

    /// <summary>Finds the coil's axis.</summary>
    /// <param name="track">The track.</param>
    public Coil(Track track)
    {
        const float settled = 60; // metres, until the road lies fully against the coil
        _track = track;
        var frame = track.FrameAt(StormglassReach.CoilStart + settled);
        var inward = Vector3.Normalize(frame.Up with { Y = 0 });
        var axis = frame.Position + inward * StormglassReach.CoilRadius;
        Axis = new Vector2(axis.X, axis.Z);
        _road = Enumerable
            .Range(0, (int)((StormglassReach.LoopEnd - StormglassReach.CoilStart + 600) / 4))
            .Select(i => track.FrameAt(StormglassReach.CoilStart - 400 + i * 4).Position)
            .ToArray();
    }

    /// <summary>Its axis, seen from above.</summary>
    public Vector2 Axis { get; }

    /// <summary>Generates it.</summary>
    /// <param name="field">The ground that it stands on.</param>
    /// <returns>Its parts, in world space.</returns>
    public IEnumerable<MeshData> Build(ReachField field)
    {
        AddWindings();
        var stands = new bool[Claws];
        for (var i = 0; i < Claws; i++)
        {
            var turn = i * MathF.Tau / Claws;
            stands[i] = Enumerable.Range(0, 60).All(step => IsFree(ClawAt(turn, step / 59f, 0)));
            if (stands[i])
            {
                AddClaw(turn, field.HeightAt(Flat(ClawAt(turn, 0, 0))));
            }
        }

        for (var i = 0; i < Claws; i++)
        {
            if (stands[i] && stands[(i + 1) % Claws])
            {
                AddBelts(i * MathF.Tau / Claws);
            }
        }

        var metal = MaterialData.Load("metal");
        return
        [
            _metal.Build("Claws", metal with { BaseColor = new Vector4(0.80f, 0.76f, 0.95f, 1) }),
            _copper.Build(
                "Windings",
                metal with
                {
                    BaseColor = new Vector4(4.2f, 1.75f, 0.85f, 1),
                    Roughness = 0.8f,
                }
            ),
            _light.Build("Coil lights", ReachMaterials.Glowing(ReachMaterials.Magnetism)),
        ];
    }

    private void AddWindings()
    {
        const float early = 70; // the copper begins and ends in the bends around the coil
        var (start, end) = (StormglassReach.CoilStart - early, StormglassReach.CoilEnd + early);
        foreach (var lateral in Windings)
        {
            Tube.Add(
                _copper,
                (int)((end - start) / WindingStep),
                6,
                share =>
                {
                    var place = _track.FrameAt(float.Lerp(start, end, share)).At(lateral);
                    return place.Position - place.Up * (Track.Thickness + WindingRadius * 0.8f);
                },
                _ => WindingRadius
            );
        }
    }

    private void AddClaw(float turn, float ground)
    {
        Tube.Add(_metal, 26, 7, share => ClawAt(turn, share, ground), Thickness);
        foreach (var belt in (float[])[24, .. Belts, 186])
        {
            // a collar of light
            var share = belt / ClawHeight;
            Tube.Add(
                _light,
                1,
                7,
                part => ClawAt(turn, share + (part - 0.5f) * 0.012f, ground),
                _ => Thickness(share) * 1.06f
            );
        }

        static float Thickness(float share) => ClawRadius * (1.25f - 1.2f * share * share);
    }

    /// <summary>Leans towards the coil, stands behind it, and bends in above it.</summary>
    private Vector3 ClawAt(float turn, float share, float ground)
    {
        var lean = MathF.Pow(1 - MathF.Min(1, share / 0.45f), 2);
        var tip = MathF.Pow(MathF.Max(0, share - 0.78f) / 0.22f, 2);
        var distance = WaistDistance + (FootDistance - WaistDistance) * lean - 26 * tip;
        var (sin, cos) = MathF.SinCos(turn);
        var height = float.Lerp(ground - 3, ClawHeight, share);
        return new Vector3(Axis.X + sin * distance, height, Axis.Y + cos * distance);
    }

    private void AddBelts(float turn)
    {
        const int joints = 8;
        const float step = MathF.Tau / Claws;
        foreach (var belt in Belts)
        {
            if (Enumerable.Range(0, joints + 1).All(i => IsFree(At((float)i / joints))))
            {
                Tube.Add(_metal, joints, 6, At, _ => 1.5f);
            }

            Vector3 At(float share)
            {
                var (sin, cos) = MathF.SinCos(turn + share * step);
                return new Vector3(
                    Axis.X + sin * WaistDistance,
                    belt,
                    Axis.Y + cos * WaistDistance
                );
            }
        }
    }

    private bool IsFree(Vector3 place) =>
        _road.All(road => Vector3.DistanceSquared(road, place) > Room * Room);

    private static Vector2 Flat(Vector3 place) => new(place.X, place.Z);
}
