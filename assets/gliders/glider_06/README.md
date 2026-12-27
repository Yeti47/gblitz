# Glider 06: Valkyrie Swan

| File | Contents |
|---|---|
| `glider_06.glb` | Game model (LOD0): `Glider_06_Body`, `Glider_06_Canopy`, sockets, embedded 4K PBR textures |
| `glider_06_lod1.glb`, `glider_06_lod2.glb` | Lower LODs. Same UVs, no materials: assign the two LOD0 materials |
| `glider_06_collision.glb` | Four convex hulls (`UCX_` prefix): fuselage, left/right nacelle, wings with spears |
| `glider_06.blend` | Editable scene with all of the above |
| `textures/` | Base colour, normal (OpenGL, +Y), ORM (R = AO, G = roughness, B = metallic), emissive |
| `source/` | The shape (`geometry.py`) and the livery (`paint.py`). `../source/build.sh 06 [resolution]` generates everything from them and overwrites the files above, including manual edits to the `.blend` |

A swan as a valkyrie: a neck like the prow of a longship, arched wings of single feathers, spears that run through the
engines, a row of round shields, and the wings of a helmet. Mother-of-pearl and gold, with braided knotwork. The runes on
its back (Younger Futhark, ᚢᛅᛚᚴᚢᚱᛁᛅ) spell "ualkuria": valkyrie.

**Conventions:** metres. Nose points to -Y in Blender and +Z in glTF. Origin is the approximate centre of mass; the
lowest point is 0.39 m below it. `_L` is the pilot's left.

**Sockets** (empty nodes; glTF local +Z is the thrust direction): `Socket_Jet_L/R/C` for exhaust VFX,
`Socket_Pad_*` for hover rays/VFX, `Socket_Pilot_Eye` for a cockpit camera (looks along +Z).

**Emissive:** jets are unlit. The eyes, a gem on the head, the runes, the tips of the spears and the feathers, the rings
around the engines, the hover-pad rings, and the cockpit displays glow. The undersides of the feathers glow softly, as if
light came through. Set the material's emissive strength to 0 for a fully powered-down look.
