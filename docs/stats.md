## Stats

- **Durability:** How much damage the machine can take.
- **Acceleration:** The rate at which the vehicle gains speed.
- **Max Speed:** The maximum speed the vehicle can reach.
- **Grip:** How well the vehicle controls on the ground.
- **Aerodynamics:** How well the vehicle controls mid-air.
- **Turbo:** How efficient the turbo thrusters are. A good turbo stat provides stronger turbo boosts at lower health cost.

## Stat Relations

Each stat affects 3 "opposing" stats. One directly opposing stat at full weight, and 2 adjacent ones at half weight.

![Stat-Hexagon](./stats.svg)

The above hexagon visualizes the relationship between stats. For example: Increasing durability decreases aerodynamics at full weight, while also decreasing Acceleration and Turbo at half weight. Increasing Max Speed decreases Acceleration at full weight and Grip and Aerodynamics at half weight.

Full weight is half a point for every point gained, half weight a quarter. What a stat gains is therefore exactly what the other three lose together, and the sum of all stats never changes. Lowering a stat works the same way in reverse.

| Change | Opposite (full weight) | Its neighbors (half weight) |
| --- | --- | --- |
| Durability +1 | Aerodynamics −½ | Acceleration −¼, Turbo −¼ |
| Max Speed +1 | Acceleration −½ | Grip −¼, Aerodynamics −¼ |
| Turbo +1 | Grip −½ | Durability −¼, Acceleration −¼ |
| Aerodynamics +1 | Durability −½ | Grip −¼, Max Speed −¼ |
| Acceleration +1 | Max Speed −½ | Durability −¼, Turbo −¼ |
| Grip +1 | Turbo −½ | Max Speed −¼, Aerodynamics −¼ |

## What a Point Does

Every stat goes from 0 to 10, and 5 is average. Each point changes these values by a fixed percentage of what they were one point before:

| Stat | Per point |
| --- | --- |
| Durability | 12% more damage until destroyed |
| Acceleration | 11% more acceleration |
| Max Speed | 1% more top speed |
| Grip | 3.5% faster turning, 7% more grip (also in a slide), 4% stronger brakes |
| Aerodynamics | In the air: 7% faster turning, 7% more grip, 5% more thrust, 6% more hover time, 6% less speed lost with the nose up |
| Turbo | 5% stronger boost, 8% less health per boost |

The percentages differ because the values matter differently: at full speed most of the time, 1% of top speed saves about as much time as 11% of acceleration. They are defined in `GliderStats.ToTuning`.

## Gliders

The stats of every glider add up to 30.

| | Durability | Max Speed | Turbo | Aerodynamics | Acceleration | Grip |
| --- | --- | --- | --- | --- | --- | --- |
| Arctic Eagle | 5 | 5 | 5 | 5 | 5 | 5 |
| Night Raven | 2 | 2 | 6.5 | 7 | 6 | 6.5 |
| Raging Phoenix | 5.5 | 8 | 6.5 | 3 | 2.5 | 4.5 |
| Sparking Kestrel | 4 | 6 | 8 | 2 | 7 | 3 |
| Phantom Crane | 6 | 3 | 4 | 3 | 6 | 8 |
| Valkyrie Swan | 8 | 4 | 3 | 7 | 4 | 4 |
| Money Maker | 4 | 7.5 | 7.5 | 2 | 4 | 5 |
| The Mecha Rig | 1 | 4.5 | 6.5 | 8 | 6 | 4 |
| LD-900 | 4 | 6 | 7.5 | 4.5 | 4 | 4 |
| LD-900 Premium Pro | 5 | 7 | 7 | 3 | 3 | 5 |
| Union Buster | 9 | 4 | 6 | 1.5 | 2.5 | 7 |
| Pump & Dump | 3.5 | 2 | 5 | 5.5 | 8 | 6 |

They are defined in `GliderRoster`.

## Tuning Limit

Tuning can move a stat at most 2 points away from the glider's own value. This also applies to stats that pay for others, so a glider always keeps its character. In the game, every step changes a stat by half a point.

If one of the opposing stats is already at its limit, the other opposing stats take over its share: first the opposite, then its neighbors in equal parts. A stat can therefore always be changed until it reaches its own limit, and the sum still never changes. Example: with the Raging Phoenix's Acceleration at its maximum of 4.5, lowering Max Speed raises only Grip and Aerodynamics.

A stat can't go below 0 or above 10 either. The Mecha Rig, with a Durability of 1, can therefore lose only one point of it, and the Union Buster, with 9, can gain only one. That is also the one exception to the rule above: it has less to give than the other gliders, so after a lot of tuning, all three opposing stats can be at their limits before the stat itself is.

The `--tune` option is stricter: it doesn't redistribute anything and reports an error if any stat ends up beyond its limit.
