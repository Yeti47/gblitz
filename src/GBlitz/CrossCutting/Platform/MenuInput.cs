namespace GBlitz.CrossCutting.Platform;

/// <summary>What the player pressed in a menu since the last frame.</summary>
/// <param name="Horizontal">-1 for left, 1 for right.</param>
/// <param name="Vertical">-1 for up, 1 for down.</param>
/// <param name="Confirm">Enter, Space, or A.</param>
/// <param name="Back">Backspace or B.</param>
/// <param name="Escape">Escape, which also leaves where there is nothing to go back to.</param>
/// <param name="Reset">R or Y.</param>
/// <param name="ToggleMusic">The music key.</param>
/// <param name="Quit">The window was closed.</param>
public readonly record struct MenuInput(
    int Horizontal = 0,
    int Vertical = 0,
    bool Confirm = false,
    bool Back = false,
    bool Escape = false,
    bool Reset = false,
    bool ToggleMusic = false,
    bool Quit = false
);

/// <summary>Reads the controls for menus.</summary>
public interface IMenuInputReader
{
    /// <summary>A gamepad is connected.</summary>
    bool HasGamepad { get; }

    /// <summary>Handles all pending window events. Call once per frame.</summary>
    /// <returns>What was pressed since the last call.</returns>
    MenuInput Read();
}
