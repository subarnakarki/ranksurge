import sys,glob,os
from PIL import Image
from concurrent.futures import ThreadPoolExecutor as T
M,A,out=sys.argv[1:]
def h(n):
    b=f'{M}/Hunters/{n}/{n}'
    Image.open(b+'-base.jpg').save(f'{out}/t/{n}.jpg',quality=88)
    Image.open(b+'-normal.png').convert('RGB').save(f'{out}/t/{n}-n.jpg',quality=88,subsampling=0)
    i=Image.open(b+'-metallic-smoothness.png').split()
    Image.merge('RGB',(Image.new('L',i[0].size,255),i[3].point(lambda v:255-v),i[0])).save(f'{out}/t/{n}-m.jpg',quality=85)
    p=f'{A}/{"kai" if n=="kai-e" else n}-cutin.png'
    if os.path.exists(p): i=Image.open(p).convert('RGBA');i.thumbnail((600,750));i.save(f'{out}/p/{n}.webp',quality=82)
    else: print('no portrait',n)
def w(n):
    p=f'{M}/Weapons/{n}-base.jpg'
    if os.path.exists(p): i=Image.open(p);i.thumbnail((1024,1024));i.save(f'{out}/w/{n}.jpg',quality=88)
    else: print('no tex',n)
with T(4) as t: list(t.map(h,os.listdir(M+'/Hunters'))); list(t.map(w,[os.path.basename(f)[:-4] for f in glob.glob(M+'/Weapons/*.fbx')]))
