# Lantern Plaza tools

Blender scripts behind the Lantern Plaza home ([plan](../../plans/2026-12-17-lantern-plaza-3d.md)).
They need Blender 5.x as a Python module (`pip install bpy` in a Python 3.13 venv) plus numpy and Pillow.
Working files (`plaza.blend`, renders) go to `tools/plaza/work/`, or `$PLAZA_WORK`, and are not committed.

| Step | Command | Makes |
|---|---|---|
| 1. Build the square | `python build.py` | `work/plaza.blend`: the square, the four starter hunters, lights, cameras, skyline |
| 2. Preview renders | `python render.py -- cam_eye,cam_right,cam_top,cam_left,cam_back 0.75 40` | the five reference views with the painterly finish |
| 3. Bake for the game | `python export_unity.py -- OUTDIR 2048 2048 96` | `plaza.bytes` and the three atlases `plaza-ground/core/ring.png` |
| 4. Paint the sky ring | `python make_sky.py ../../plans/art/lantern-plaza skyline_north.png OUTDIR/plaza-sky.png` | `plaza-sky.png` |
| 5. Check the bake | `python view_baked.py -- OUTDIR check.png eye` | the baked square read back from `plaza.bytes`, unlit |

Copy `plaza.bytes`, the three atlases and `plaza-sky.png` to `unity/Assets/Resources/Models/Hometown/`.
The game reads them in `Arena.BuildPlaza` (`ArenaPlaza.cs`); the file format is in `Core/PlazaMesh.cs`.

What the bake does: drops the team, cameras, the far skyline, the sea and the searchlight beams; clips the
square to x -62..62, y -46..62 (Blender metres, team at the origin); turns face normals outward and gives
open pieces such as banners a back side, since a bake lights a face only from the side it faces; joins the
square into three objects (the cobbles round the team, the rest of the square, the outer town), keeping
object-space texture patterns through stored attributes; bakes light and colour with Cycles; then tone maps,
brushes (Kuwahara) and grades each atlas like the preview renders' compositor.
