#!/usr/bin/env bash
# Rebuilds glider_01 from source. Usage: ./build.sh [texture_resolution=4096]
# Needs Blender 5.x and python3 with numpy + Pillow.
set -euo pipefail
cd "$(dirname "$0")"; RES=${1:-4096}; OUT=$(realpath ..); WORK=$(mktemp -d); trap 'rm -rf "$WORK"' EXIT
blender -b --python-exit-code 1 -P bake.py -- "$WORK" "$RES"
python3 paint.py "$WORK" "$OUT/textures"
blender -b --python-exit-code 1 -P assemble.py -- "$WORK" "$OUT"
