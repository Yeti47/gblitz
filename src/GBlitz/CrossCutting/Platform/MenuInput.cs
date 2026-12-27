namespace GBlitz.CrossCutting.Platform;

/// <summary>What the player pressed in a menu since the last frame, and what they are holding.</summary>
/// <param name="Horizontal">-1 for left, 1 for right.</param>
/// <param name="Vertical">-1 for up, 1 for down.</param>
/// <param name="Confirm">Enter, Space, or A.</param>
/// <param name="Back">Backspace or B.</param>
/// <param name="Escape">Escape, which also leaves where there is nothing to go back to.</param>
/// <param name="Reset">R or Y.</param>
/// <param name="ToggleMusic">The music key.</param>
/// <param name="Quit">The window was closed.</param>
/// <param name="Turn">The right stick, or Q and E: -1 is held fully to the left, 1 to the right.</param>
public readonly record struct MenuInput(
    int Horizontal = 0,
    int Vertical = 0,
    bool Confirm = false,
    bool Back = false,
    bool Escape = false,
    bool Reset = false,
    bool ToggleMusic = false,
    bool Quit = false,
    float Turn = 0
);

/// <summary>Reads the controls for menus.</summary>
public interface IMenuInputReader
{
    /// <summary>Handles all pending window events. Call once per frame.</summary>
    /// <returns>What was pressed since the last call, and what is held.</returns>
    MenuInput Read();
}
