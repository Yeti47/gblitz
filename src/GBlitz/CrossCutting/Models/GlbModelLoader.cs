using System.Numerics;
using Microsoft.Extensions.DependencyInjection;
using SharpGLTF.Schema2;

namespace GBlitz.CrossCutting.Models;

/// <summary>Loads 3D models from disk.</summary>
public interface IModelLoader
{
    /// <summary>Loads a model.</summary>
    /// <param name="path">Path below the game's asset folder, e.g. <c>gliders/glider_01.glb</c>.</param>
    /// <returns>The model.</returns>
    ModelData Load(string path);
}

/// <summary>Loads binary glTF files.</summary>
public sealed class GlbModelLoader : IModelLoader
{
    private const string SocketPrefix = "Socket_";

    /// <inheritdoc />
    public ModelData Load(string path)
    {
        var root = ModelRoot.Load(Path.Combine(AppContext.BaseDirectory, "Assets", path));
        var materials = root.LogicalMaterials.ToDictionary(material => material, ReadMaterial);
        var meshes = root
            .LogicalNodes.Where(node => node.Mesh is not null)
            .SelectMany(node =>
                node.Mesh.Primitives.Select(part => ReadMesh(node, part, materials))
            )
            .ToList();
        var sockets = root
            .LogicalNodes.Where(node =>
                node.Name?.StartsWith(SocketPrefix, StringComparison.Ordinal) is true
            )
            .ToDictionary(node => node.Name[SocketPrefix.Length..], node => node.WorldMatrix);
        return new ModelData(meshes, sockets);
    }

    private static MeshData ReadMesh(
        Node node,
        MeshPrimitive part,
        IReadOnlyDictionary<Material, MaterialData> materials
    )
    {
        var positions = Attribute(node, part, "POSITION").AsVector3Array();
        var normals = Attribute(node, part, "NORMAL").AsVector3Array();
        var tangents = Attribute(node, part, "TANGENT").AsVector4Array();
        var uvs = Attribute(node, part, "TEXCOORD_0").AsVector2Array();
        var world = node.WorldMatrix;
        var vertices = new Vertex[positions.Count];
        for (var i = 0; i < vertices.Length; i++)
        {
            var tangent = Vector3.TransformNormal(tangents[i].AsVector3(), world);
            vertices[i] = new Vertex(
                Vector3.Transform(positions[i], world),
                Vector3.Normalize(Vector3.TransformNormal(normals[i], world)),
                new Vector4(Vector3.Normalize(tangent), tangents[i].W),
                uvs[i]
            );
        }

        var material = part.Material is null ? new MaterialData() : materials[part.Material];
        return new MeshData(node.Name, vertices, [.. part.GetIndices()], material);
    }

    private static Accessor Attribute(Node node, MeshPrimitive part, string name) =>
        part.GetVertexAccessor(name)
        ?? throw new InvalidDataException(
            $"Mesh '{node.Name}' has no {name} data. Export it with normals, tangents and UVs."
        );

    private static MaterialData ReadMaterial(Material material)
    {
        var baseColor = material.FindChannel("BaseColor");
        var metallicRoughness = material.FindChannel("MetallicRoughness");
        var emissive = material.FindChannel("Emissive");
        return new MaterialData
        {
            BaseColor = baseColor?.Color ?? Vector4.One,
            Metallic = metallicRoughness?.GetFactor("MetallicFactor") ?? 1,
            Roughness = metallicRoughness?.GetFactor("RoughnessFactor") ?? 1,
            Emissive = emissive?.Color.AsVector3() ?? Vector3.Zero,
            IsTransparent = material.Alpha == AlphaMode.BLEND,
            BaseColorImage = Image(baseColor),
            NormalImage = Image(material.FindChannel("Normal")),
            OrmImage = Image(metallicRoughness),
            EmissiveImage = Image(emissive),
        };
    }

    private static ReadOnlyMemory<byte> Image(MaterialChannel? channel) =>
        channel?.Texture?.PrimaryImage?.Content.Content ?? ReadOnlyMemory<byte>.Empty;
}

/// <summary>Loading 3D models.</summary>
public static class ModelsModule
{
    /// <summary>Registers the model loader.</summary>
    /// <param name="services">The service collection.</param>
    /// <returns>The service collection, for chaining.</returns>
    public static IServiceCollection AddModels(this IServiceCollection services) =>
        services.AddSingleton<IModelLoader, GlbModelLoader>();
}
