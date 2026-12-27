# Glider 02: Night Raven

| File | Contents |
|---|---|
| `glider_02.glb` | Game model (LOD0): `Glider_02_Body`, `Glider_02_Canopy`, sockets, embedded 4K PBR textures |
| `glider_02_lod1.glb`, `glider_02_lod2.glb` | Lower LODs. Same UVs, no materials: assign the two LOD0 materials |
| `glider_02_collision.glb` | Four convex hulls (`UCX_` prefix): fuselage, left/right nacelle, wing |
| `glider_02.blend` | Editable scene with all of the above |
| `textures/` | Base colour, normal (OpenGL, +Y), ORM (R = AO, G = roughness, B = metallic), emissive |
| `source/` | The shape (`geometry.py`) and the livery (`paint.py`). `../source/build.sh 02 [resolution]` generates everything from them and overwrites the files above, including manual edits to the `.blend` |

A raven in black and dark teal: a curved beak with eyes behind it, wings made of four feathers each, a spread tail, and one
oversized engine for the turbo.

**Conventions:** metres. Nose points to -Y in Blender and +Z in glTF. Origin is the approximate centre of mass; the
lowest point is 0.39 m below it. `_L` is the pilot's left.

**Sockets** (empty nodes; glTF local +Z is the thrust direction): `Socket_Jet_L/R/C` for exhaust VFX,
`Socket_Pad_*` for hover rays/VFX, `Socket_Pilot_Eye` for a cockpit camera (looks along +Z).

**Emissive:** jets are unlit. Only the eyes, the light strips, the hover-pad rings, and the cockpit displays glow; set the material's emissive
strength to 0 for a fully powered-down look.
