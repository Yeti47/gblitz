# Glider 10: LD-900 Premium Pro

| File | Contents |
|---|---|
| `glider_10.glb` | Game model (LOD0): `Glider_10_Body`, `Glider_10_Canopy`, sockets, embedded 4K PBR textures |
| `glider_10_lod1.glb`, `glider_10_lod2.glb` | Lower LODs. Same UVs, no materials: assign the two LOD0 materials |
| `glider_10_collision.glb` | Four convex hulls (`UCX_` prefix): fuselage, left/right engine, wings |
| `glider_10.blend` | Editable scene with all of the above |
| `textures/` | Base colour, normal (OpenGL, +Y), ORM (R = AO, G = roughness, B = metallic), emissive |
| `source/` | Two short scripts that ask for the expensive version. The shape and the livery are those of [glider 09](../glider_09/README.md), in its `source/` folder. `../source/build.sh 10 [resolution]` generates everything from them and overwrites the files above, including manual edits to the `.blend` |

The LD-900 again, for more money: black instead of white, gold instead of aluminium, a third engine, small wings at the
front, bigger fins, more buttons, and nine cameras instead of one. It has no cables, because wireless costs extra, and its
battery is full. As with the LD-900, nothing on it is copied from a real product.

**Conventions:** metres. Nose points to -Y in Blender and +Z in glTF. Origin is the approximate centre of mass; the
lowest point is 0.39 m below it. `_L` is the pilot's left.

**Sockets** (empty nodes; glTF local +Z is the thrust direction): `Socket_Jet_L/R/C` for exhaust VFX,
`Socket_Pad_*` for hover rays/VFX, `Socket_Pilot_Eye` for a cockpit camera (looks along +Z).

**Emissive:** jets are unlit. The line at the front, a dot on each engine, the wing tips, the battery, the light next to the camera in front of the
windscreen, the hover-pad rings, and the cockpit displays glow. Set the material's emissive strength to 0 for a fully powered-down look.
