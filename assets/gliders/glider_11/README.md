# Glider 11: Union Buster

| File | Contents |
|---|---|
| `glider_11.glb` | Game model (LOD0): `Glider_11_Body`, `Glider_11_Canopy`, sockets, embedded 4K PBR textures |
| `glider_11_lod1.glb`, `glider_11_lod2.glb` | Lower LODs. Same UVs, no materials: assign the two LOD0 materials |
| `glider_11_collision.glb` | Four convex hulls (`UCX_` prefix): hull, left/right fender with skirt, blade and wheels |
| `glider_11.blend` | Editable scene with all of the above |
| `textures/` | Base colour, normal (OpenGL, +Y), ORM (R = AO, G = roughness, B = metallic), emissive |
| `source/` | The shape (`geometry.py`) and the livery (`paint.py`). `../source/build.sh 11 [resolution]` generates everything from them and overwrites the files above, including manual edits to the `.blend` |

A tank that works for a department of human resources, and a parody of how some companies treat people who organize. The
cannons fire pink slips, the box for suggestions has a shredder in it, the open door is barred, and the signs painted on its
sides count the pickets it has cleared away. The blade in front says "Your opinion matters". The tracks never touch the
ground; the pads below them do the work. It names no real company or agency, and it should stay that way.

The camouflage is made of straight splinters in shades of blue, and the darkest one has pinstripes, like a suit. Every letter
has a dark rim, since the pattern would hide it otherwise.

**Conventions:** metres. Nose points to -Y in Blender and +Z in glTF. Origin is the approximate centre of mass; the
lowest point is 0.39 m below it. `_L` is the pilot's left.

**Sockets** (empty nodes; glTF local +Z is the thrust direction): `Socket_Jet_L/R/C` for exhaust VFX,
`Socket_Pad_*` for hover rays/VFX, `Socket_Pilot_Eye` for a cockpit camera (looks along +Z).

**Emissive:** jets are unlit. The light bar on the turret, the headlamps, the red dot in the camera dome, the hover-pad rings,
and the cockpit displays glow. Set the material's emissive strength to 0 for a fully powered-down look.
