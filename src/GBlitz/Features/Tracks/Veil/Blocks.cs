using GBlitz.CrossCutting.Models;

namespace GBlitz.Features.Tracks.Veil;

/// <summary>
/// Cuts a mesh that spans the whole city into one for every block of it, so that the blocks out of sight need not be
/// drawn.
/// </summary>
internal static class Blocks
{
    private const float Size = 500; // metres: a few hundred draws in all, and most of them behind the camera or far off

    public static IEnumerable<MeshData> Split(MeshData mesh)
    {
        var blocks = new Dictionary<(int, int), MeshBuilder>();
        var moved = new Dictionary<((int, int), uint), uint>();
        Span<uint> corners = stackalloc uint[3];
        for (var i = 0; i < mesh.Indices.Length; i += 3)
        {
            var middle =
                (
                    mesh.Vertices[mesh.Indices[i]].Position
                    + mesh.Vertices[mesh.Indices[i + 1]].Position
                    + mesh.Vertices[mesh.Indices[i + 2]].Position
                ) / 3;
            var key = ((int)MathF.Floor(middle.X / Size), (int)MathF.Floor(middle.Z / Size));
            if (!blocks.TryGetValue(key, out var block))
            {
                blocks[key] = block = new MeshBuilder();
            }

            for (var corner = 0; corner < 3; corner++)
            {
                var index = mesh.Indices[i + corner];
                if (!moved.TryGetValue((key, index), out var to))
                {
                    moved[(key, index)] = to = block.Add(mesh.Vertices[(int)index]);
                }

                corners[corner] = to;
            }

            block.Triangle(corners[0], corners[1], corners[2]);
        }

        return blocks.Values.Select(block => block.Build(mesh.Name, mesh.Material));
    }
}
