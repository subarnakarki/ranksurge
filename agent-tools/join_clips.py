#!/usr/bin/env python3
"""Cuts pieces out of video clips and joins them into one story video, picture frame-exact, sound with short crossfades.

Usage: python3 join_clips.py <pieces.json> <out.mp4>          Needs ffmpeg and numpy. Run it in the folder with the clips.

pieces.json: [[name, clip, first frame, frame after the last, gain in dB, frames of dissolve from the piece before], ...]
Example: plans/art/chapter-1-ending-draft-3-pieces.json. The clips must be 24 fps, as Kling makes them; everything becomes 480x848. Prints when each piece starts.
Next: mix_story_audio.py for music and effects, then check_video_lines.py.
"""
import subprocess,sys,json,os,tempfile
import numpy as np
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
        ff('-loop','1','-framerate','24','-t',str((k+1)/F),'-i',f'{D}/l.png','-i',f'{D}/{p[0]}.mp4','-filter_complex',f'[0]format=yuv420p,settb=1/24,setpts=N,fps=24[p];[1]settb=1/24,setpts=N,fps=24[q];[p][q]xfade=transition=fade:duration={k/F}:offset=0,format=yuv420p','-frames:v',str(p[3]-p[2]),*X,f'{D}/t.mp4');os.replace(f'{D}/t.mp4',f'{D}/{p[0]}.mp4')
# Joined here, not with ffmpeg's acrossfade: ffmpeg 7.0 dropped the first 54 s of a video that way without an error.
C=int(.04*44100);up=np.linspace(0,1,C)[:,None];mix=np.zeros((sum(p[3]-p[2] for p in P)*44100//F+C,2))
at=0
for i,p in enumerate(P):
    w=np.frombuffer(subprocess.run(['ffmpeg','-v','error','-i',f'{D}/{p[0]}.wav','-f','f32le','-'],capture_output=True,check=True).stdout,np.float32).reshape(-1,2).astype(float)
    n=(p[3]-p[2])*44100//F+C;w=np.vstack([w[:n],np.zeros((max(0,n-len(w)),2))])
    if i: w[:C]*=up
    if i<len(P)-1: w[-C:]*=up[::-1]
    o=at*44100//F;n=min(n,len(mix)-o);mix[o:o+n]+=w[:n];at+=p[3]-p[2]
mix.astype(np.float32).tofile(f'{D}/sound.f32')
open(f'{D}/l.txt','w').write(''.join(f"file '{p[0]}.mp4'\n" for p in P))
ff('-f','concat','-i',f'{D}/l.txt','-f','f32le','-ar','44100','-ac','2','-i',f'{D}/sound.f32','-map','0:v','-map','1:a','-c:v','libx264','-crf','15','-preset','fast','-pix_fmt','yuv420p','-c:a','aac','-b:a','256k',sys.argv[2])
n=0
for p in P: print(f'{n/F:6.2f} {n:5d} {p[0]:12s} {p[1]} {p[2]}-{p[3]-1}');n+=p[3]-p[2]
print('total',n/F)
