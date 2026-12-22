# Agent tools

Scripts agents wrote while working on Rank Surge, kept so the next agent can reuse them. None of them needs Unity
or a Blender install. Blender pipeline scripts for importing and repairing models are in `tools/models/`.

Set up once: `npm install` here, and `pip install -r requirements.txt` for the Python tools (`bpy` needs the Python
version its current release targets). The Node tools also need Playwright with Chromium.

| Tool | What it does |
|---|---|
| `fbx-to-glb.js <out-dir> <fbx>...` | Converts game FBX files to GLB and prints meshes, clips and bind size |
| `bone-axes.js <fbx> [bone] [clips]` | Measures the skin around a bone and which way the body faces in its axes, for placing props |
| `build-monster-viewer.js <out-dir>` | Builds the interactive 3D monster viewer page. Add monsters and props in `monster-viewer/index.html` |
| `shoot-monsters.js <viewer-dir> <out-dir> <monsters> [clips]` | Screenshots poses from a built viewer |
| `contact-sheet.py <out.png> <columns> <image>...` | Tiles images into one sheet |
| `repaint_rivetling.py <grey.jpg> <out.jpg>` | Repainted the Rivetling's grey texture to blue steel (already applied, 2026-12-22) |
| `make_strongbox_shield.py <out-dir>` | Generates the Strongbox Brute's shield prop and texture |

`lib.js` is the shared local server and headless three.js page. The viewer attaches props the way
`MonsterModel3D.AttachProps` does, but its lighting is not the game's: its pictures are previews, not the in-engine
screenshots a merge needs.
