#!/bin/bash
# build.sh <site dir> <hunter ids...>: put changed hunters into a copy of the preview site.
# Needs: bpy 4.2, pillow, and npm i acorn @gltf-transform/core @gltf-transform/extensions @gltf-transform/functions
# in the folder you run it from.
set -e
P=$(cd "$(dirname "$0")" && pwd); M=$P/../../unity/Assets/Ranksurge/Models; site=$1; shift
mkdir -p "$site/m" build/raw; cp "$P/index.html" "$P/fx_runtime.js" "$site/"
node "$P/fx_port.mjs" "$site/fx_game.js" build/skills.json
[ -d node_modules ] && cp "$P/shrink_glb.mjs" build/
for h in "$@"; do python "$P/fbx_to_glb.py" "$M" build/raw m "$h" && node build/shrink_glb.mjs build/raw "$site/m" "$h"; done
