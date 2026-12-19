"""Sweep the home camera (HometownLayout.MaxDistanceAt) round the baked square and list close calls.

python camera_sweep.py ../../unity/Assets/Resources/Models/Hometown/plaza.bytes
Set R="East,West,North,South,StreetHalfWidth,StreetReach,Wide,NorthEast,NorthWest" to try other limits.
Thin props (lantern strings, lamp posts) show up too; buildings should not.
"""
import struct, numpy as np, sys, math
from collections import defaultdict
b=open(sys.argv[1],'rb').read(); o=12; cnt=struct.unpack_from('<I',b,8)[0]
T=[]
for _ in range(cnt):
    l=b[o]; o+=1; o+=l
    atlas,ground,nv,ni=struct.unpack_from('<BBII',b,o); o+=10
    pos=np.frombuffer(b,'<f4',nv*3,o).reshape(-1,3); o+=nv*12; o+=nv*8
    if ground: o+=nv*12
    idx=np.frombuffer(b,'<u2',ni,o).reshape(-1,3).astype(int); o+=ni*2
    T.append(pos[idx])
T=np.concatenate(T).astype(np.float64)
c=T.mean(1)
sel=(c[:,0]>-16)&(c[:,0]<16)&(c[:,2]>-12)&(c[:,2]<24)&(c[:,1]<20)
T=T[sel]; print('tris in region',len(T))
# sample points on triangles at ~0.15 spacing
pts=[]
for tri in T:
    a,bb,cc=tri; e=max(np.linalg.norm(bb-a),np.linalg.norm(cc-a),np.linalg.norm(cc-bb))
    n=max(1,int(e/0.15))
    for i in range(n+1):
        for j in range(n+1-i):
            u=i/n; v=j/n; pts.append(a+(bb-a)*u+(cc-a)*v)
pts=np.array(pts); print('samples',len(pts))
S=0.5
grid=defaultdict(list)
keys=np.floor(pts/S).astype(int)
for k,p in zip(map(tuple,keys),pts): grid[k].append(p)
grid={k:np.array(v) for k,v in grid.items()}
def near(p):
    k=np.floor(p/S).astype(int); best=9
    for dx in (-1,0,1):
        for dy in (-1,0,1):
            for dz in (-1,0,1):
                g=grid.get((k[0]+dx,k[1]+dy,k[2]+dz))
                if g is not None: best=min(best,np.min(np.linalg.norm(g-p,axis=1)))
    return best
import os
E,W,N,Sth,SH,SR,WIDE,NE,NW=[float(x) for x in os.environ.get("R","4.5,5.4,5.9,9,1.8,22,22,8,9.5").split(",")]
def maxd(yaw,pitch):
    r=math.radians(yaw); dx=-math.sin(r); dz=-math.cos(r); t=1e9
    if dx>0.001: t=min(t,E/dx)
    elif dx<-0.001: t=min(t,W/-dx)
    if dz>0.001: t=min(t,N/dz)
    elif dz<-0.001: t=min(t,Sth/-dz)
    if dx>0.001 and dz>0.001: t=min(t,NE/(dx+dz))
    if dx<-0.001 and dz>0.001: t=min(t,NW/(-dx+dz))
    if dz<-0.001:
        st=SR/-dz
        if abs(dx)>0.001: st=min(st,SH/abs(dx))
        t=max(t,st)
    return min(WIDE,t/max(0.5,math.cos(math.radians(pitch))))
piv=np.array([0,2.0,9.5]); bad=[]
for yaw in range(0,360,3):
    for pitch in (2,8,14,24,34):
        md=maxd(yaw,pitch); d=5.5
        ds=list(np.arange(5.5,md,0.75))+[md]
        for d in ds:
            r=math.radians(yaw); p=math.radians(pitch)
            fwd=np.array([math.sin(r)*math.cos(p),-math.sin(p),math.cos(r)*math.cos(p)])
            cam=piv-fwd*d
            nd=near(cam)
            if nd<0.35: bad.append((yaw,pitch,round(d,1),round(nd,2),tuple(np.round(cam,1))))
print('close calls',len(bad))
from itertools import groupby
seen=set()
for x in bad:
    key=(x[0]//15,x[1])
    if key in seen: continue
    seen.add(key); print(x)
