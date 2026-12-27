using System.Numerics;
using GBlitz.Simulation.Gliders;

namespace GBlitz.Features.Gliders;

/// <summary>A glider the player can choose.</summary>
/// <param name="Name">What it is called.</param>
/// <param name="Model">Its model, below the asset folder.</param>
/// <param name="Stats">What it is good at, before any tuning.</param>
/// <param name="JetColor">Colour of the flames behind its jets. Above 1 it glows.</param>
public sealed record GliderDesign(string Name, string Model, GliderStats Stats, Vector3 JetColor);
