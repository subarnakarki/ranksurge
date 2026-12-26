"""Repaint Kai E's texture: shadow in the folds, worn edges, colour variation, and its own shine for each material.

usage: python paint_kai_e.py <base.jpg> <metallic-smoothness.png> <maps folder from bake_folds.py> <out folder> [strength=1]

Start from the unpainted textures (glb_textures.py without shine, then paint_hair_slivers.py), never from a painted one.
The materials are found by Kai E's own colours, so another hunter needs their own rules. Needs numpy, scipy and pillow.
"""
import sys,os,numpy as np
from PIL import Image
from scipy.ndimage import gaussian_filter as G, zoom
src,shine,maps,out=sys.argv[1:5]; k=float(sys.argv[5]) if len(sys.argv)>5 else 1.; os.makedirs(out,exist_ok=True)
a=np.asarray(Image.open(src).convert('RGB'),np.float32)/255
ms=Image.open(shine); m=np.asarray(ms.resize((2048,2048),Image.LANCZOS),np.float32)/255
ao=np.load(os.path.join(maps,'ao.npy'))[...,0]; ed=np.load(os.path.join(maps,'edge.npy'))[...,0]; pos=np.load(os.path.join(maps,'pos.npy'))
used=np.abs(pos).sum(2)>0
def norm(x,lo,hi): p,q=np.percentile(x[used],[lo,hi]); return np.clip((x-p)/(q-p),0,1)
ao=norm(ao,4,85); e=ed-np.median(ed[used]); s=np.percentile(np.abs(e[used]),92); ridge=np.clip(e/s,0,1); crease=np.clip(-e/s,0,1)
z=pos[...,2]; H=z[used].max()-z[used].min(); h=(z-z[used].min())/H
rng=np.random.default_rng(3)
def noise(freq):                       # 3D noise by position on the body, so it runs across texture seams
    g=rng.random((64,64,64),np.float32); q=(pos/H*freq)%63; i=np.minimum(q.astype(int),62); f=q-i; f=f*f*(3-2*f); r=0
    for dx in(0,1):
        for dy in(0,1):
            for dz in(0,1):
                r=r+g[i[...,0]+dx,i[...,1]+dy,i[...,2]+dz]*np.abs(1-dx-f[...,0])*np.abs(1-dy-f[...,1])*np.abs(1-dz-f[...,2])
    return r-.5
n=noise(9)*.6+noise(26)*.4; fine=noise(60)
R,Gc,B=a[...,0],a[...,1],a[...,2]; L=a.mean(2); mx=a.max(2); mn=a.min(2); sat=(mx-mn)/np.maximum(mx,1e-3)
head=h>.86
skin=(R>.6)&(R>B*1.08)&(L>.5)&(sat<.45)
scarf=(R>Gc*1.7)&(R>.25)&(h>.55)&~skin
streak=(R>B*2.2)&(R>.35)&(h>.88)&~skin&~scarf
black=(mx<.16)&~skin
hair=head&(mx<.25)&~skin
green=(Gc>=R*.97)&(Gc>B*1.08)&~black&(h>.4)
pads=(sat<.2)&(L>.14)&(L<.6)&~skin&~green
brown=(R>Gc*1.08)&~skin&~scarf&~streak&~black&~green&~pads
tee=black&~hair&(h>.5); trou=black&~hair&~tee
M={'skin':skin,'scarf':scarf,'streak':streak,'hair':hair,'green':green,'pads':pads,'brown':brown,'tee':tee,'trou':trou}
W={q:G(v.astype(np.float32),1.2) for q,v in M.items()}; tot=sum(W.values())+1e-4
W={q:(v/tot)[...,None] for q,v in W.items()}
print({q:round(float(v[used].mean()),3) for q,v in M.items()})
A,Rg,Cr,N,F=[x[...,None] for x in(ao,ridge,crease,n,fine)]
C=lambda *v: np.array(v,np.float32)/255
def cloth(b,sh,wear,lo=.55,hi=1.14,var=.22,w=.3):
    c=b*(lo+(hi-lo)*A)*(1+var*N)*(1-.3*Cr); c=c*(1-(1-A)*.35)+sh*(1-A)*.35
    return c+(wear-c)*Rg*w*(.7+1.2*np.clip(N+.4,0,1)*.5)
b=a; v={}
v['green']=cloth(b*C(248,214,196),C(20,22,24),C(158,146,112),.36,1.12,.34,.36)
v['trou']=cloth(b*.45+C(33,31,36),C(8,8,14),C(104,96,88),.32,1.14,.32,.38)
v['tee']=cloth(b*.45+C(29,25,27),C(8,7,11),C(80,72,72),.3,1.2,.3,.34)
v['scarf']=cloth(b*C(246,206,196),C(44,10,18),C(190,92,62),.34,1.12,.24,.28)
v['brown']=cloth(b*C(276,250,230),C(18,10,10),C(158,114,80),.36,1.16,.32,.46)
v['pads']=cloth(b*C(255,256,262),C(18,20,28),C(196,196,190),.5,1.12,.25,.5)
v['hair']=cloth(b*.5+C(20,18,24),C(6,5,10),C(62,58,76),.5,1.1,.1,.3)
v['streak']=cloth(b*C(275,250,220),C(92,38,10),C(255,186,96),.55,1.12,.12,.3)
t=b*C(246,220,200); shade=t*C(196,124,112); f=np.clip((1-A)*1.05+.35*Cr,0,1); v['skin']=t+(shade-t)*f*.85
pink=np.clip(((R-Gc)-.19)/.1,0,1)*(h>.86)*(L<.86); pk=G(pink.astype(np.float32),1.5)[...,None]; v['skin']=v['skin']*(1-pk*.45)+v['skin']*C(236,176,168)*pk*.45
new=sum(W[q]*v[q] for q in v); new=np.where(tot[...,None]<.02,b,new)
r=np.clip(b+(new-b)*k,0,1)
Image.fromarray((r*255+.5).astype(np.uint8)).save(out+'/kai-e-base.jpg',quality=90)
sm={'skin':62,'scarf':20,'streak':92,'hair':100,'green':32,'pads':125,'brown':84,'tee':34,'trou':46}
g=sum(W[q][...,0]*x for q,x in sm.items())+n*26+ridge*22*(W['brown']+W['pads'])[...,0]-crease*14
g=np.clip(g,8,190)/255; me=np.maximum(m[...,0],.55*W['pads'][...,0])
o=(np.dstack([me,me,me,g])*255+.5).astype(np.uint8); Image.fromarray(o,'RGBA').resize((1024,1024),Image.LANCZOS).save(out+'/kai-e-metallic-smoothness.png',optimize=True)
