#!/usr/bin/env python3
"""Cuts pieces out of video clips and joins them into one story video, picture frame-exact, sound with short crossfades.

Usage: python3 join_clips.py <pieces.json> <out.mp4>          Needs ffmpeg. Run it in the folder with the clips.

pieces.json: [[name, clip, first frame, frame after the last, gain in dB, frames of dissolve from the piece before], ...]
Example: plans/art/chapter-1-ending-draft-3-pieces.json. The clips must be 24 fps, as Kling makes them; everything becomes 480x848. Prints when each piece starts.
Next: mix_story_audio.py for music and effects, then check_video_lines.py.
"""
import subprocess,sys,json,os,tempfile
from concurrent.futures import ThreadPoolExecutor
F=24;T=tempfile.TemporaryDirectory();D=T.name
if len(sys.argv)!=3: sys.exit(__doc__)
P=json.load(open(sys.argv[1]))
def ff(*a): subprocess.run(['ffmpeg','-v','error','-y',*a],check=True)
X=['-an','-c:v','libx264','-preset','veryfast','-crf','8','-pix_fmt','yuv420p']
def one(p):
    n,f,s,e,g,b=p;N=e-s
    ff('-i',f,'-vf',f'trim=start_frame={s}:end_frame={e},setpts=PTS-STARTPTS,fps={F},scale=480:848,setsar=1,format=yuv420p','-frames:v',str(N),*X,f'{D}/{n}.mp4')
    ff('-i',f,'-vn','-af',f'atrim=start={s/F}:end={e/F+.04},asetpts=PTS-STARTPTS,aresample=44100,aformat=channel_layouts=stereo,volume={g}dB,apad,atrim=end={N/F+.04}',f'{D}/{n}.wav')
with ThreadPoolExecutor(6) as x: list(x.map(one,P))
for a,p in zip(P,P[1:]):
    k=p[5]
    if k:
        ff('-sseof','-0.06','-i',f'{D}/{a[0]}.mp4','-update','1','-q:v','1',f'{D}/l.png')
        ff('-loop','1','-framerate','24','-t',str((k+1)/F),'-i',f'{D}/l.png','-i',f'{D}/{p[0]}.mp4','-filter_complex',f'[0]format=yuv420p,settb=1/24,setpts=N[p];[1]settb=1/24,setpts=N[q];[p][q]xfade=transition=fade:duration={k/F}:offset=0,format=yuv420p','-frames:v',str(p[3]-p[2]),*X,f'{D}/t.mp4');os.replace(f'{D}/t.mp4',f'{D}/{p[0]}.mp4')
cur=f'{D}/{P[0][0]}.wav'
for i,p in enumerate(P[1:]):
    o=f'{D}/m{i%2}.wav';ff('-i',cur,'-i',f'{D}/{p[0]}.wav','-filter_complex','acrossfade=d=0.04',o);cur=o
open(f'{D}/l.txt','w').write(''.join(f"file '{p[0]}.mp4'\n" for p in P))
ff('-f','concat','-i',f'{D}/l.txt','-i',cur,'-map','0:v','-map','1:a','-c:v','libx264','-crf','15','-preset','fast','-pix_fmt','yuv420p','-c:a','aac','-b:a','256k',sys.argv[2])
n=0
for p in P: print(f'{n/F:6.2f} {n:5d} {p[0]:12s} {p[1]} {p[2]}-{p[3]-1}');n+=p[3]-p[2]
print('total',n/F)
