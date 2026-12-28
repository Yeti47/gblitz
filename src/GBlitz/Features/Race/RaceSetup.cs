using GBlitz.Features.Gliders;
using GBlitz.Features.Tracks;

namespace GBlitz.Features.Race;

/// <summary>What a race is made of.</summary>
/// <param name="Glider">The glider that takes part.</param>
/// <param name="Track">Where it takes place.</param>
internal sealed record RaceSetup(GliderSetup Glider, TrackDesign Track);
