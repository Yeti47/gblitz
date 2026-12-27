# Glider 08: The Mecha Rig

| File | Contents |
|---|---|
| `glider_08.glb` | Game model (LOD0): `Glider_08_Body`, `Glider_08_Canopy`, sockets, embedded 4K PBR textures |
| `glider_08_lod1.glb`, `glider_08_lod2.glb` | Lower LODs. Same UVs, no materials: assign the two LOD0 materials |
| `glider_08_collision.glb` | Four convex hulls (`UCX_` prefix): fuselage, left/right engine with arm, wings with the lower grid fins |
| `glider_08.blend` | Editable scene with all of the above |
| `textures/` | Base colour, normal (OpenGL, +Y), ORM (R = AO, G = roughness, B = metallic), emissive |
| `source/` | The shape (`geometry.py`) and the livery (`paint.py`). `../source/build.sh 08 [resolution]` generates everything from them and overwrites the files above, including manual edits to the `.blend` |

A parody of a certain angular electric truck, and of the promises that came with it. It shares the idea with the original
(flat plates of bare steel, and a line of light at the front), but not its shape: this one has a robot's arms, a kink in
the hood, open sails behind the cab, a rocket's grid fins and nozzles, and exhaust stacks for a motor that has no exhaust.
It carries no real names or logos. The window with the cracks is the one that says "shatterproof".

**Conventions:** metres. Nose points to -Y in Blender and +Z in glTF. Origin is the approximate centre of mass; the
lowest point is 0.39 m below it. `_L` is the pilot's left.

**Sockets** (empty nodes; glTF local +Z is the thrust direction): `Socket_Jet_L/R/C` for exhaust VFX,
`Socket_Pad_*` for hover rays/VFX, `Socket_Pilot_Eye` for a cockpit camera (looks along +Z).

**Emissive:** jets are unlit. The visor (one segment has failed), the lamps on the roof, the hover-pad rings, and the cockpit
displays glow, and the cracks in the window catch some light. Set the material's emissive strength to 0 for a fully powered-down look.
