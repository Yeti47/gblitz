using SDL;
using static SDL.SDL3;

namespace GBlitz.CrossCutting.Platform;

/// <summary>
/// Keyboard and gamepad, both at the same time. Keys are identified by position, so WASD is in the same place on
/// every keyboard layout. Races and menus share this class, because a gamepad announces itself only once.
/// </summary>
public sealed unsafe class SdlInputReader : IPilotInputReader, IMenuInputReader, IDisposable
{
    private const float StickDeadZone = 0.12f;
    private const float PitchDeadZone = 0.35f; // steering hard also moves the stick a little up or down
    private const float TriggerThreshold = 0.35f;

    // For menus: the stick has to come back this far before it counts again.
    private const float FlickThreshold = 0.6f;
    private const float FlickRelease = 0.35f;

    // Lower than the threshold above, or a trembling finger would count as pressing twice.
    private const float TriggerRelease = 0.22f;

    private SDL_Gamepad* _gamepad;
    private int _heldX;
    private int _heldY;
    private bool _isLeftPulled;
    private bool _isRightPulled;

    /// <summary>Starts reading.</summary>
    /// <param name="graphics">SDL has to be running before its events can be read.</param>
    public SdlInputReader(GraphicsContext graphics) => ArgumentNullException.ThrowIfNull(graphics);

    /// <inheritdoc />
    public bool HasGamepad => _gamepad is not null;

    /// <inheritdoc />
    MenuInput IMenuInputReader.Read()
    {
        var pressed = HandleEvents();
        var x = Flick(SDL_GamepadAxis.SDL_GAMEPAD_AXIS_LEFTX, ref _heldX);
        var y = Flick(SDL_GamepadAxis.SDL_GAMEPAD_AXIS_LEFTY, ref _heldY);
        var turn =
            (IsDown(SDL_Scancode.SDL_SCANCODE_E) ? 1f : 0)
            - (IsDown(SDL_Scancode.SDL_SCANCODE_Q) ? 1 : 0);
        if (_gamepad is not null)
        {
            turn += Stick(Axis(SDL_GamepadAxis.SDL_GAMEPAD_AXIS_RIGHTX), StickDeadZone);
        }

        return new MenuInput(
            Math.Clamp(pressed.Horizontal + x, -1, 1),
            Math.Clamp(pressed.Vertical + y, -1, 1),
            pressed.Confirm,
            pressed.Back,
            pressed.Escape,
            pressed.Reset,
            pressed.ToggleMusic,
            pressed.Quit,
            Math.Clamp(turn, -1, 1)
        );
    }

