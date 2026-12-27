using System.Numerics;
using GBlitz.CrossCutting.Models;
using GBlitz.CrossCutting.Rendering;

namespace GBlitz.Features.Race;

/// <summary>
/// The bits a glider is made of while it teleports. Each one belongs to a place on its surface: it flies away when that
/// place dissolves, and comes back the same way.
/// </summary>
internal sealed class TeleportParticles
{
    /// <summary>Number of cyan particles.</summary>
    public const int CyanCount = 620;

    /// <summary>Number of white particles.</summary>
    public const int WhiteCount = 280;

    /// <summary>Number of particles: first the cyan ones, then the white ones.</summary>
    public const int Count = CyanCount + WhiteCount;

    // The glider is gone at this share of the absence. The rest is for the last particles.
    private const float SolidShare = 0.6f;
    private const float Life = 1 - SolidShare;

    // both match dissolve() in mesh.frag, so that the particles start where a block vanishes
    private const float Heat = 0.35f;
    private const float Length = 9;

    private const float Reach = 2.6f; // metres
    private const float Rise = 2.2f;
    private const float MinSize = 0.035f;
    private const float MaxSize = 0.10f;

    private readonly Particle[] _particles;

    /// <summary>Spreads the particles over the glider.</summary>
    /// <param name="glider">Its model.</param>
    public TeleportParticles(ModelData glider)
    {
        var random = new Random(17);
        _particles = [.. ScatterOver(glider, random).Select(place => Create(place, random))];
    }

    /// <summary>How much of the glider's surface is gone.</summary>
    /// <param name="absence">See <see cref="Simulation.Gliders.Teleport.Absence"/>.</param>
    /// <returns>0 to 1.</returns>
    public static float Dissolved(float absence) => MathF.Min(1, absence / SolidShare);

    /// <summary>Places the particles, all facing the camera.</summary>
    /// <param name="glider">The glider's model-to-world matrix.</param>
    /// <param name="absence">See <see cref="Simulation.Gliders.Teleport.Absence"/>.</param>
    /// <param name="camera">The viewpoint.</param>
    /// <param name="transforms">Room for all of them.</param>
    public void Write(
        in Matrix4x4 glider,
        float absence,
        in Camera camera,
        Span<Matrix4x4> transforms
    )
    {
        if (absence is <= 0 or >= 1)
        {
            transforms[..Count].Clear(); // scaled to nothing
            return;
        }

        var facing = Matrix4x4.CreateWorld(
            Vector3.Zero,
            Vector3.Normalize(camera.Target - camera.Position),
            camera.Up
        );
        for (var i = 0; i < Count; i++)
        {
            ref readonly var particle = ref _particles[i];
            var age = (absence - particle.Start) / Life;
            if (age is <= 0 or >= 1)
            {
                transforms[i] = default;
                continue;
            }

            // bursts away, then hangs in the air and shrinks
            var way = 1 - (1 - age) * (1 - age);
            var place =
                Vector3.Transform(particle.Home + particle.Drift * way, glider)
                + Vector3.UnitY * (Rise * age * age);
            var transform = Matrix4x4.CreateScale(particle.Size * MathF.Sqrt(1 - age)) * facing;
            transform.Translation = place;
            transforms[i] = transform;
        }
    }

    private static Particle Create(Vector3 home, Random random)
    {
        var order = float.Lerp(random.NextSingle(), Math.Clamp(0.5f - home.Z / Length, 0, 1), 0.5f);
        var scatter = new Vector3(Signed(), Signed(), Signed());
        var outwards = new Vector3(home.X, home.Y + 0.3f, 0) * 0.5f;
        return new Particle(
            home,
            (scatter * 0.6f + outwards) * (Reach * random.NextSingle()),
            (order + Heat) / (1 + Heat) * SolidShare,
            float.Lerp(MinSize, MaxSize, random.NextSingle() * random.NextSingle())
        );

        float Signed() => random.NextSingle() * 2 - 1;
    }

    /// <summary>Random places on the surface, evenly spread: large triangles get more of them.</summary>
    private static IEnumerable<Vector3> ScatterOver(ModelData model, Random random)
    {
        var triangles = new List<(Vector3 A, Vector3 B, Vector3 C)>();
        var areas = new List<float>(); // each including all before it
        var area = 0f;
        foreach (var mesh in model.Meshes)
        {
            for (var i = 0; i < mesh.Indices.Length; i += 3)
            {
                var (a, b, c) = (At(mesh, i), At(mesh, i + 1), At(mesh, i + 2));
                area += Vector3.Cross(b - a, c - a).Length() / 2;
                triangles.Add((a, b, c));
                areas.Add(area);
            }
        }

        for (var i = 0; i < Count; i++)
        {
            var found = areas.BinarySearch(random.NextSingle() * area);
            var (a, b, c) = triangles[Math.Min(found < 0 ? ~found : found, triangles.Count - 1)];
            var (u, v) = (random.NextSingle(), random.NextSingle());
            // the other half of the parallelogram is folded back onto the triangle
            (u, v) = u + v > 1 ? (1 - u, 1 - v) : (u, v);
            yield return a + (b - a) * u + (c - a) * v;
        }

        static Vector3 At(MeshData mesh, int index) => mesh.Vertices[mesh.Indices[index]].Position;
    }

    /// <param name="Home">Its place on the glider.</param>
    /// <param name="Drift">How far it flies, in the glider's space.</param>
    /// <param name="Start">The absence at which it leaves.</param>
    /// <param name="Size">Half its width.</param>
    private readonly record struct Particle(Vector3 Home, Vector3 Drift, float Start, float Size);
}
