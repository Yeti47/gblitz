# Glider 04: Sparking Kestrel

| File | Contents |
|---|---|
| `glider_04.glb` | Game model (LOD0): `Glider_04_Body`, `Glider_04_Canopy`, sockets, embedded 4K PBR textures |
| `glider_04_lod1.glb`, `glider_04_lod2.glb` | Lower LODs. Same UVs, no materials: assign the two LOD0 materials |
| `glider_04_collision.glb` | Four convex hulls (`UCX_` prefix): fuselage, left/right pair of engines, wing |
| `glider_04.blend` | Editable scene with all of the above |
| `textures/` | Base colour, normal (OpenGL, +Y), ORM (R = AO, G = roughness, B = metallic), emissive |
| `source/` | The shape (`geometry.py`) and the livery (`paint.py`). `../source/build.sh 04 [resolution]` generates everything from them and overwrites the files above, including manual edits to the `.blend` |

A kestrel in a thunderstorm: a short falcon's head with the species' dark stripe below its eyes, wings and fins shaped
like lightning bolts, a jagged tail fan, and four engines arranged in an X. Violet storm clouds and electric yellow.

**Conventions:** metres. Nose points to -Y in Blender and +Z in glTF. Origin is the approximate centre of mass; the
lowest point is 0.39 m below it. `_L` is the pilot's left.

**Sockets** (empty nodes; glTF local +Z is the thrust direction): `Socket_Jet_L/R` (lower) and `Socket_Jet_UL/UR` (upper) for exhaust VFX,
`Socket_Pad_*` for hover rays/VFX, `Socket_Pilot_Eye` for a cockpit camera (looks along +Z).

**Emissive:** jets are unlit. Only the eyes, the lightning, the cores and tips of the wings, the rings around the engines, the light strips, the
hover-pad rings, and the cockpit displays glow; set the material's emissive
strength to 0 for a fully powered-down look.
