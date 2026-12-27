# Glider 05: Phantom Crane

| File | Contents |
|---|---|
| `glider_05.glb` | Game model (LOD0): `Glider_05_Body`, `Glider_05_Canopy`, sockets, embedded 4K PBR textures |
| `glider_05_lod1.glb`, `glider_05_lod2.glb` | Lower LODs. Same UVs, no materials: assign the two LOD0 materials |
| `glider_05_collision.glb` | Four convex hulls (`UCX_` prefix): fuselage, left/right nacelle, wings with canards |
| `glider_05.blend` | Editable scene with all of the above |
| `textures/` | Base colour, normal (OpenGL, +Y), ORM (R = AO, G = roughness, B = metallic), emissive |
| `source/` | The shape (`geometry.py`) and the livery (`paint.py`). `../source/build.sh 05 [resolution]` generates everything from them and overwrites the files above, including manual edits to the `.blend` |

A crane out of a Japanese ghost story: a slender neck and beak, sickles for wings that hook forwards, two blades that form
a moon ring, and a folding fan for a tail. Iridescent metal from blue to purple, with seigaiha waves, blades that show the
temper line of a katana, and the characters 幻鶴 ("phantom crane") on its back.

**Conventions:** metres. Nose points to -Y in Blender and +Z in glTF. Origin is the approximate centre of mass; the
lowest point is 0.39 m below it. `_L` is the pilot's left.

**Sockets** (empty nodes; glTF local +Z is the thrust direction): `Socket_Jet_L/R` for exhaust VFX,
`Socket_Pad_*` for hover rays/VFX, `Socket_Pilot_Eye` for a cockpit camera (looks along +Z).

**Emissive:** jets are unlit. Only the eyes, the crown, the characters, the slots along the neck, the edges and tips of
the blades, the moon on the fan, the rings around the engines, the hover-pad rings, and the cockpit displays glow; set
the material's emissive strength to 0 for a fully powered-down look.
