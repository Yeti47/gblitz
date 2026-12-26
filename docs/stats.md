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
