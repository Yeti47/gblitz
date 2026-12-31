using System.Numerics;
using GBlitz.CrossCutting.Models;
using GBlitz.CrossCutting.Rendering;
using GBlitz.Simulation.Tracks;

namespace GBlitz.Features.Tracks.Reach;

/// <summary>Everything that moves on Stormglass Reach: the grass, and the lightning.</summary>
internal sealed class ReachLifeDesign : ICreatureDesign
{
    private readonly LightningDesign _lightning = new();

    /// <inheritdoc />
    public IReadOnlyList<CreaturePart> LoadParts() =>
        [.. GrassDesign.LoadParts(), .. _lightning.LoadParts()];

    /// <inheritdoc />
    public ICreature Create(Track track) =>
        new Life(new ReachWorld(track).CreateGrass(), _lightning.Create(track));

    private sealed class Life(Grass grass, ICreature lightning) : ICreature
    {
        public void Advance(float distance, float seconds, float clock) =>
            lightning.Advance(distance, seconds, clock);

        public void ShowTo(in Camera camera) => grass.ShowTo(camera);

        public void Write(Span<Matrix4x4> transforms)
        {
            grass.Write(transforms[..GrassDesign.Copies]);
            lightning.Write(transforms[GrassDesign.Copies..]);
        }
    }
}
