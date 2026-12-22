"""Paint a hunter's face from the portrait, as a sharp texture of its own over the base colour.

    python tools/models/face_map.py <in dir> <out dir> <id>...

Reads <id>.fbx and <id>-base.jpg from the in dir (the untouched ones: running it on its own
output would shift the skin twice) and writes to the out dir
  <id>-face.png   512 px, RGB = the portrait's features fitted to the model's face, A = where they go
  <id>-base.jpg   the skin moved to the portrait's skin tone, so face, neck and hands match
  <id>.fbx        a second UV set that lays the face texture on the front of the head

Steps: enlarge the portrait's face, find the same 478 points on it and on the model's head seen
from the front, warp one to the other, even out the painting's side light, and keep only the
features (brows, eyes, nose, mouth). MIRROR lists portraits turned too far to show both sides.

Needs numpy, scipy, opencv, pillow, onnxruntime, mediapipe, and two models named by environment
variables: FACE_TASK (MediaPipe face_landmarker.task) and UPSCALE (a 4x super-resolution ONNX).
"""
import copy, os, struct, sys
import cv2, numpy as np
from PIL import Image
from scipy.interpolate import RBFInterpolator
from scipy.optimize import linear_sum_assignment
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import fbx_mesh as F

ART = os.path.join(os.path.dirname(os.path.abspath(__file__)), "../../unity/Assets/Resources/Art/")
# where the face is in <id>-cutin.png: left, top, right, bottom as fractions
BOX = dict(odette=(.3, .1, .62, .36), jax=(.33, .1, .62, .33), mina=(.33, .1, .65, .35))
MIRROR = dict(jax=1)
# bones whose skin is recoloured; None is the whole body (only safe when nothing else is skin-coloured)
SKIN = dict(odette=None)
OVAL=[10,338,297,332,284,251,389,356,454,323,361,288,397,365,379,378,400,377,152,148,176,149,150,136,172,58,132,93,234,127,162,21,54,103,67,109]
N = 1024
det = up = S = None


def models():
    global det, up
    import mediapipe as mp, onnxruntime as ort
    from mediapipe.tasks.python import vision, BaseOptions
    so = ort.SessionOptions(); so.intra_op_num_threads = 4
    up = ort.InferenceSession(os.environ["UPSCALE"], so)
    d = vision.FaceLandmarker.create_from_options(vision.FaceLandmarkerOptions(base_options=BaseOptions(model_asset_path=os.environ["FACE_TASK"]), num_faces=1, min_face_detection_confidence=.1, min_face_presence_confidence=.1))
    det = lambda im: d.detect(mp.Image(image_format=mp.ImageFormat.SRGB, data=np.ascontiguousarray(im))).face_landmarks


def lm(im, what):
    r = det(im)
    if not r:
        raise SystemExit("no face found in " + what)
    return np.array([[p.x * im.shape[1], p.y * im.shape[0], p.z * im.shape[1]] for p in r[0]])


def sym(M):
    """For each point, its partner on the other side of the face."""
    M=M[:,:2];c=(M[10]+M[152])/2;d=M[152]-M[10];d/=np.linalg.norm(d);n=np.array([-d[1],d[0]])
    r=M-2*((M-c)@n)[:,None]*n;return linear_sum_assignment(((r[:,None]-M[None])**2).sum(2))[1]


def lab(x):return cv2.cvtColor((x/255).astype(np.float32),cv2.COLOR_RGB2LAB)
def rgb(x):return cv2.cvtColor(x.astype(np.float32),cv2.COLOR_LAB2RGB).clip(0,1)*255
def G(x,s):return cv2.GaussianBlur(x.astype(np.float32),(0,0),s)


