#!/usr/bin/env bash
# Rebuilds a glider from source. Usage: ./build.sh <glider, e.g. 01> [texture_resolution=4096]
# Needs Blender 5.x and python3 with numpy + Pillow.
set -euo pipefail
cd "$(dirname "$0")"; OUT=$(realpath "../glider_$1"); RES=${2:-4096}; WORK=$(mktemp -d); trap 'rm -rf "$WORK"' EXIT
blender -b --python-exit-code 1 -P bake.py -- "$WORK" "$RES" "$OUT"
PYTHONPATH=. python3 "$OUT/source/paint.py" "$WORK" "$OUT"
blender -b --python-exit-code 1 -P assemble.py -- "$WORK" "$OUT"
