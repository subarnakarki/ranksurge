# slices.py out.png hunter : horizontal cuts through the legs, with the bones' positions (circle L, square R)
import os
ROOT=os.path.join(os.path.dirname(os.path.abspath(__file__)),'../..')
import sys;sys.path.insert(0,ROOT+'/tools/models')
import skirt_bones as S,fbx_mesh as F,numpy as np
from PIL import Image,ImageDraw
f=F.Fbx(sys.argv[2]);S.strip(f);m=S.Model(f);P=m.P/m.H;pw=np.zeros((m.nw,3));pw[m.wl]=P
W=300;K=700;ys=[.01,.03,.06,.09,.12,.16,.2,.24,.28,.32,.36,.4,.44,.48,.52]
im=Image.new('RGB',(W*5,W*3),(255,255,255));g=ImageDraw.Draw(im)
for k,y in enumerate(ys):
    x0,y0=(k%5)*W+W//2,(k//5)*W+W//2-30;e=m.E;h=pw[:,1]-y;e=e[h[e[:,0]]*h[e[:,1]]<0];w=h[e[:,0]]/(h[e[:,0]]-h[e[:,1]])
    q=pw[e[:,0]]*(1-w[:,None])+pw[e[:,1]]*w[:,None];k1=(k%5)*W;k2=(k//5)*W
    for a in q:
        X,Y=x0+a[0]*K,y0+a[2]*K
        if k1<X<k1+W and k2<Y<k2+W:g.point([(X+i,Y+j) for i in(0,1) for j in(0,1)],fill=(30,60,230))
    for s in('Left','Right'):
        J=[m.head[s+b]/m.H for b in('UpLeg','Leg','Foot','ToeBase')]
        for a,b in zip(J,J[1:]):
            if min(a[1],b[1])<=y<=max(a[1],b[1]):
                t=(y-a[1])/(b[1]-a[1]);c=a+(b-a)*t;X,Y=x0+c[0]*K,y0+c[2]*K;(g.ellipse if s=='Left' else g.rectangle)((X-4,Y-4,X+4,Y+4),outline=(230,0,0))
    for i in range(-2,3):
        g.line((x0+i*.1*K,k2+W-8,x0+i*.1*K,k2+W),fill=0);g.line((k1,y0+i*.1*K,k1+6,y0+i*.1*K),fill=0)
    g.text((k1+8,k2+4),f'y={y}  ticks .1H, down=front',fill=0);g.rectangle((k1,k2,k1+W,k2+W),outline=0)
im.save(sys.argv[1])