    /// <inheritdoc />
    PilotInput IPilotInputReader.Read()
    {
        var pressed = HandleEvents();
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
            pressed.CameraStep,
            pressed.CycleCamera,
            pressed.CameraTilt,
            pressed.CycleCameraTilt,
            pressed.Restart,
            pressed.ToggleMusic,
            pressed.Escape || pressed.Start,
            pressed.Quit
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

    private Pressed HandleEvents()
    {
        var pressed = new Pressed();
        SDL_Event e;
        while (SDL_PollEvent(&e))
        {
            switch (e.Type)
            {
                case SDL_EventType.SDL_EVENT_QUIT:
                    pressed.Quit = true;
                    break;
                case SDL_EventType.SDL_EVENT_KEY_DOWN when !e.key.repeat:
                    Handle(e.key, ref pressed);
                    break;
                case SDL_EventType.SDL_EVENT_GAMEPAD_BUTTON_DOWN:
                    Handle(e.gbutton.Button, ref pressed);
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

        return pressed;
    }

    private static void Handle(in SDL_KeyboardEvent key, ref Pressed pressed)
    {
        // letters by what is printed on them, directions by where they are
        switch (key.key)
        {
            case SDL_Keycode.SDLK_ESCAPE:
                pressed.Escape = true;
                break;
            case SDL_Keycode.SDLK_R:
                pressed.Restart = pressed.Reset = true;
                break;
            case SDL_Keycode.SDLK_M:
                pressed.ToggleMusic = true;
                break;
            case SDL_Keycode.SDLK_C:
                pressed.CycleCamera = true;
                break;
            case SDL_Keycode.SDLK_V:
                pressed.CycleCameraTilt = true;
                break;
            case SDL_Keycode.SDLK_BACKSPACE:
                pressed.Back = true;
                break;
        }

        switch (key.scancode)
        {
            case SDL_Scancode.SDL_SCANCODE_LEFT or SDL_Scancode.SDL_SCANCODE_A:
                pressed.Horizontal = -1;
                break;
            case SDL_Scancode.SDL_SCANCODE_RIGHT or SDL_Scancode.SDL_SCANCODE_D:
                pressed.Horizontal = 1;
                break;
            case SDL_Scancode.SDL_SCANCODE_UP or SDL_Scancode.SDL_SCANCODE_W:
                pressed.Vertical = -1;
                break;
            case SDL_Scancode.SDL_SCANCODE_DOWN or SDL_Scancode.SDL_SCANCODE_S:
                pressed.Vertical = 1;
                break;
            case SDL_Scancode.SDL_SCANCODE_RETURN
            or SDL_Scancode.SDL_SCANCODE_KP_ENTER
            or SDL_Scancode.SDL_SCANCODE_SPACE:
                pressed.Confirm = true;
                break;
        }
    }

    private static void Handle(SDL_GamepadButton button, ref Pressed pressed)
    {
        switch (button)
        {
            case SDL_GamepadButton.SDL_GAMEPAD_BUTTON_DPAD_LEFT:
                pressed.Horizontal = -1;
                pressed.CameraTilt--;
                break;
            case SDL_GamepadButton.SDL_GAMEPAD_BUTTON_DPAD_RIGHT:
                pressed.Horizontal = 1;
                pressed.CameraTilt++;
                break;
            case SDL_GamepadButton.SDL_GAMEPAD_BUTTON_DPAD_UP:
                pressed.Vertical = -1;
                pressed.CameraStep--;
                break;
            case SDL_GamepadButton.SDL_GAMEPAD_BUTTON_DPAD_DOWN:
                pressed.Vertical = 1;
                pressed.CameraStep++;
                break;
            case SDL_GamepadButton.SDL_GAMEPAD_BUTTON_SOUTH:
                pressed.Confirm = true;
                break;
            case SDL_GamepadButton.SDL_GAMEPAD_BUTTON_EAST:
                pressed.Back = true;
                break;
            case SDL_GamepadButton.SDL_GAMEPAD_BUTTON_NORTH:
                pressed.Reset = true;
                break;
            case SDL_GamepadButton.SDL_GAMEPAD_BUTTON_BACK:
                pressed.Restart = true;
                break;
            case SDL_GamepadButton.SDL_GAMEPAD_BUTTON_START:
                pressed.Start = true;
                break;
        }
    }

    /// <summary>Turns a stick into a button: -1 or 1 once when it is pushed, then 0 until it has been released.</summary>
    private int Flick(SDL_GamepadAxis axis, ref int held)
    {
        var value = _gamepad is null ? 0 : Axis(axis);
        if (held != 0 && value * held > FlickRelease)
        {
            return 0;
        }

        held = MathF.Abs(value) > FlickThreshold ? MathF.Sign(value) : 0;
        return held;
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

    /// <summary>Everything that was pressed since the last frame, whatever it means to a race or a menu.</summary>
    private struct Pressed
    {
        public int Horizontal;
        public int Vertical;
        public int CameraStep;
        public int CameraTilt;
        public bool Confirm;
        public bool Back;
        public bool Escape;
        public bool Start;
        public bool Reset;
        public bool Restart;
        public bool CycleCamera;
        public bool CycleCameraTilt;
        public bool ToggleMusic;
        public bool Quit;
    }
}
