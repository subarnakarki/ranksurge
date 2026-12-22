# propview.py out.png props... : each weapon from the front (x right, shaft up) and the side
import os
ROOT=os.path.join(os.path.dirname(os.path.abspath(__file__)),'../..')
import sys;sys.path.insert(0,ROOT+'/tools/models')
import fbx_mesh as F,numpy as np;from PIL import Image,ImageDraw
W=260;out=Image.new('RGB',(W*2*min(6,len(sys.argv)-2),W*((len(sys.argv)-2+5)//6)),(40,40,40))
for k,n in enumerate(sys.argv[2:]):
    h,r,t,v=F.rw_parse(open(ROOT+f'/unity/Assets/Ranksurge/Models/Weapons/{n}.fbx','rb').read());o=[x for x in r if x.name=='Objects'][0]
    g=[c for c in o.children if c.name=='Geometry'][0];V=F.props(F.kid(g,'Vertices'))[0].reshape(-1,3);T=[]
    q=[]
    for i in F.props(F.kid(g,'PolygonVertexIndex'))[0].tolist():
        q.append(i if i>=0 else ~i)
        if i<0: T+=[(q[0],q[j],q[j+1]) for j in range(1,len(q)-1)];q=[]
    T=np.array(T)
    s=(W-20)/np.ptp(V,0).max();c=(V.max(0)+V.min(0))/2
    for j,(a,b,d) in enumerate(((0,2,1),(1,2,0))):
        Z=np.full((W,W),-1e9);im=np.zeros((W,W,3),np.uint8)+40;N=np.cross(V[T[:,1]]-V[T[:,0]],V[T[:,2]]-V[T[:,0]]);N/=np.linalg.norm(N,axis=1,keepdims=True)+1e-9
        sg=-1 if d==1 else 1
        for w in np.random.default_rng(0).dirichlet((1,1,1),12):
            p=(V[T]*w[None,:,None]).sum(1);x=((p[:,a]-c[a])*s+W/2).astype(int);y=(W/2-(p[:,b]-c[b])*s).astype(int);z=p[:,d]*sg
            q=np.argsort(z);m=z[q]>Z[y[q],x[q]];q=q[m];Z[y[q],x[q]]=z[q];sh=(90+150*np.abs(N[q,d])).astype(np.uint8);im[y[q],x[q]]=sh[:,None]
        i=Image.fromarray(im);dr=ImageDraw.Draw(i);oy=W/2+c[2]*s;ox=W/2-c[a]*s;dr.line((ox-8,oy,ox+8,oy),fill=(255,60,60),width=2);dr.line((ox,oy-8,ox,oy+8),fill=(255,60,60),width=2);dr.text((4,4),n+(' front' if j==0 else ' side'),fill=(255,255,0))
        out.paste(i,((k%6)*2*W+j*W,k//6*W))
out.save(sys.argv[1])
