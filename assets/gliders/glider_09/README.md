# Glider 09: LD-900

| File | Contents |
|---|---|
| `glider_09.glb` | Game model (LOD0): `Glider_09_Body`, `Glider_09_Canopy`, sockets, embedded 4K PBR textures |
| `glider_09_lod1.glb`, `glider_09_lod2.glb` | Lower LODs. Same UVs, no materials: assign the two LOD0 materials |
| `glider_09_collision.glb` | Four convex hulls (`UCX_` prefix): fuselage, left/right engine, wings |
| `glider_09.blend` | Editable scene with all of the above |
| `textures/` | Base colour, normal (OpenGL, +Y), ORM (R = AO, G = roughness, B = metallic), emissive |
| `source/` | The shape (`ld900.py`) and the livery (`ld900_livery.py`), which glider 10 uses too, and the two scripts that ask for the white version. `../source/build.sh 09 [resolution]` generates everything from them and overwrites the files above, including manual edits to the `.blend` |

A parody of a certain kind of consumer electronics: a white body without visible screws, a band of metal around it, buttons
on the side, a camera that sticks out, and engines like a pair of earbuds, each with its own cable. The battery on its back
is nearly empty. Nothing on it is copied: the logo is Lucrum's coin, the camera plate has a single lens in the middle, and
there are no real names. Keep it that way.

**Conventions:** metres. Nose points to -Y in Blender and +Z in glTF. Origin is the approximate centre of mass; the
lowest point is 0.39 m below it. `_L` is the pilot's left.

**Sockets** (empty nodes; glTF local +Z is the thrust direction): `Socket_Jet_L/R` for exhaust VFX,
`Socket_Pad_*` for hover rays/VFX, `Socket_Pilot_Eye` for a cockpit camera (looks along +Z).

**Emissive:** jets are unlit. The line at the front, a dot on each engine, the wing tips, the last bit of the battery, the light next to the camera in
front of the windscreen, the hover-pad rings, and the cockpit displays glow. Set the material's emissive strength to 0 for a fully powered-down look.
