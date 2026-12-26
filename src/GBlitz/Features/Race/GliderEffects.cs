using System.Numerics;

namespace GBlitz.Features.Race;

/// <summary>The lights of a glider: flames behind its jets, and the glow of the boost pads.</summary>
internal sealed class GliderEffects
{
    // sizes in metres, matching the glider's nozzles and pads
    private const float JetRadius = 0.27f;
    private const float JetLength = 2.6f;
    private const float TurboRadius = 0.4f;
    private const float TurboLength = 6.5f;
    private const float CameraClearance = 4.2f; // from the glider's centre to its jets, and some space in front of the lens
    private const float PadRadius = 0.36f;
    private const float ChargeLength = 0.5f;
    private const float BoostLength = 2.2f;

    // per second; lights up at once and fades more slowly
    private const float Ignition = 45;
    private const float Response = 12;

    private readonly Matrix4x4[] _jets;
    private readonly Pad[] _pads;
    private float _thrust;
    private float _turbo;
    private float _left;
    private float _right;
    private float _time;

    /// <summary>Finds the jets and pads.</summary>
    /// <param name="sockets">The glider's sockets; +Z is where the thrust goes.</param>
    public GliderEffects(IReadOnlyDictionary<string, Matrix4x4> sockets)
    {
        _jets = [.. Named("Jet_").Select(socket => socket.Value)];
        _pads = [.. Named("Pad_").Select(socket => new Pad(socket.Value, SideOf(socket.Value)))];

        IEnumerable<KeyValuePair<string, Matrix4x4>> Named(string prefix) =>
            sockets.Where(socket => socket.Key.StartsWith(prefix, StringComparison.Ordinal));

        // +X is the pilot's left; pads in the middle belong to both sides
        static int SideOf(in Matrix4x4 socket) =>
            MathF.Abs(socket.M41) < 0.1f ? 0 : -MathF.Sign(socket.M41);
    }

    /// <summary>Number of flames.</summary>
    public int Jets => _jets.Length;

    /// <summary>Number of lights altogether: every jet has a second flame for the turbo.</summary>
    public int Count => 2 * _jets.Length + _pads.Length;

    /// <summary>Number of glowing pads.</summary>
    public int Pads => _pads.Length;

    /// <summary>Follows the glider's state.</summary>
    /// <param name="pose">The glider.</param>
    /// <param name="throttle">0 to 1.</param>
    /// <param name="isTurbo">The turbo is firing.</param>
    /// <param name="seconds">Time since the last update.</param>
    public void Update(in GliderPose pose, float throttle, bool isTurbo, float seconds)
    {
        var (rise, fall) = (1 - MathF.Exp(-Ignition * seconds), 1 - MathF.Exp(-Response * seconds));
        _thrust = float.Lerp(_thrust, throttle, fall);
        _turbo = float.Lerp(_turbo, isTurbo ? 1 : 0, fall);
        _left = float.Lerp(_left, pose.LeftBoost, pose.LeftBoost > _left ? rise : fall);
        _right = float.Lerp(_right, pose.RightBoost, pose.RightBoost > _right ? rise : fall);
        _time += seconds;
    }

    /// <summary>Places the lights: first the jets, then the pads, then the turbo's flames.</summary>
    /// <param name="glider">The glider's model-to-world matrix.</param>
    /// <param name="padCharge">Charge of the pads, 0 to 1.</param>
    /// <param name="cameraDistance">Distance to the camera. The turbo's flames end before they reach it.</param>
    /// <param name="transforms">Room for all of them.</param>
    public void Write(
        in Matrix4x4 glider,
        float padCharge,
        float cameraDistance,
        Span<Matrix4x4> transforms
    )
    {
        var turboLength = Math.Clamp(cameraDistance - CameraClearance, 0, TurboLength);
        for (var i = 0; i < _jets.Length; i++)
        {
            var flicker =
                1 + 0.09f * MathF.Sin(_time * 71 + i * 2) + 0.06f * MathF.Sin(_time * 113 + i * 5);
            var length = JetLength * (0.12f + 0.88f * _thrust) * flicker;
            transforms[i] = Matrix4x4.CreateScale(JetRadius, JetRadius, length) * _jets[i] * glider;

            var radius = _turbo > 0.02f ? TurboRadius * MathF.Sqrt(_turbo) : 0;
            transforms[_jets.Length + _pads.Length + i] =
                Matrix4x4.CreateScale(radius, radius, turboLength * _turbo * flicker)
                * _jets[i]
                * glider;
        }

        for (var i = 0; i < _pads.Length; i++)
        {
            var boost = _pads[i].Side switch
            {
                < 0 => _left,
                > 0 => _right,
                _ => MathF.Min(_left, _right),
            };
            var length = ChargeLength * padCharge + BoostLength * boost;
            var pulse = 1 + 0.12f * MathF.Sin(_time * 55 + i * 1.3f);
            // a scale of 0 makes them disappear
            var radius = length > 0.02f ? PadRadius : 0;
            transforms[_jets.Length + i] =
                Matrix4x4.CreateScale(radius, radius, length * pulse) * _pads[i].Socket * glider;
        }
    }

    /// <param name="Socket">Where it is.</param>
    /// <param name="Side">-1 is left, 1 is right, 0 is in the middle.</param>
    private readonly record struct Pad(Matrix4x4 Socket, int Side);
}
