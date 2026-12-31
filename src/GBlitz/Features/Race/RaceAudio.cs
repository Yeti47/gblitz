using System.Numerics;
using GBlitz.CrossCutting.Audio;
using GBlitz.Simulation.Gliders;

namespace GBlitz.Features.Race;

/// <summary>Everything audible in a race: the music, the announcer, and a glider that sounds the way it is flown.</summary>
internal sealed class RaceAudio
{
    private const float FullSpeed = 160;
    private const float HardHit = 35; // m/s
    private const float HardLanding = 26;
    private const float JumpClimbRate = 5; // more than driving off an edge
    private const float SidePan = 0.7f;
    private const float AlarmInterval = 0.91f; // as slow as the red pulse on the screen
    private const float MinImpactInterval = 0.2f; // bouncing off a rail several times is one crash to the ear
    private const float Response = 11; // per second; hides steps in volume and pitch

    private readonly IMusicPlayer _music;
    private readonly ISoundPlayer _sounds;
    private readonly RaceAnnouncer _announcer;
    private readonly Random _random = new();
    private readonly int _engine;
    private readonly int _thrust;
    private readonly int _wind;
    private readonly int _leftBooster;
    private readonly int _rightBooster;
    private readonly int _charge;
    private readonly int _scrape;
    private readonly int _jump;
    private readonly int _land;
    private readonly int _lightImpact;
    private readonly int _heavyImpact;
    private readonly int _recharge;
    private readonly int _burn;
    private readonly int _magnet;
    private readonly int _shock;
    private readonly int _explosion;
    private readonly int _alarm;
    private readonly int _turbo;
    private readonly int _sideThrust;
    private readonly int _boosterPad;
    private readonly int _dissolve;
    private readonly int _materialize;

    private ImpactWatcher _impacts;
    private Levels _levels;
    private float _sinceImpact;
    private float _untilAlarm;
    private bool _wasAirborne;
    private bool _wasDestroyed;
    private int _turboUses;
    private int _dashes;
    private int _padBoosts;
    private Teleport _teleport;
    private int _scrapedSide;

    /// <summary>Loads the sounds.</summary>
    /// <param name="music">Plays the music.</param>
    /// <param name="sounds">Plays everything else.</param>
    /// <param name="announcer">Comments on the race.</param>
    public RaceAudio(IMusicPlayer music, ISoundPlayer sounds, RaceAnnouncer announcer)
    {
        _music = music;
        _sounds = sounds;
        _announcer = announcer;
        _engine = sounds.AddLoop("sounds/engine.wav");
        _thrust = sounds.AddLoop("sounds/thrust.wav");
        _wind = sounds.AddLoop("sounds/wind.wav");
        _leftBooster = sounds.AddLoop("sounds/booster.wav");
        _rightBooster = sounds.AddLoop("sounds/booster.wav");
        _charge = sounds.AddLoop("sounds/charge.wav");
        _scrape = sounds.AddLoop("sounds/scrape.wav");
        _jump = sounds.AddEffect("sounds/jump.wav");
        _land = sounds.AddEffect("sounds/land.wav");
        _lightImpact = sounds.AddEffect("sounds/impact_light.wav");
        _heavyImpact = sounds.AddEffect("sounds/impact_heavy.wav");
        _recharge = sounds.AddLoop("sounds/recharge.wav");
        _burn = sounds.AddLoop("sounds/burn.wav");
        _magnet = sounds.AddLoop("sounds/magnet.wav");
        _shock = sounds.AddEffect("sounds/shock.wav");
        _explosion = sounds.AddEffect("sounds/explosion.wav");
        _alarm = sounds.AddEffect("sounds/alarm.wav");
        _turbo = sounds.AddEffect("sounds/turbo.wav");
        _sideThrust = sounds.AddEffect("sounds/side_thrust.wav");
        _boosterPad = sounds.AddEffect("sounds/booster_pad.wav");
        _dissolve = sounds.AddEffect("sounds/dissolve.wav");
        _materialize = sounds.AddEffect("sounds/materialize.wav");
    }

