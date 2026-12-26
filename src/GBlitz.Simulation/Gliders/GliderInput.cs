namespace GBlitz.Simulation.Gliders;

/// <summary>What the pilot does during one step.</summary>
/// <param name="Steer">-1 is full left, 1 is full right.</param>
/// <param name="Throttle">0 to 1.</param>
/// <param name="Brake">0 to 1. In the air, pulls the nose up.</param>
/// <param name="LeftTrigger">Slides to the left. Together with the right trigger, controls the boost pads.</param>
/// <param name="RightTrigger">Slides to the right. Together with the left trigger, controls the boost pads.</param>
/// <param name="Pitch">Only in the air: -1 pushes the nose down, 1 pulls it up.</param>
/// <param name="Turbo">Fires the turbo when it goes from false to true.</param>
public readonly record struct GliderInput(
    float Steer = 0,
    float Throttle = 0,
    float Brake = 0,
    bool LeftTrigger = false,
    bool RightTrigger = false,
    float Pitch = 0,
    bool Turbo = false
)
{
    /// <summary>Both triggers: charges the pads on the ground, runs the hover-boosters in the air.</summary>
    public bool Pads => LeftTrigger && RightTrigger;

    /// <summary>-1 or 1 while a single trigger is held, otherwise 0.</summary>
    public int Slide =>
        LeftTrigger == RightTrigger ? 0
        : LeftTrigger ? -1
        : 1;
}
