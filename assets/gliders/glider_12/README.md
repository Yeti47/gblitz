# Glider 12: Pump & Dump

| File | Contents |
|---|---|
| `glider_12.glb` | Game model (LOD0): `Glider_12_Body`, `Glider_12_Canopy`, sockets, embedded 4K PBR textures |
| `glider_12_lod1.glb`, `glider_12_lod2.glb` | Lower LODs. Same UVs, no materials: assign the two LOD0 materials |
| `glider_12_collision.glb` | Four convex hulls (`UCX_` prefix): hull with booster, left/right stacks of coins, wings with horns and needle |
| `glider_12.blend` | Editable scene with all of the above |
| `textures/` | Base colour, normal (OpenGL, +Y), ORM (R = AO, G = roughness, B = metallic), emissive |
| `source/` | The shape (`geometry.py`) and the livery (`paint.py`). `../source/build.sh 12 [resolution]` generates everything from them and overwrites the files above, including manual edits to the `.blend` |

A dart from the stock market, in bronze and orange, with one booster that is much too large for it. Seen from behind, the
displays in the wings are one chart: the price climbs on the left wing (PUMP), collapses on the right one (DUMP), and
bounces once on its way down. The flights tell the same story as a line. In front are the horns of a bull; the bear has only left
its scratches on the booster. The pads hang below stacks of coins, the opening bell is right behind the pilot, and the golden
parachute is for executives only.

The names on the ticker around the booster are not companies, and the coins show nothing but an arrow. Real companies, ticker
symbols, and currencies don't belong here.

The prices are `OPENING` and `PRICES` in `paint.py`.

**Conventions:** metres. Nose points to -Y in Blender and +Z in glTF. Origin is the approximate centre of mass; the
lowest point is 0.39 m below it. `_L` is the pilot's left.

**Sockets** (empty nodes; glTF local +Z is the thrust direction): `Socket_Jet_C` for exhaust VFX, `Socket_Pad_*` for hover
rays/VFX, `Socket_Pilot_Eye` for a cockpit camera (looks along +Z).

**Emissive:** the jet is unlit. The charts on the wings and flights, the ticker, the throat of the booster, the hover-pad
rings, and the cockpit displays glow. Set the material's emissive strength to 0 for a fully powered-down look.