    /// <summary>Starts the music.</summary>
    /// <param name="music">The track's music, below the asset folder.</param>
    public void Start(string music) => _music.Loop(music);

    /// <summary>Turns the music off or on.</summary>
    public void ToggleMusic() => _music.ToggleMute();

    /// <summary>Silences the glider, while the race isn't visible.</summary>
    public void Pause()
    {
        _levels = default; // without power, everything is silent
        Apply();
    }

    /// <summary>Lets the sound follow the race.</summary>
    /// <param name="session">The race.</param>
    /// <param name="seconds">Time since the last update.</param>
    public void Update(RaceSession session, float seconds)
    {
        var glider = session.Race.Glider;
        var pose = session.Pose;
        if (glider.Scraping != 0)
        {
            _scrapedSide = glider.Scraping;
        }

        var hull = glider.Hull;
        var target = new Levels(
            Power: hull.IsDestroyed ? 0 : 1 - glider.Teleport.Absence,
            Speed: Math.Clamp(pose.Speed / FullSpeed, 0, 1.3f),
            Throttle: session.Throttle,
            Left: MathF.Min(1, pose.LeftBoost),
            Right: MathF.Min(1, pose.RightBoost),
            Charge: pose.PadCharge,
            Scrape: glider.Scraping != 0 ? Math.Clamp(pose.Speed / 60, 0, 1) : 0,
            Air: glider.IsAirborne ? 1 : 0,
            Recharge: hull.IsRecharging ? 1 : 0,
            Burn: hull.IsBurning ? 1 : 0,
            Magnet: glider.Magnetism
        );
        _levels = Levels.Lerp(_levels, target, 1 - MathF.Exp(-Response * seconds));
        Apply();

        if (glider.IsAirborne && !_wasAirborne && glider.ClimbRate > JumpClimbRate)
        {
            _sounds.Play(_jump, 0.95f, Vary(0.05f));
        }

        if (glider.Turbo.Uses > _turboUses)
        {
            _sounds.Play(_turbo, 0.62f, Vary(0.04f));
        }

        _turboUses = glider.Turbo.Uses;
        if (glider.PadBoost.Uses > _padBoosts)
        {
            _sounds.Play(_boosterPad, 0.6f, Vary(0.04f));
        }

        _padBoosts = glider.PadBoost.Uses;
        if (glider.SideThrust.Uses > _dashes)
        {
            // from the wing whose boosters fire
            _sounds.Play(_sideThrust, 0.55f, Vary(0.07f), -glider.SideThrust.Direction * SidePan);
        }

        _dashes = glider.SideThrust.Uses;
        _wasAirborne = glider.IsAirborne;
        _sinceImpact += seconds;
        if (_impacts.TryGetNew(glider, out var impact) && _sinceImpact > MinImpactInterval)
        {
            _sinceImpact = 0;
            if (!hull.IsDestroyed) // the explosion drowns it out
            {
                PlayImpact(impact, glider);
            }
        }

        PlayTeleport(glider.Teleport);
        PlayWarnings(hull, seconds);
        _announcer.Update(session.Race, seconds);
    }

    private void PlayTeleport(Teleport teleport)
    {
        if (teleport.IsActive && !_teleport.IsActive)
        {
            _sounds.Play(_dissolve, 0.7f);
        }

        if (teleport.IsMaterializing && !_teleport.IsMaterializing)
        {
            _sounds.Play(_materialize, 0.7f);
        }

        _teleport = teleport;
    }

    private void PlayWarnings(Hull hull, float seconds)
    {
        _untilAlarm = hull.IsCritical ? _untilAlarm - seconds : 0;
        if (hull.IsCritical && _untilAlarm <= 0)
        {
            _untilAlarm = AlarmInterval;
            _sounds.Play(_alarm, 0.4f);
        }

        if (hull.IsDestroyed && !_wasDestroyed)
        {
            _sounds.Play(_explosion, 0.8f);
        }

        _wasDestroyed = hull.IsDestroyed;
    }