def raster(P,uv,T,tex,x0,y1,s,W,Hh):
    Z=np.full((Hh,W),-1e9);im=np.zeros((Hh,W,3),np.uint8);tid=np.full((Hh,W),-1);th=tex.shape[0]
    q=np.stack([(P[:,0]-x0)*s,(y1-P[:,1])*s],1)
    for k,t in enumerate(T):
        a,b,c=q[t[:,0]] if t.ndim>1 else q[t]
        lo=np.floor(np.minimum(np.minimum(a,b),c)).astype(int).clip(0);hi=np.ceil(np.maximum(np.maximum(a,b),c)).astype(int)
        if lo[0]>=W or lo[1]>=Hh or (hi<=0).any():continue
        X,Y=np.meshgrid(np.arange(lo[0],min(hi[0]+1,W)),np.arange(lo[1],min(hi[1]+1,Hh)))
        d=(b[0]-a[0])*(c[1]-a[1])-(c[0]-a[0])*(b[1]-a[1])
        if abs(d)<1e-9:continue
        v=((X-a[0])*(c[1]-a[1])-(c[0]-a[0])*(Y-a[1]))/d;w=((b[0]-a[0])*(Y-a[1])-(X-a[0])*(b[1]-a[1]))/d
        ok=(v>=-1e-6)&(w>=-1e-6)&(v+w<=1+1e-6)
        if not ok.any():continue
        X,Y,v,w=X[ok],Y[ok],v[ok],w[ok];z=P[t[0],2]*(1-v-w)+P[t[1],2]*v+P[t[2],2]*w
        k2=z>Z[Y,X];X,Y,v,w,z=X[k2],Y[k2],v[k2],w[k2],z[k2]
        if not len(z):continue
        Z[Y,X]=z;tid[Y,X]=k
        U=uv[k][0]*(1-v-w)[:,None]+uv[k][1]*v[:,None]+uv[k][2]*w[:,None]
        im[Y,X]=cv2.remap(tex,(U[:,0]*th-.5).astype(np.float32)[None],((1-U[:,1])*th-.5).astype(np.float32)[None],cv2.INTER_LINEAR,borderMode=cv2.BORDER_WRAP)[0]
    return im,Z,tid


def tris(f):
    out=[]
    for s,n in zip(f.start,f.count):out+=[(s,s+i,s+i+1) for i in range(1,n-1)]
    return np.array(out)
def layer_uv(f):
    l=next(c for c in f.geo.children if c.name=='LayerElementUV');uv=F.props(F.kid(l,'UV'))[0].reshape(-1,2);ix=F.kid(l,'UVIndex')
    return uv[F.props(ix)[0]] if ix is not None else uv


