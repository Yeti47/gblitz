namespace GBlitz.Features.GliderSelection;

/// <summary>
/// Lets the player turn one glider to look at it more closely. All gliders turn slowly and in sync by themselves; this is
/// by how much one of them deviates from that.
/// </summary>
internal sealed class Turntable
{
    /// <summary>How fast all gliders turn by themselves, in radians per second.</summary>
    public const float OwnSpeed = 0.35f;

    private const float ManualSpeed = 2.6f; // once around in about 2.5 s
    private const float SpeedResponse = 9; // per second
    private const float PatienceSeconds = 4; // time to look at it before it turns back
    private const float ReturnResponse = 6; // per second

    private float _speed = OwnSpeed;
    private float _idleSeconds;
    private bool _isManual;

    /// <summary>The angle between this glider and the others, from -pi to pi.</summary>
    public float Offset { get; private set; }

    /// <summary>Lets the glider turn back to the others right away.</summary>
    public void Release() => _isManual = false;

    /// <summary>Puts the glider in sync with the others at once, for when nobody sees it.</summary>
    public void Reset()
    {
        _isManual = false;
        Offset = 0;
    }

    /// <summary>Lets time pass.</summary>
    /// <param name="turn">
    /// What the player does: -1 moves the side that faces them to the left, 1 to the right. Back at 0, the glider stays as
    /// they left it for a while, and then turns back to the others.
    /// </param>
    /// <param name="seconds">Time since the last update.</param>
    public void Update(float turn, float seconds)
    {
        _idleSeconds = turn == 0 ? _idleSeconds + seconds : 0;
        _isManual = turn != 0 || (_isManual && _idleSeconds < PatienceSeconds);
        if (_isManual)
        {
            _speed = float.Lerp(_speed, turn * ManualSpeed, Share(SpeedResponse));
            // the others keep turning
            Offset = MathF.IEEERemainder(Offset + (_speed - OwnSpeed) * seconds, MathF.Tau);
        }
        else
        {
            _speed = OwnSpeed;
            Offset *= 1 - Share(ReturnResponse);
        }

        float Share(float response) => 1 - MathF.Exp(-response * seconds);
    }
}