    private void Apply()
    {
        var (power, speed, throttle, left, right, charge, scrape, air, recharge, burn, magnet) =
            _levels;
        // The turbine tells the speed by its pitch; the jets tell the throttle by their volume.
        _sounds.SetLoop(
            _engine,
            power * (0.24f + 0.13f * throttle),
            0.55f + 0.95f * speed + 0.10f * throttle
        );
        _sounds.SetLoop(_thrust, power * (0.04f + 0.36f * throttle), 0.75f + 0.35f * speed);
        // like air resistance, wind grows with the square of the speed
        _sounds.SetLoop(
            _wind,
            power * speed * speed * (0.36f + 0.14f * air),
            0.60f + 0.65f * speed
        );
        _sounds.SetLoop(_leftBooster, power * 0.55f * left, 0.90f + 0.25f * left, -SidePan);
        _sounds.SetLoop(_rightBooster, power * 0.55f * right, 0.90f + 0.25f * right, SidePan);
        _sounds.SetLoop(_charge, power * 0.40f * MathF.Min(1, charge * 4), 0.8f + 1.2f * charge);
        _sounds.SetLoop(
            _scrape,
            power * 0.45f * scrape,
            0.75f + 0.45f * speed,
            SidePan * _scrapedSide
        );
        _sounds.SetLoop(_recharge, power * 0.45f * recharge, 0.9f + 0.2f * recharge);
        _sounds.SetLoop(_burn, power * 0.6f * burn, 0.9f + 0.2f * speed);
        _sounds.SetLoop(_magnet, power * 0.6f * magnet, 0.7f + 0.4f * speed);
    }

    private void PlayImpact(in Impact impact, Glider glider)
    {
        if (impact.Kind == ImpactKind.Landing)
        {
            _sounds.Play(
                _land,
                0.35f + 0.65f * Math.Clamp(impact.Speed / HardLanding, 0, 1),
                Vary(0.08f)
            );
            return;
        }

        if (impact.Kind == ImpactKind.Shock)
        {
            _sounds.Play(_shock, 0.7f, Vary(0.08f));
            return;
        }

        var strength = Math.Clamp(impact.Speed / HardHit, 0, 1);
        var pan = -Vector3.Dot(impact.Away, glider.Right) * SidePan;
        _sounds.Play(_lightImpact, 0.25f + 0.35f * strength, Vary(0.12f), pan);
        if (strength > 0.3f)
        {
            _sounds.Play(_heavyImpact, 0.75f * strength, Vary(0.08f), pan * 0.5f);
        }
    }

    /// <summary>A slightly different pitch every time: identical repetitions sound artificial.</summary>
    private float Vary(float amount) => 1 + (_random.NextSingle() * 2 - 1) * amount;

    private readonly record struct Levels(
        float Power,
        float Speed,
        float Throttle,
        float Left,
        float Right,
        float Charge,
        float Scrape,
        float Air,
        float Recharge,
        float Burn,
        float Magnet
    )
    {
        public static Levels Lerp(in Levels a, in Levels b, float amount) =>
            new(
                float.Lerp(a.Power, b.Power, amount),
                float.Lerp(a.Speed, b.Speed, amount),
                float.Lerp(a.Throttle, b.Throttle, amount),
                float.Lerp(a.Left, b.Left, amount),
                float.Lerp(a.Right, b.Right, amount),
                float.Lerp(a.Charge, b.Charge, amount),
                float.Lerp(a.Scrape, b.Scrape, amount),
                float.Lerp(a.Air, b.Air, amount),
                float.Lerp(a.Recharge, b.Recharge, amount),
                float.Lerp(a.Burn, b.Burn, amount),
                float.Lerp(a.Magnet, b.Magnet, amount)
            );
    }
}
