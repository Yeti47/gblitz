# G-Blitz

A high-speed anti-gravity racing game for the desktop, written in C# directly on [SDL3](https://www.libsdl.org/), without
a game engine. Its gliders can leave the track: charge the jump pads, leap over obstacles, and find shortcuts.

Early days: twelve gliders in two factions, six tracks, and a time trial over three laps.

## Play

Download the newest version for Windows or Linux from the [releases](https://github.com/Yeti47/gblitz/releases), unpack
all of it, and start `GBlitz.exe` or `./GBlitz`. You need a graphics card that supports Vulkan and has at least 3 GB of
memory. There is no version for macOS yet, as it doesn't come with Vulkan.

## Build and run

Needs the .NET SDK version from [`global.json`](global.json), `glslc` (package `shaderc`, or the Vulkan SDK), and a
Vulkan driver.

```bash
dotnet run --project src/GBlitz -c Release                           # choose a glider and a track, and race
dotnet run --project src/GBlitz -c Release -- --glider raven         # race right away
dotnet run --project src/GBlitz -c Release -- --track abyss          # the same, on another track
dotnet run --project src/GBlitz -c Release -- --demo true            # watch the autopilot
dotnet run --project src/GBlitz -c Release -- showroom --gliders 30  # look at the gliders
dotnet test
```

Contributors: install [pre-commit](https://pre-commit.com) and run `pre-commit install` once per clone. It scans every
commit for secrets.

## Release a version

```bash
git tag -a v0.1.0-alpha.1 -m "The first playable demo."   # the message becomes the release notes
git push origin v0.1.0-alpha.1
```

```mermaid
flowchart LR
  Tag[Tag v0.1.0-alpha.1] --> Test[Tests] --> Package[Packages for Linux and Windows] --> Try[Showroom with the Linux package]
  Try --> Draft[Draft release] -->|tried and published by hand| Release
```

The [workflow](.github/workflows/release.yml) prepares a draft that only maintainers can see. Try the downloads, then
publish it on GitHub. Demos get a tag that says so, like `v0.1.0-alpha.1`, and become pre-releases. To build a package
yourself, run `release/package.sh 0.1.0-alpha.1 linux-x64` (or `win-x64`).

## Controls

| | Keyboard | Gamepad |
|---|---|---|
| Steer | A / D or arrow keys | Left stick |
| Accelerate, brake | W / S or arrow keys | A, B |
| Slide left, right (in the air: side boosters) | Q, E | Left, right trigger |
| **Charge, then release to jump** | Hold Space (or Q + E) | Hold both triggers |
| **Hover, while in the air** | Hold Space again | Hold both triggers again |
| **Nose down, in the air:** faster, lands sooner | Shift | Stick forward |
| **Nose up, in the air:** slower, turns tighter | S or arrow down | Stick back, or B |
| **Turbo, from lap 2:** a short boost for some health | F | X or Y |
| **Side thrust:** a quick dash to one side | Tap Q or E twice | Tap a trigger twice |
| Camera closer, farther away | C (next distance) | D-pad up, down |
| Camera flatter, steeper (five angles) | V (next angle) | D-pad left, right |
| Start over | R | Back |
| Music on/off | M | |
| Leave the race, choose another glider or track | Escape | Start |

While choosing and tuning a glider, and choosing a track:

| | Keyboard | Gamepad |
|---|---|---|
| Choose a glider or a track, change a stat | A / D or arrow keys | Left stick or D-pad |
| Choose a faction, choose a stat | W / S or arrow keys | Left stick or D-pad |
| Turn the selected glider to look at it | Q, E | Right stick |
| Next, and finally start the race | Enter or Space | A |
| Undo the glider's tuning | R | Y |
| Back | Escape or Backspace | B |
| Quit, while choosing a glider | Escape | |

## Gliders

| | Character | Strengths | Weaknesses |
|---|---|---|---|
| **Arctic Eagle** | All-rounder | None | None |
| **Night Raven** | Thief | Control in the air, turbo, grip, acceleration | Durability, top speed |
| **Raging Phoenix** | Sprinter | Top speed, turbo | Acceleration, control in the air |
| **Sparking Kestrel** | Daredevil | Turbo, acceleration | Control in the air, grip |
| **Phantom Crane** | Swordmaster | Grip, durability, acceleration | Top speed, control in the air, turbo |
| **Valkyrie Swan** | Guardian | Durability, control in the air | Turbo, top speed, acceleration, grip |
| **Money Maker** | Tycoon | Top speed, turbo | Control in the air, durability, acceleration |
| **The Mecha Rig** | Visionary | Control in the air, turbo, acceleration | Durability, grip, top speed |
| **LD-900** | Minimalist | Turbo, top speed | Durability, acceleration, grip |
| **LD-900 Premium Pro** | Influencer | Top speed, turbo | Control in the air, acceleration |
| **Union Buster** | Enforcer | Durability, grip, turbo | Control in the air, acceleration, top speed |
| **Pump & Dump** | Speculator | Acceleration, grip, control in the air | Top speed, durability |

Every glider belongs to a faction, which has its own theme, crest, story, and home. The selection opens with a flight over
the faction's crest, and shows its gliders at home; pressing anything speeds the flight up. There are two:

- **Talon Federation:** *The sky belongs to those who dive.* High above the clouds, every element chose a bird. Now all of
  them share one nest, and they settle their quarrels on the track.
- **Lucrum Dynamics:** *Shareholders first. Survivors second.* Another record quarter! To celebrate, the pit crew was let
  go. Brakes are a subscription, pilots are a rounding error, and every crash is tax-deductible.

Before a race, you can tune your glider: raise one stat at the cost of others. The game remembers each glider's tuning
until you close it. The exact stats, and how tuning changes them, are in [`docs/stats.md`](docs/stats.md).

## Tracks

Every track belongs to a faction, too, and leads through its home. After tuning your glider, you choose one while a camera
flies along it.

How tracks will form cups, and how gliders will be unlocked, is planned in [`docs/cups.md`](docs/cups.md).

| | Faction | |
|---|---|---|
| **Blizzard Peak** | Talon Federation | A frozen lake at dawn, watched by a sabre-toothed spirit of ice. It passes a glacier, climbs into a cave of ice, and rushes down a wide slope of snow between rocks and ice blocks. One gap to jump, and one hairpin to fly across |
| **Dark Abyss** | Talon Federation | A crater field below a black sun, lit by the windows of its towers. It dives straight down into a rift, twists until the craters are above you, and ends a loop with a leap between floating rocks |
| **Ember Caldera** | Talon Federation | The inside of a volcano under a sky of ash, watched by a mechanical dragon. It runs along the lava, climbs through a tube, leaps the crater into a free fall you steer, and spirals home |
| **Blacklight Veil** | Talon Federation | A neon metropolis at night, with cherry blossoms in the air. A boulevard of screens, slaloms between pagodas and skyscrapers, the hairpins of the old quarter, a hall of statues that swing katanas, and at last a spiral up the wall of the great tower and a dive from its top |
| **Glory's Ascent** | Talon Federation | A golden road above a sea of clouds at sunset, guarded by Valkyries. It leaves a palace, twists once around itself while it plunges through the clouds to the ground, winds between the roots of Yggdrasil, and climbs back into the sky. A shortcut burns, and at last you fly along a rainbow |
| **Stormglass Reach** | Talon Federation | Wide plains below a thunderstorm. It climbs the inside of a magnetic coil and loops back down through it, passes gates of lightning between giant talons, crosses a ridge where the storm strikes, dives through a tunnel full of live wires, and races home across a calm lake that mirrors the sky |

Where a track is steep, goes down walls, through loops, or upside down, it holds your glider: you fall towards the track, wherever
that is, so you can jump and hover there like anywhere else. Only ramps really throw you into the air.

**Katanas** in Blacklight Veil's hall of statues come down to a rhythm of their own, counted from the start signal. A
statue gives its strike away: its eyes open, and a line of violet light runs across the floor where the blade will land.
Flying into a blade costs health and much of your speed.

**Booster pads**, the turquoise arrows on the track, push you far beyond your top speed for a moment. Drive over them; they
cost nothing. On Dark Abyss, three rows of them lead to the ramp. Line up while you are still on the ground: there is always
a way between the rocks, but hitting one hurts, and may cost you the other side.

## Health

Hitting rails, obstacles, and rocks damages your glider, the more the harder the hit, and so does scraping along a rail.
Landings are harmless. At zero the glider is destroyed and the race is over. The green lane behind the start line
restores health for as long as you are on it, so going slower gives you more.

Falling off the track costs no health, but time: the glider dissolves, the camera flies back to a place before the fall, and
the glider materializes there. It can't be controlled until it is complete, and starts from a standstill. The clock keeps
running.

Finishing the first lap unlocks the turbo. Every burst costs some of your health (12% with an average turbo), and it doesn't fire if that would be the
end of you.

## Options

| Option | Meaning |
|---|---|
| `--laps <n>` | Length of the race |
| `--glider <name>` | Race or showroom: which glider, e.g. `raven`. The race starts right away, without the selection |
| `--track <name>` | Race right away: on which track, e.g. `abyss`. Blizzard Peak, if only a glider is given |
| `--tune <changes>` | Race right away, with the glider's [stats](docs/stats.md) changed by up to 2 points, e.g. `speed+2,grip-1` (`durability`, `speed`, `turbo`, `aero`, `acceleration`, `grip`) |
| `--demo true` | The autopilot drives, right away |
| `--music <0-1>`, `--effects <0-1>` | Volume of the music, and of the sound effects and the announcer |
| `--motion-blur <0-1>` | Strength of the motion blur, 0 turns it off |
| `--gliders <n>` | Showroom: number of gliders, up to 64 |
| `--width <px>`, `--height <px>` | Window or image size |
| `--vsync false` | Don't wait for the display |
| `--seconds <s>` | Close by itself |
| `--benchmark <frames>` | Measure offscreen, then exit |
| `--start <s>` | Skip this much of the race before measuring |
| `--shortcuts true` | The autopilot takes every shortcut |
| `--screenshot <file.png>` | Save the last benchmark frame |
| `--gpu-debug true` | Use the Vulkan validation layers, if installed |

## Structure

```mermaid
flowchart LR
  Start --> Selection[Choose a glider] -->|Enter| Tuning[Tune it] -->|Enter| Track[Choose a track] -->|Enter| Race
  Tuning -->|Escape| Selection
  Track -->|Escape| Tuning
  Race -->|Escape| Selection
  Start -->|"with --glider, --track, --tune, or --demo"| Race
```

Every race is built from scratch for the chosen glider. Only the models stay loaded: the tracks are generated in the
background while the player chooses a glider. Inside a race:

```mermaid
flowchart LR
  Input[Keyboard, gamepad] --> Session
  Autopilot --> Session
  subgraph Simulation [GBlitz.Simulation: no SDL, no GPU]
    TimeTrial --> Glider --> Track
    Autopilot
  end
  Session[RaceSession] -->|120 fixed steps per second| TimeTrial
  Session -->|interpolated pose| View[Camera, effects, HUD]
  Session -->|speed, throttle, impacts| Sound
  View --> Renderer
```

The same inputs always lead to exactly the same race, at any frame rate. Handling is tuned in `GliderTuning.cs`.

Parts of a layout can curl up into a tube, which gliders drive through on the inside, all the way up the walls and across
the ceiling. Ember Caldera has one, and `--track tube` leads to a plain test track for tuning how it feels.

They can also widen for a stretch (`WideStretches`), like the slope of Blizzard Peak, which is almost four times as wide
as the rest of the track, or the straight behind its hairpin, where shortcuts land. Obstacles up to 3 m high are meant to be jumped over, and announced by orange arrows. Taller ones
are meant to be passed by.

A layout can have shortcuts: roads that leave the lap and come back to it further on. The lap widens there, so that both
fit side by side, and gliders change from one to the other by driving on. Progress on a shortcut counts like that on the
stretch it skips. Any road can also have hazard strips, which burn: they cost health for as long as a glider drives on
them, but not while it is in the air. Booster rings do in the air what booster pads do on the ground.

Glory's Ascent has all of that.

Electric fields (`ElectricField.cs`) are lightning between two prongs: going through costs about as much health as a turbo,
and a little speed. They can be low (jump), high (stay on the ground), or narrow (pass by), go on and off in a rhythm, and
wander around the wall of a tube. Magnetic strips (`MagneticStrip`) hold gliders back. That is a drag, not a speed limit, so
gliders with a strong acceleration lose less. They also pull at gliders above them: jumps are cut short, but hovering
works against some of it.

Both are on Stormglass Reach, which is made for the Sparking Kestrel. Its lake
mirrors everything with a second copy of the scenery, upside down below the water (`Mirror.cs`), and the storm in its sky,
its water, and on its wet road is computed by the same shader (`storm.glsl`).

The grass on its plains is real close by: one patch of blades, repeated around the camera (`Grass.cs`, `grass.vert`). Each
copy covers one face of the ground, so four heights are enough to stand on it. Farther away there is only the ground, whose
colour, gusts, and bare spots come from the same functions (`prairie.glsl`).

Parts of a layout can also spiral around an upright axis, as Blacklight Veil does up its tower and Stormglass Reach up the inside of a coil, and blades can swing across it.
Where a blade is depends on the race time alone (`Blade.cs`), so the picture and the hits agree, and ghosts and replays
will meet it where the player did. The same goes for electric fields, and for fans (`Fan.cs`), which turn inside of tubes. Their blades are solid,
like pillars that move.

A track has two halves. Its layout is in `GBlitz.Simulation/Tracks`, either as points (`BlizzardPeak.cs`) or as a list of
bends, climbs, and twists (`DarkAbyss.cs`). Its looks are in `GBlitz/Features/Tracks`: `TrackRoster.cs` says which faction
it belongs to, which music plays, and what light it has, and a class for each world generates everything around the track.

## How a frame is drawn

```mermaid
flowchart LR
  Feature[Selection, race, or showroom] -->|Scene| Shadow[Sun shadow map]
  Shadow --> Lit[Lit scene, HDR, 4x MSAA]
  Lit -->|a small second view, 10 times a second| Screens[Screens in the city]
  Screens -.-> Lit
  Lit --> Tone[Motion blur, tone mapping, HUD]
  Tone --> Window
  Tone --> Offscreen[Offscreen image]
```

The aim is 60 frames a second at 1920 × 1080 on a mid-range laptop GPU (GTX 1650 Mobile). What keeps dense worlds
within that: scenery is split into blocks, so that what is out of view is left out; ordinary surfaces are drawn from near
to far; and pixels skip lamps that don't reach them. Check a new world with `--benchmark` at its busiest spots, picked
with `--start <seconds>`.

Apart from the gliders, nearly everything is generated in code: the tracks, the worlds around them, and the platforms in
the selection. The exceptions are the spirit of Blizzard Peak, the dragon and the tube portals of Ember Caldera, the statues, cranes, and images of Blacklight
Veil, and the fan and the statues of Glory's Ascent, which the scripts in [`assets/tracks`](assets/tracks/README.md) build. Their
surfaces come from [`assets/materials`](assets/materials/README.md), and the skies behind the tracks from
[`assets/skies`](assets/skies/README.md). The crests in the floors, the talons, the mountains, and the city are made by
the scripts in [`assets/factions`](assets/factions/README.md).

The gliders' 4K images are stored as PNG files. While loading, a compute shader compresses them into the formats that the
GPU reads directly: BC7 for colours and materials, and BC5 for normals. That takes a quarter of the memory. With all twelve
gliders in the selection, the game uses about 2.3 GB of graphics memory. Without compression, it was 3.6 GB with only six
of them, even before the surroundings had textures.

```mermaid
flowchart LR
  Png[PNG in the .glb file] -->|decoded, several at once| Pixels
  Pixels -->|one after the other| Mipmaps --> Compute[compress.comp] --> Texture[BC7 or BC5 texture]
```

Conventions for contributors, human or not, are in [`AGENTS.md`](AGENTS.md).

## License

G-Blitz is open source under the [MIT License](LICENSE), including its models, textures, music, sounds, and the
[announcer's voice](assets/announcer/README.md). The one
exception is the HUD font, Noto Sans, which has its own [license](assets/fonts/hud/LICENSE) (SIL Open Font License 1.1).