def paint(h,L,M,port,mod):
    L,M=L[:,:2],M[:,:2]
    X,Y=np.meshgrid(np.arange(0,N,4),np.arange(0,N,4));q=np.stack([X.ravel(),Y.ravel()],1)
    def warp(src):
        m=RBFInterpolator(M,src,smoothing=2.,kernel='thin_plate_spline')(q).reshape(N//4,N//4,2).astype(np.float32)
        m=cv2.warpAffine(m,np.float32([[4,0,0],[0,4,0]]),(N,N),flags=cv2.INTER_LINEAR,borderMode=cv2.BORDER_REPLICATE)
        return cv2.remap(port,m[...,0],m[...,1],cv2.INTER_CUBIC,borderMode=cv2.BORDER_REPLICATE).astype(np.float32)
    a=warp(L);dbg=a.copy();gx,gy=np.meshgrid(np.arange(N),np.arange(N))
    mid=np.interp(gy,*zip(*sorted((M[i][1],M[i][0]) for i in(10,9,168,6,4,2,0,17,152))));w=np.ptp(M[OVAL][:,0])
    if MIRROR.get(h):
        b=warp(L[sym(M)]);far=1 if np.ptp(L[[33,133]][:,0])>np.ptp(L[[263,362]][:,0]) else -1
        ny=M[1][1];bump=.15*w*np.exp(-((gy-ny)/(.12*w))**4)
        t=1/(1+np.exp(-(far*(gx-mid)-bump)/(.015*w)))
        c=M[[61,291,0,17]].mean(0);r=((gx-c[0])/(.27*w))**2+((gy-c[1])/(.13*w))**2;t=t*np.clip((r-.6)/.6,0,1)
        a=a*(1-t[...,None])+b*t[...,None]
    # calm the drawn nose line, which belongs to the portrait's angled view
    nb=np.exp(-((gx-mid)/(.13*w))**4-((gy-(M[6][1]+M[1][1])/2)/(.62*(M[1][1]-M[6][1])))**4)[...,None]*.6
    a=a*(1-nb)+G(a,.035*w)*nb
    ov=np.zeros((N,N),np.float32);cv2.fillPoly(ov,[M[OVAL].astype(np.int32)],1)
    # even out the painting's side light, keep its shapes
    A=lab(a);Lo=G(A[...,0]*ov,.09*w)/(G(ov,.09*w)+1e-3)
    mx=(2*mid-gx).astype(np.float32);Lm=cv2.remap(Lo,mx,gy.astype(np.float32),cv2.INTER_LINEAR,borderMode=cv2.BORDER_REPLICATE);A[...,0]+=(np.maximum(Lo,Lm)-Lo).clip(0,30)*ov*.75
    # skin tone: median over cheeks/forehead
    ch=[50,280,205,425,151,108,337];med=lambda I:np.median(np.concatenate([I[int(M[i][1])-9:int(M[i][1])+9,int(M[i][0])-9:int(M[i][0])+9].reshape(-1,3) for i in ch]),0)
    B=lab(mod.astype(float));ps,ms=med(A),med(B)
    fea=np.zeros((N,N),np.float32)
    for q_ in([33,160,158,133,153,144,161,157,163,154],[263,387,385,362,380,373,388,384,390,381],[61,185,39,0,269,409,291,405,17,181]):cv2.fillPoly(fea,[cv2.convexHull(np.float32(M[q_])).astype(np.int32)],1)
    fea=G(cv2.dilate(fea,np.ones((9,9))),.008*w)[...,None]
    d=A-ps;Q=np.dstack([ps[0]+np.minimum(d[...,0],16+.35*(d[...,0]-16)),ps[1]+np.clip(d[...,1],-5,9),ps[2]+np.clip(d[...,2],-9,8)]);A=A*fea+Q*(1-fea)
    k=cv2.erode(ov,np.ones((5,5)),iterations=int(.012*w));al=G(k,.022*w).clip(0,1)
    # keep hair painted over the brow: where the model isn't skin outside the features
    core=np.zeros((N,N),np.float32);cv2.fillPoly(core,[cv2.convexHull(np.float32(M[[70,63,105,66,107,336,296,334,293,300,263,33,61,291,17,205,425,199,226,446]])).astype(np.int32)],1);core=G(cv2.dilate(core,np.ones((3,3)),iterations=int(.008*w)),.022*w)
    def skinlike(I,s):d=np.sqrt(((I[...,0]-s[0])/22)**2+((I[...,1]-s[1])/10)**2+((I[...,2]-s[2])/12)**2);return np.clip(2.2-d,0,1)
    hair=1-skinlike(B,ms);hair=cv2.morphologyEx(hair,cv2.MORPH_OPEN,cv2.getStructuringElement(cv2.MORPH_ELLIPSE,(int(.13*w),)*2));eye=np.zeros((N,N),np.float32)
    for q_ in([33,160,158,133,153,144],[263,387,385,362,380,373]):cv2.fillPoly(eye,[cv2.convexHull(np.float32(M[q_])).astype(np.int32)],1)
    al=np.minimum(al,core)*np.maximum(G(1-hair,.012*w),G(cv2.dilate(eye,np.ones((9,9))),.01*w)).clip(0,1)
    
    out=np.dstack([rgb(A),al*255]).round().clip(0,255).astype(np.uint8);Image.fromarray(out).save(f'face/{h}-face.png')
    return out,ps,ms,(M[OVAL].min(0),M[OVAL].max(0))


def add_uv(f, uv):
    """Give the mesh a second UV set, one (u, v) per polygon corner."""
    g = f.geo.children
    n = copy.deepcopy(next(c for c in g if c.name == "LayerElementUV"))
    F.set_props(n, [1]); F.set_props(F.kid(n, "Name"), [b"Face"])
    u, ix = np.unique(np.round(uv, 5), axis=0, return_inverse=True)
    F.set_array(F.kid(n, "UV"), u.ravel()); F.set_array(F.kid(n, "UVIndex"), ix.ravel())
    old = next(c for c in g if c.name == "Layer")
    y = copy.deepcopy(old); F.set_props(y, [1])
    y.children = [c for c in y.children if c.name != "LayerElement" or F.props(F.kid(c, "Type"))[0] == b"LayerElementUV"]
    F.set_props(F.kid(next(c for c in y.children if c.name == "LayerElement"), "TypedIndex"), [1])
    g.insert(g.index(next(c for c in g if c.name == "LayerElementUV")) + 1, n); g.insert(g.index(old) + 1, y)


def go(h, src, dst):
    im=Image.open(ART+f"{h}-cutin.png").convert("RGB");W,H=im.size;b=BOX[h]
    c=np.array(im.crop((int(b[0]*W),int(b[1]*H),int(b[2]*W),int(b[3]*H))));i0=up.get_inputs()[0]
    y=up.run(None,{i0.name:(c.transpose(2,0,1)[None]/255).astype(np.float16 if "16" in i0.type else np.float32)})[0][0].transpose(1,2,0)
    port=(y.clip(0,1)*255).round().astype(np.uint8);L=lm(port,h+"'s portrait")
    # the head from the front, in its own base colour
    f=F.Fbx(f"{src}/{h}.fbx")
    if sum(c.name=="LayerElementUV" for c in f.geo.children)>1:raise SystemExit(h+" already has a face UV set: start from the untouched model")
    P,B=f.world();T=tris(f);uv=layer_uv(f);vt=f.vi[T];hd=sum(f.W[:,i] for i,b in enumerate(f.bones) if b in("Head","headfront"));nk=hd+f.W[:,f.bones.index("Neck")];hb=B["Head"];top=P[hd>.5][:,1].max()
    k=(nk[vt]>.3).any(1)|(P[vt][:,:,1]>hb[1]-.3*(top-hb[1])).all(1);tex=np.array(Image.open(f"{src}/{h}-base.jpg").convert("RGB"))
    side=(top-hb[1])*1.15;s=N/side;x0=hb[0]-side/2;y1=top+.03*side
    m,Z,tid=raster(P,uv[T[k]],vt[k],tex,x0,y1,s,N,N);bg=m.copy();bg[tid<0]=(120,130,130);M=lm(bg,h+"'s model")
    out,ps,ms,(lo,hi)=paint(h,L,M,port,m)
    size=int(1.1*(hi-lo).max());cx,cy=((lo+hi)/2-size/2).astype(int);A=np.float32([[512/size,0,-cx*512/size],[0,512/size,-cy*512/size]])
    face=cv2.warpAffine(out[...,:3],A,(512,512),flags=cv2.INTER_AREA if size>512 else cv2.INTER_CUBIC,borderMode=cv2.BORDER_REPLICATE);al=cv2.warpAffine(out[...,3],A,(512,512));al[:4]=al[-4:]=0;al[:,:4]=al[:,-4:]=0
    Image.fromarray(np.dstack([face,al])).save(f"{dst}/{h}-face.png")
    # front-facing, unhidden head triangles take the face; everything else sits on the clear corner
    q=np.stack([((P[:,0]-x0)*s-cx)/size,1-((y1-P[:,1])*s-cy)/size],1);p=P[vt];n=np.cross(p[:,1]-p[:,0],p[:,2]-p[:,0]);n/=np.linalg.norm(n,axis=1)[:,None]+1e-12
    mid=p.mean(1);ix=((mid[:,0]-x0)*s).astype(int).clip(0,N-1);iy=((y1-mid[:,1])*s).astype(int).clip(0,N-1)
    ok=(n[:,2]>.05)&(hd[vt]>.3).all(1)&(mid[:,2]>Z[iy,ix]-.02*side)&((q[vt]>0)&(q[vt]<1)).all((1,2))
    corner=np.zeros((len(f.vi),2));corner[T[ok]]=q[vt[ok]];add_uv(f,corner);f.save(f"{dst}/{h}.fbx")
    # the skin elsewhere moves to the portrait's tone
    R=tex.shape[0];bones=SKIN.get(h,("Head","headfront","Neck","LeftHand","RightHand"))
    def region(*names):
        w=sum(f.W[:,f.bones.index(b)] for b in names if b in f.bones);g=np.zeros((R,R),np.float32)
        for t in uv[T[(w[vt]>.4).all(1)]]:cv2.fillConvexPoly(g,np.int32(np.c_[(t[:,0]%1)*R,(1-t[:,1]%1)*R]),1)
        return cv2.dilate(g,np.ones((5,5)))
    B2=lab(tex.astype(float));d=np.sqrt(((B2[...,0]-ms[0])/24)**2+((B2[...,1]-ms[1])/10)**2+((B2[...,2]-ms[2])/11)**2)
    if bones: # bare skin gets the whole shift; an open collar is judged more strictly, so cloth stays as it is
        b=region(*bones);mask=np.maximum(b*np.clip(2.6-d,0,1),region("Spine2","Neck","LeftShoulder","RightShoulder")*np.clip((1.75-d)/.5,0,1))
    else:mask=np.clip(2-d,0,1)
    B2+=(ps-ms)*G(mask,1.5)[...,None];Image.fromarray(rgb(B2).round().astype(np.uint8)).save(f"{dst}/{h}-base.jpg",quality=95,subsampling=0)
    print(h,"skin",ms.round(),"->",ps.round(),"face triangles",int(ok.sum()))


if __name__=="__main__":
    src,dst=sys.argv[1:3];models()
    for h in sys.argv[3:]:go(h,src,dst)
