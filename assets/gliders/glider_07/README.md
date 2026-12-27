# Glider 07: Money Maker

| File | Contents |
|---|---|
| `glider_07.glb` | Game model (LOD0): `Glider_07_Body`, `Glider_07_Canopy`, sockets, embedded 4K PBR textures |
| `glider_07_lod1.glb`, `glider_07_lod2.glb` | Lower LODs. Same UVs, no materials: assign the two LOD0 materials |
| `glider_07_collision.glb` | Four convex hulls (`UCX_` prefix): fuselage, left/right fender, wings with silver trim |
| `glider_07.blend` | Editable scene with all of the above |
| `textures/` | Base colour, normal (OpenGL, +Y), ORM (R = AO, G = roughness, B = metallic), emissive |
| `source/` | The shape (`geometry.py`) and the livery (`paint.py`). `../source/build.sh 07 [resolution]` generates everything from them and overwrites the files above, including manual edits to the `.blend` |

A luxury cruiser in dark green lacquer and polished silver: an upright grille, a long hood with a winged coin on it,
pontoon fenders that hide the engines, and tail fins. The paint is engraved like a banknote. The cockpit has tan leather
and walnut, and the sticker on the back says that the owner's other glider is a yacht.

**Conventions:** metres. Nose points to -Y in Blender and +Z in glTF. Origin is the approximate centre of mass; the
lowest point is 0.39 m below it. `_L` is the pilot's left.

**Sockets** (empty nodes; glTF local +Z is the thrust direction): `Socket_Jet_L/R/C` for exhaust VFX,
`Socket_Pad_*` for hover rays/VFX, `Socket_Pilot_Eye` for a cockpit camera (looks along +Z).

**Emissive:** jets are unlit. The tail lamps, a line along each fender, the slots on the back, the hover-pad rings, and the
cockpit displays glow. Set the material's emissive strength to 0 for a fully powered-down look.
