using SDL;
using static SDL.SDL3;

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
/// <param name="CycleCamera">The key for the next camera setting was pressed.</param>
/// <param name="Restart">Restart was pressed.</param>
/// <param name="ToggleMusic">The music key was pressed.</param>
/// <param name="Quit">The window was closed or Escape was pressed.</param>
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
    bool Restart,
    bool ToggleMusic,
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

/// <summary>
/// Keyboard and gamepad, both at the same time. Keys are identified by position, so WASD is in the same place on
/// every keyboard layout.
/// </summary>
public sealed unsafe class SdlPilotInputReader : IPilotInputReader, IDisposable
{
    private const float StickDeadZone = 0.12f;
    private const float PitchDeadZone = 0.35f; // steering hard also moves the stick a little up or down
    private const float TriggerThreshold = 0.35f;

    // Lower than the threshold above, or a trembling finger would count as pressing twice.
    private const float TriggerRelease = 0.22f;

    private SDL_Gamepad* _gamepad;
    private bool _isLeftPulled;
    private bool _isRightPulled;

    /// <summary>Starts reading.</summary>
    /// <param name="graphics">SDL has to be running before its events can be read.</param>
    public SdlPilotInputReader(GraphicsContext graphics) =>
        ArgumentNullException.ThrowIfNull(graphics);

    /// <inheritdoc />
    public bool HasGamepad => _gamepad is not null;

    /// <inheritdoc />
    public PilotInput Read()
    {
        var restart = false;
        var toggleMusic = false;
        var cameraStep = 0;
        var cycleCamera = false;
        var quit = false;
        SDL_Event e;
        while (SDL_PollEvent(&e))
        {
            switch (e.Type)
            {
                case SDL_EventType.SDL_EVENT_QUIT:
                    quit = true;
                    break;
                case SDL_EventType.SDL_EVENT_KEY_DOWN when !e.key.repeat:
                    quit |= e.key.key == SDL_Keycode.SDLK_ESCAPE;
                    restart |= e.key.key == SDL_Keycode.SDLK_R;
                    toggleMusic |= e.key.key == SDL_Keycode.SDLK_M;
                    cycleCamera |= e.key.key == SDL_Keycode.SDLK_C;
                    break;
                case SDL_EventType.SDL_EVENT_GAMEPAD_BUTTON_DOWN:
                    restart |= e.gbutton.Button == SDL_GamepadButton.SDL_GAMEPAD_BUTTON_BACK;
                    cameraStep += e.gbutton.Button switch
                    {
                        SDL_GamepadButton.SDL_GAMEPAD_BUTTON_DPAD_UP => -1,
                        SDL_GamepadButton.SDL_GAMEPAD_BUTTON_DPAD_DOWN => 1,
                        _ => 0,
                    };
                    break;
                // also sent at startup, for gamepads that were already connected
                case SDL_EventType.SDL_EVENT_GAMEPAD_ADDED when _gamepad is null:
                    _gamepad = SDL_OpenGamepad(e.gdevice.which);
                    break;
                case SDL_EventType.SDL_EVENT_GAMEPAD_REMOVED
                    when _gamepad is not null && SDL_GetGamepadID(_gamepad) == e.gdevice.which:
                    SDL_CloseGamepad(_gamepad);
                    _gamepad = null;
                    break;
            }
        }

        var both = IsDown(SDL_Scancode.SDL_SCANCODE_SPACE);
        var steer =
            Digital(SDL_Scancode.SDL_SCANCODE_D, SDL_Scancode.SDL_SCANCODE_RIGHT)
            - Digital(SDL_Scancode.SDL_SCANCODE_A, SDL_Scancode.SDL_SCANCODE_LEFT);
        var throttle = Digital(SDL_Scancode.SDL_SCANCODE_W, SDL_Scancode.SDL_SCANCODE_UP);
        var brake = Digital(SDL_Scancode.SDL_SCANCODE_S, SDL_Scancode.SDL_SCANCODE_DOWN);
        var left = both || IsDown(SDL_Scancode.SDL_SCANCODE_Q);
        var right = both || IsDown(SDL_Scancode.SDL_SCANCODE_E);
        var turbo = IsDown(SDL_Scancode.SDL_SCANCODE_F);
        // the brakes already pull the nose up in the air, so only down needs a key
        var pitch = -Digital(SDL_Scancode.SDL_SCANCODE_LSHIFT, SDL_Scancode.SDL_SCANCODE_RSHIFT);
        if (_gamepad is not null)
        {
            // like a flight stick: forward is down
            pitch += Stick(Axis(SDL_GamepadAxis.SDL_GAMEPAD_AXIS_LEFTY), PitchDeadZone);
            steer += Stick(Axis(SDL_GamepadAxis.SDL_GAMEPAD_AXIS_LEFTX), StickDeadZone);
            throttle += IsDown(SDL_GamepadButton.SDL_GAMEPAD_BUTTON_SOUTH) ? 1 : 0;
            brake += IsDown(SDL_GamepadButton.SDL_GAMEPAD_BUTTON_EAST) ? 1 : 0;
            turbo |= IsDown(SDL_GamepadButton.SDL_GAMEPAD_BUTTON_WEST);
            turbo |= IsDown(SDL_GamepadButton.SDL_GAMEPAD_BUTTON_NORTH);
            _isLeftPulled = IsPulled(SDL_GamepadAxis.SDL_GAMEPAD_AXIS_LEFT_TRIGGER, _isLeftPulled);
            _isRightPulled = IsPulled(
                SDL_GamepadAxis.SDL_GAMEPAD_AXIS_RIGHT_TRIGGER,
                _isRightPulled
            );
            left |= _isLeftPulled;
            right |= _isRightPulled;
            left |= IsDown(SDL_GamepadButton.SDL_GAMEPAD_BUTTON_LEFT_SHOULDER);
            right |= IsDown(SDL_GamepadButton.SDL_GAMEPAD_BUTTON_RIGHT_SHOULDER);
        }

        return new PilotInput(
            Math.Clamp(steer, -1, 1),
            Math.Min(throttle, 1),
            Math.Min(brake, 1),
            left,
            right,
            pitch,
            turbo,
            cameraStep,
            cycleCamera,
            restart,
            toggleMusic,
            quit
        );
    }

    /// <inheritdoc />
    public void Dispose()
    {
        if (_gamepad is not null)
        {
            SDL_CloseGamepad(_gamepad);
        }
    }

    private static bool IsDown(SDL_Scancode key) => SDL_GetKeyboardState(null)[(int)key];

    private static float Digital(SDL_Scancode key, SDL_Scancode alternative) =>
        IsDown(key) || IsDown(alternative) ? 1 : 0;

    private bool IsDown(SDL_GamepadButton button) => SDL_GetGamepadButton(_gamepad, button);

    private float Axis(SDL_GamepadAxis axis) =>
        SDL_GetGamepadAxis(_gamepad, axis) / (float)short.MaxValue;

    private bool IsPulled(SDL_GamepadAxis trigger, bool wasPulled) =>
        Axis(trigger) > (wasPulled ? TriggerRelease : TriggerThreshold);

    /// <summary>Removes the dead zone. Squaring gives fine control around the middle.</summary>
    private static float Stick(float value, float deadZone)
    {
        var amount = Math.Clamp((MathF.Abs(value) - deadZone) / (1 - deadZone), 0, 1);
        return MathF.Sign(value) * float.Lerp(amount, amount * amount, 0.5f);
    }
}
