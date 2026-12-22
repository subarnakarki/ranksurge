# cls.py out ids...: bind pose front/side/back, cloth red, leg blue, rest grey
import os
ROOT=os.path.join(os.path.dirname(os.path.abspath(__file__)),'../..')
import sys,os;sys.path.insert(0,ROOT+'/tools/models')
import numpy as np;from PIL import Image,ImageDraw
from fbx_mesh import Fbx;from unglue_cloth import Model;import drape
R=ROOT+'/unity/Assets/Ranksurge/Models/Hunters/'
out,ids=sys.argv[1],sys.argv[2:];S=330;rows=[]
for h in ids:
    f=Fbx(R+f'{h}/{h}.fbx');m=Model(f);leg=drape.legs_of(m)
    cols=[i for i,b in enumerate(f.bones) if 'Leg' in b or 'Foot' in b or 'Toe' in b]
    hip=(m.head['LeftUpLeg']+m.head['RightUpLeg'])/2;y=m.P[:,1]
    arm=[i for i,b in enumerate(f.bones) if 'Arm' in b or 'Hand' in b]
    cloth=~leg&(y<hip[1])&(f.W[:,arm].sum(1)<.3)
    P=m.P/m.H;im=Image.new('RGB',(S*3,S),(200,200,200));px=np.array(im)
    c=np.full((len(P),3),130);c[leg]=(40,80,230);c[cloth]=(220,40,40)
    c=c*(.6+.4*np.clip(m.N[:,2:3]*.5+.5,0,1))
    for k,(u,d) in enumerate(((P[:,0],P[:,2]),(P[:,2],-P[:,0]),(-P[:,0],-P[:,2]))):
        o=np.argsort(d);x=(S*k+S/2+(u-(P[:,0].mean() if k!=1 else 0)*(1 if k==0 else -1))*S*1.6).astype(int);yy=(S*.98-(P[:,1]-P[:,1].min())*S*1.6).astype(int)
        for dx in(0,1):
            for dy in(0,1):
                X,Y=x[o]+dx,yy[o]+dy;ok=(X>S*k)&(X<S*k+S)&(Y>0)&(Y<S);px[Y[ok],X[ok]]=c[o][ok]
    im=Image.fromarray(px.astype(np.uint8));ImageDraw.Draw(im).text((5,5),f'{h} cloth {cloth.sum()} leg {leg.sum()}',fill=(0,0,0));rows.append(im)
n=2;W=Image.new('RGB',(S*3*n,S*((len(rows)+n-1)//n)))
for i,r in enumerate(rows):W.paste(r,(S*3*(i%n),S*(i//n)))
W.save(out,quality=85)
