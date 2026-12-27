# Glider 03: Raging Phoenix

| File | Contents |
|---|---|
| `glider_03.glb` | Game model (LOD0): `Glider_03_Body`, `Glider_03_Canopy`, sockets, embedded 4K PBR textures |
| `glider_03_lod1.glb`, `glider_03_lod2.glb` | Lower LODs. Same UVs, no materials: assign the two LOD0 materials |
| `glider_03_collision.glb` | Four convex hulls (`UCX_` prefix): fuselage, left/right nacelle, wing |
| `glider_03.blend` | Editable scene with all of the above |
| `textures/` | Base colour, normal (OpenGL, +Y), ORM (R = AO, G = roughness, B = metallic), emissive |
| `source/` | The shape (`geometry.py`) and the livery (`paint.py`). `../source/build.sh 03 [resolution]` generates everything from them and overwrites the files above, including manual edits to the `.blend` |

A phoenix on fire, from a golden beak over crimson to charred engines: wings of three rising flames each, a crest on its
back, and a cluster of two large engines with a smaller one above them.

**Conventions:** metres. Nose points to -Y in Blender and +Z in glTF. Origin is the approximate centre of mass; the
lowest point is 0.39 m below it. `_L` is the pilot's left.

**Sockets** (empty nodes; glTF local +Z is the thrust direction): `Socket_Jet_L/R/C` for exhaust VFX,
`Socket_Pad_*` for hover rays/VFX, `Socket_Pilot_Eye` for a cockpit camera (looks along +Z).

**Emissive:** jets are unlit. Only the eyes, the wing tips, the embers on the engines, the light strips, the hover-pad rings, and the cockpit displays glow; set the material's emissive
strength to 0 for a fully powered-down look.
