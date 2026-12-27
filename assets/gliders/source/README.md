# Building the gliders

`./build.sh <number> [texture_resolution]` generates a glider's models and textures, e.g. `./build.sh 02 4096`. It needs
Blender 5.x, and python3 with numpy and Pillow. Glider 05 also needs the Noto CJK fonts for its Japanese characters, and
glider 06 needs Noto Sans Runic for its runes. A low resolution like 1024 is good enough to judge changes.

```mermaid
flowchart LR
  Geometry[glider_NN/source/geometry.py] --> Bake[bake.py: mesh, UVs, data maps]
  Modelling[modelling.py: hull, cockpit, jets, pads] --> Geometry
  Bake --> Paint[glider_NN/source/paint.py: livery]
  Painting[painting.py: decals, panel lines, machinery, wear] --> Paint
  Paint --> Assemble[assemble.py: materials, LODs, collision, sockets]
  Bake --> Assemble
  Assemble --> Glb[glider_NN.glb]
```

`blender -b -P preview.py -- ../glider_02 ../glider_02/previews front rear under cockpit chase` renders the finished model.

A new glider needs a folder `glider_NN` with these two scripts, and an entry in `GliderRoster`. Its `SOCKETS` have to
include `Socket_Jet_*` and `Socket_Pad_*`, or it has no flames and pad lights in the game; an optional fourth number scales
them. A glider made of flat plates can lower `SHARP_ANGLE` (degrees, 38 by default), above which an edge stays hard.
