# Cups, factions, and unlocking

The plan for the game's campaign. None of it is built yet: races are still time trials, and every glider and track can be
chosen from the start.

## Cups

A cup is a fixed series of tracks. Every faction hosts one, and every glider has its home track in the cup of its faction.
The five faction cups are named after the layers of the atmosphere, from the ground up. The sixth belongs to all factions.

| | Cup | Host | Tracks |
|---|---|---|---|
| 1 | **Tropo Cup** | Talon Federation | 6, all built |
| 2 | **Strato Cup** | Lucrum Dynamics | 6 |
| 3 | **Meso Cup** | Third faction | 6 |
| 4 | **Thermo Cup** | Fourth faction | 6 |
| 5 | **Exo Cup** | Fifth faction | 6 |
| 6 | **Blitz Cup** | All of them | 6: one per faction, and probably one they share |

That makes 36 tracks: 30 home tracks, and 6 for the finale.

**One home track per glider, and no more.** "The Raging Phoenix's track" has to mean the one with the volcano and the dragon,
not the second of three. It also leaves players enough time to learn every track.

| Glider | Home track |
|---|---|
| Arctic Eagle | Blizzard Peak |
| Night Raven | Dark Abyss |
| Raging Phoenix | Ember Caldera |
| Sparking Kestrel | Stormglass Reach |
| Phantom Crane | Blacklight Veil |
| Valkyrie Swan | Glory's Ascent |

### Complexity

Tracks get more complex from cup to cup, in the order they are designed: each new one is a bit more challenging than those
before. Within a cup, they are sorted from gentle to hard. Cups may overlap, so the last track of one can be harder than the
first of the next.

The Tropo Cup already has loops, vertical dives, and roads that are upside down, so spectacle alone doesn't make a later
track harder. What does is asking more of the player: narrower roads, missing rails, combined hazards, riskier shortcuts, and
less room to recharge.

### The Blitz Cup

The finale, with the hardest tracks in the game. All of them are new: one per faction that shows it at full force, and
probably a bonus track that brings all five factions together, so that this cup has six races like the others. None of them
is the home of a single glider.

## Difficulty

Every cup can be raced on **Easy**, **Normal**, and **Hard**. The difficulty only changes the other racers: their pace, how many
mistakes they make, and how aggressive they are. Tracks and hazards stay the same, so what players learn on Easy still counts
on Hard.

### The rival

Every cup has one rival: the strongest opponent in all of its races, marked on the HUD. It is drawn when the cup starts, from
the gliders of the host faction, but never the player's own. In the Blitz Cup, it can come from any faction.

There is only one, because a different favorite on every track would take points off the others, and nobody would be left to
fight for the cup. Everyone else drives equally well, apart from some random variation. No glider gets help on its home track:
its stats suit it there, and that is enough.

## Unlocking

Players start with the six Talon gliders and the Tropo Cup, on Easy and Normal. The first three places of a cup win a trophy, and
a better trophy includes what the lesser ones unlock:

| Trophy | Unlocks | In the Tropo Cup |
|---|---|---|
| **Bronze** | The next cup | The Strato Cup |
| **Silver** | The gliders of the next faction | The six gliders of Lucrum Dynamics |
| **Gold**, on Normal | Hard, for this cup | The Tropo Cup on Hard |

Bronze and silver count on any difficulty. Silver comes in time to race the next cup with the gliders of its host, and bronze is
enough to go on without them.

```mermaid
flowchart LR
  Tropo[Tropo Cup] -->|bronze| Strato[Strato Cup] -->|bronze| Meso[Meso Cup] -->|bronze| Thermo[Thermo Cup] -->|bronze| Exo[Exo Cup]
  Exo -->|bronze in all five| Blitz[Blitz Cup]
```

No faction follows the Exo Cup and the Blitz Cup, so silver unlocks something special there instead.

New gliders are different, not stronger: their [stats](stats.md) are balanced. An option unlocks everything at once.

## Order of work

1. Opponents, including the rival. The difficulties and the cups depend on them.
2. The complete Tropo Cup, to find out whether six races are a good length, and whether the tracks work with about 20 gliders.
3. The tracks of the Strato Cup.

## Open questions

- The order of the tracks in the Tropo Cup, and whether its hardest spots should be softened for an entry-level cup.
- How a cup is scored, and what happens when a glider is destroyed.
- When tracks become available outside of their cup.
- Whether the Blitz Cup gets its bonus track, and what a track of all factions looks like.
- What silver unlocks in the Exo Cup and in the Blitz Cup.
