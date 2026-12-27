namespace GBlitz.CrossCutting.Platform;

/// <summary>What the player is holding down, and what they pressed since the last frame.</summary>
/// <param name="Steer">-1 is full left, 1 is full right.</param>
/// <param name="Throttle">0 to 1.</param>
/// <param name="Brake">0 to 1.</param>
/// <param name="LeftTrigger">The left shoulder trigger is held.</param>
/// <param name="RightTrigger">The right shoulder trigger is held.</param>
/// <param name="Pitch">-1 pushes the nose down, 1 pulls it up.</param>
/// <param name="Turbo">The turbo button is held.</param>
/// <param name="CameraStep">-1 to move the camera closer, 1 to move it away, 0 to leave it.</param>
/// <param name="CycleCamera">The key for the next camera distance was pressed.</param>
/// <param name="CameraTilt">-1 for a flatter view, 1 for a steeper one, 0 to leave it.</param>
/// <param name="CycleCameraTilt">The key for the next camera angle was pressed.</param>
/// <param name="Restart">Restart was pressed.</param>
/// <param name="ToggleMusic">The music key was pressed.</param>
/// <param name="Leave">Escape or Start was pressed, to leave the race.</param>
/// <param name="Quit">The window was closed.</param>
public readonly record struct PilotInput(
    float Steer,
    float Throttle,
    float Brake,
    bool LeftTrigger,
    bool RightTrigger,
    float Pitch,
    bool Turbo,
    int CameraStep,
    bool CycleCamera,
    int CameraTilt,
    bool CycleCameraTilt,
    bool Restart,
    bool ToggleMusic,
    bool Leave,
    bool Quit
);

/// <summary>Reads the controls for flying a glider.</summary>
public interface IPilotInputReader
{
    /// <summary>A gamepad is connected.</summary>
    bool HasGamepad { get; }

    /// <summary>Handles all pending window events. Call once per frame.</summary>
    /// <returns>The current state of the controls.</returns>
    PilotInput Read();
}
