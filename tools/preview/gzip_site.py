# pub.py: site/ -> pub/ with gzipped GLBs (only files that changed)
import os,gzip,concurrent.futures as C
S='site/';D='pub/'
def one(r):
    a,b=S+r,D+r
    if os.path.exists(b) and os.path.getmtime(b)>=os.path.getmtime(a):return
    os.makedirs(os.path.dirname(b) or '.',exist_ok=True);x=open(a,'rb').read()
    open(b,'wb').write(gzip.compress(x,9,mtime=0) if r.endswith('.glb') else x)
fs=[os.path.relpath(os.path.join(d,f),S) for d,_,F in os.walk(S,followlinks=True) for f in F if not f.startswith('_')]
with C.ProcessPoolExecutor(4) as e:list(e.map(one,fs))
for d,_,F in os.walk(D):
    for f in F:
        r=os.path.relpath(os.path.join(d,f),D)
        if r not in fs:os.remove(D+r)
