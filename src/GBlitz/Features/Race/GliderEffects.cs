using System.Numerics;
using GBlitz.CrossCutting.Models;

namespace GBlitz.Features.Race;

/// <summary>The lights of a glider: flames behind its jets, and the glow of the boost pads.</summary>
internal sealed class GliderEffects
{
    // sizes in metres, matching the glider's nozzles and pads
    private const float JetRadius = 0.27f;
    private const float JetLength = 2.6f;
    private const float PadRadius = 0.36f;
    private const float ChargeLength = 0.5f;
    private const float BoostLength = 2.2f;
    private const float Response = 12;

    private readonly Matrix4x4[] _jets;
    private readonly Pad[] _pads;
    private float _thrust;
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

    /// <summary>Number of glowing pads.</summary>
    public int Pads => _pads.Length;

    /// <summary>Light in the shape of a cone, 1 m long along +Z and 1 m in radius.</summary>
    /// <param name="color">Colour, in linear HDR.</param>
    /// <returns>The model.</returns>
    public static ModelData Cone(Vector3 color)
    {
        const int sides = 24;
        const float tip = 0.12f;
        var mesh = new MeshBuilder();
        for (var i = 0; i <= sides; i++)
        {
            var (sin, cos) = MathF.SinCos(i * MathF.Tau / sides);
            var side = new Vector3(sin, cos, 0);
            var start = mesh.Add(new Vertex(side, side, Vector4.UnitW, Vector2.Zero));
            var end = mesh.Add(
                new Vertex(side * tip + Vector3.UnitZ, side, Vector4.UnitW, Vector2.UnitY)
            );
            if (i < sides)
            {
                mesh.Triangle(start, end, end + 2);
                mesh.Triangle(start, end + 2, start + 2);
            }
        }

        return Light(mesh, color);
    }

    /// <summary>A flat ring of light around the origin, facing +Y.</summary>
    /// <param name="color">Colour, in linear HDR.</param>
    /// <param name="inner">Inner radius.</param>
    /// <param name="outer">Outer radius.</param>
    /// <returns>The model.</returns>
    public static ModelData Ring(Vector3 color, float inner, float outer)
    {
        const int sides = 48;
        var mesh = new MeshBuilder();
        for (var i = 0; i <= sides; i++)
        {
            var (sin, cos) = MathF.SinCos(i * MathF.Tau / sides);
            var side = new Vector3(sin, 0, cos);
            var a = mesh.Add(new Vertex(side * inner, Vector3.UnitY, Vector4.UnitW, Vector2.UnitX));
            mesh.Add(new Vertex(side * outer, Vector3.UnitY, Vector4.UnitW, Vector2.UnitX));
            if (i < sides)
            {
                mesh.Triangle(a, a + 1, a + 3);
                mesh.Triangle(a, a + 3, a + 2);
            }
        }

        return Light(mesh, color);
    }

    /// <summary>Follows the glider's state.</summary>
    /// <param name="pose">The glider.</param>
    /// <param name="throttle">0 to 1.</param>
    /// <param name="seconds">Time since the last update.</param>
    public void Update(in GliderPose pose, float throttle, float seconds)
    {
        var share = 1 - MathF.Exp(-Response * seconds);
        _thrust = float.Lerp(_thrust, throttle, share);
        _left = float.Lerp(_left, pose.LeftBoost, share);
        _right = float.Lerp(_right, pose.RightBoost, share);
        _time += seconds;
    }

    /// <summary>Places the lights: first the jets, then the pads.</summary>
    /// <param name="glider">The glider's model-to-world matrix.</param>
    /// <param name="padCharge">Charge of the pads, 0 to 1.</param>
    /// <param name="transforms">Room for all of them.</param>
    public void Write(in Matrix4x4 glider, float padCharge, Span<Matrix4x4> transforms)
    {
        for (var i = 0; i < _jets.Length; i++)
        {
            var flicker =
                1 + 0.09f * MathF.Sin(_time * 71 + i * 2) + 0.06f * MathF.Sin(_time * 113 + i * 5);
            var length = JetLength * (0.12f + 0.88f * _thrust) * flicker;
            transforms[i] = Matrix4x4.CreateScale(JetRadius, JetRadius, length) * _jets[i] * glider;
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

    private static ModelData Light(MeshBuilder mesh, Vector3 color) =>
        new(
            [
                mesh.Build(
                    "Light",
                    new MaterialData
                    {
                        Surface = SurfaceKind.Glow,
                        BaseColor = new Vector4(color, 1),
                    }
                ),
            ],
            new Dictionary<string, Matrix4x4>()
        );

    /// <param name="Socket">Where it is.</param>
    /// <param name="Side">-1 is left, 1 is right, 0 is in the middle.</param>
    private readonly record struct Pad(Matrix4x4 Socket, int Side);
}
