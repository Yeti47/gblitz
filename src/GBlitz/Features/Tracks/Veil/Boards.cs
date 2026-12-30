using System.Numerics;
using GBlitz.CrossCutting.Models;

namespace GBlitz.Features.Tracks.Veil;

/// <summary>Flat things with a picture: screens, neon signs, and murals.</summary>
internal sealed class Boards
{
    private readonly MeshBuilder _screens = new();
    private readonly MeshBuilder _signs = new();
    private readonly MeshBuilder _murals = new();
    private int _screenCount;
    private int _signCount;

    /// <summary>A screen that shows one ad after another.</summary>
    public void AddScreen(Vector3 center, Vector3 front, Vector2 size) =>
        // every screen begins with another ad
        Add(
            _screens,
            center,
            front,
            size,
            Vector2.Zero,
            Vector2.One,
            _screenCount++ % VeilMaterials.Ads + 0.01f
        );

    /// <summary>A screen that shows the race.</summary>
    public void AddLiveScreen(Vector3 center, Vector3 front, Vector2 size) =>
        Add(
            _screens,
            center,
            front,
            size,
            Vector2.Zero,
            Vector2.One,
            -(_screenCount++ % VeilMaterials.Ads) - 0.5f
        );

    /// <summary>An upright neon sign, one of <see cref="VeilMaterials.Signs"/> in turn.</summary>
    public void AddSign(Vector3 center, Vector3 front, float height)
    {
        // a step that has no factor in common with their number, so that neighbours differ
        var sign = _signCount++ * 3 % VeilMaterials.Signs;
        Add(
            _signs,
            center,
            front,
            new Vector2(height / 4, height),
            new Vector2((float)sign / VeilMaterials.Signs, 0),
            new Vector2((sign + 1f) / VeilMaterials.Signs, 1),
            1
        );
    }

    /// <summary>The crane, painted in UV paint.</summary>
    public void AddMural(Vector3 center, Vector3 front, float size) =>
        Add(_murals, center, front, new Vector2(size), Vector2.Zero, Vector2.One, 1);

    public IEnumerable<MeshData> Build() =>
        [
            _screens.Build("Screens", VeilMaterials.Screens()),
            _signs.Build("NeonSigns", VeilMaterials.NeonSigns()),
            _murals.Build("Murals", VeilMaterials.Mural()),
        ];

    private static void Add(
        MeshBuilder mesh,
        Vector3 center,
        Vector3 front,
        Vector2 size,
        Vector2 from,
        Vector2 to,
        float tag
    )
    {
        var normal = Vector3.Normalize(front);
        var right = Vector3.Normalize(Vector3.Cross(Vector3.UnitY, normal));
        var up = Vector3.Cross(normal, right);
        var (x, y) = (right * (size.X / 2), up * (size.Y / 2));
        var tangent = new Vector4(tag, 0, 0, 1);
        var first = mesh.Add(new Vertex(center - x + y, normal, tangent, from));
        mesh.Add(new Vertex(center - x - y, normal, tangent, new Vector2(from.X, to.Y)));
        mesh.Add(new Vertex(center + x - y, normal, tangent, to));
        mesh.Add(new Vertex(center + x + y, normal, tangent, new Vector2(to.X, from.Y)));
        mesh.Triangle(first, first + 1, first + 2);
        mesh.Triangle(first, first + 2, first + 3);
    }
}
