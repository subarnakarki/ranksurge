"""Paint skin-coloured hair tips dark: thin slivers on the head that touch dark hair. For pale skin and dark hair only.

usage: python paint_hair_slivers.py <in.glb> <base.jpg> <out.jpg> <thickness in metres, about 0.012> <mark|paint>

"mark" colours the finds magenta: look at that first, because too thick a setting takes the ears (0.02 did on Kai).
The GLB must share the texture's layout. Needs bpy 4.2 (pip), scipy and pillow.
"""
import sys

import bpy
import numpy as np
from PIL import Image
from mathutils import Vector
from mathutils.bvhtree import BVHTree
from scipy.spatial import cKDTree
glb,src,out,thin,mode=sys.argv[1:6]; thin=float(thin)
bpy.ops.wm.read_factory_settings(use_empty=True); bpy.ops.import_scene.gltf(filepath=glb)
o=next(x for x in bpy.data.objects if x.type=='MESH'); me=o.data; M=np.array(o.matrix_world)
co=np.array([v.co[:] for v in me.vertices])@M[:3,:3].T+M[:3,3]
me.calc_loop_triangles(); T=np.array([t.vertices[:] for t in me.loop_triangles]); L=np.array([t.loops[:] for t in me.loop_triangles])
uv=np.array([u.uv[:] for u in me.uv_layers.active.data])[L]
im=Image.open(src).convert('RGB'); a=np.asarray(im).astype(float)/255; h,w=a.shape[:2]
C=co[T]; at=C.mean(1); top=co[:,2].max(); H=np.ptp(co[:,2])
n=np.cross(C[:,1]-C[:,0],C[:,2]-C[:,0]); n/=np.maximum(np.linalg.norm(n,axis=1),1e-12)[:,None]
b=np.array([[.6,.2,.2],[.2,.6,.2],[.2,.2,.6],[.34,.33,.33]]); p=np.einsum('sk,tkd->tsd',b,uv)
S=a[np.clip(((1-p[...,1])*h).astype(int),0,h-1),np.clip((p[...,0]*w).astype(int),0,w-1)]; col=S.mean(1)
head=at[:,2]>top-.15*H
skin=head&(S.max(2).max(1)>.45)&(col[:,0]>col[:,2]*1.05)&(col[:,2]>.22)
hair=head&(col.max(1)<.2)
bvh=BVHTree.FromPolygons([tuple(x) for x in co],[tuple(t) for t in T])
th=np.full(len(T),9.)
for i in np.flatnonzero(skin):
    d=Vector(-n[i]); hit=bvh.ray_cast(Vector(at[i])+d*1e-4,d)
    if hit[0] is not None: th[i]=hit[3]
if not hair.any():
    sys.exit('no dark hair found on the head')
tree=cKDTree(at[hair]); near,who=tree.query(at,k=6)
pick=skin&(th<thin)&(near[:,0]<.022)
print('skin',skin.sum(),'thin',(skin&(th<thin)).sum(),'pick',pick.sum())
for i in np.flatnonzero(pick):
    c=(1,0,1) if mode=='mark' else np.median(col[hair][who[i]],0)
    q=np.c_[uv[i][:,0]*w,(1-uv[i][:,1])*h]; lo=np.floor(q.min(0)-1).astype(int); hi=np.ceil(q.max(0)+1).astype(int)
    y,x=np.mgrid[max(lo[1],0):min(hi[1]+1,h),max(lo[0],0):min(hi[0]+1,w)]
    A=np.linalg.pinv(np.r_[q.T,np.ones((1,3))]); bc=A@np.stack([x.ravel()+.5,y.ravel()+.5,np.ones(x.size)])
    m=(bc.min(0)>-.25); a[y.ravel()[m],x.ravel()[m]]=c
Image.fromarray((a*255+.5).astype(np.uint8)).save(out,quality=92)
