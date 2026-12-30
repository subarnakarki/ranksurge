#!/usr/bin/env python3
"""Builds finished story videos from takes: trims each take round its spoken words, joins, mixes, levels and checks them.

Usage: python3 build_story_scenes.py <folder> <takes> <out> [scene ...]
<folder> scenes.json {"open-skyline": {"clips": ["o4a", "o4b"], "bed": "rain.wav", "volume": 0.8}}   the bed is read from <out>
         words.json  {"o4a": [first word, last word]} in seconds, from clip_strips.py --words; takes without speech are left out
         cuts.json   {"o4a": [start, end, gain in dB]}   own cuts in seconds; null or a missing part means automatic
Writes <scene>-pieces.json and <scene>-mix.json to <folder>, and <scene>.mp4, f-<scene>.jpg (whole film) and j-<scene>.jpg
(3 pictures before and after every cut) to <out>. Prints cuts, loudness, black stretches and which lines are heard.
Needs ffmpeg, numpy, faster-whisper.
"""
import json, os, re, subprocess, sys, shutil
from concurrent.futures import ThreadPoolExecutor
if len(sys.argv) < 4: sys.exit(__doc__)
A, I, O = map(os.path.abspath, sys.argv[1:4]); T0 = os.path.dirname(os.path.abspath(__file__)); W = os.path.dirname(T0); PY = sys.executable
load = lambda f: json.load(open(f"{A}/{f}.json"))
SC, cut, words = load("scenes"), load("cuts"), load("words")
def run(*a,**k): return subprocess.run(a,capture_output=True,text=True,**k)
def frames(f): return int(re.findall(r"frame=\s*(\d+)",run("ffmpeg","-i",f,"-an","-f","null","-").stderr)[-1])
def loud(f,s=0,e=999):
    r=run("ffmpeg","-ss",str(s),"-to",str(e),"-i",f,"-af","ebur128=peak=true","-f","null","-").stderr[-900:]
    return float(re.search(r"I:\s+(-?[\d.]+|-inf)",r).group(1)),float(re.search(r"Peak:\s+(-?[\d.]+|-inf)",r).group(1))
def build(sc):
    cl,bed,vol=SC[sc]['clips'],SC[sc]['bed'],SC[sc]['volume'];P=[]
    for c in cl:
        f=f"{I}/{c}.mp4";n=frames(f);w=words.get(c);s,e,g=(cut.get(c,[])+[None]*3)[:3]
        if s is None: s=max(0.08,w[0]-1.3) if w else .08
        if e is None: e=min(n/24-.08,w[1]+.9) if w else n/24-.08
        if g is None:
            i,p=loud(f,s,e); g=(-18-i if w else -23-i); g=round(max(-9,min(9,g,-1.5-p+4 if w else -3-p)),1)
        P.append([c,f"{c}.mp4",round(s*24),min(n,round(e*24)),g,0])
    pj=f"{A}/{sc}-pieces.json";open(pj,"w").write("[\n"+",\n".join(" "+json.dumps(p) for p in P)+"\n]\n")
    j=run(PY,W+"/agent-tools/join_clips.py",pj,f"{O}/{sc}-j.mp4",cwd=I)
    if j.returncode: return sc+" JOIN "+j.stderr[-400:]
    T=sum(p[3]-p[2] for p in P)/24;db=0.0
    for _ in range(4):
        mj=f"{A}/{sc}-mix.json";json.dump({"narration":[],"effects":[{"file":bed,"at":0,"loop_until":round(T,2),"volume":vol}],"out_db":round(db,1)},open(mj,"w"),indent=1)
        shutil.copy(mj,f"{O}/{sc}-mix.json")
        m=run(PY,W+"/agent-tools/mix_story_audio.py",f"{sc}-j.mp4",f"{sc}-mix.json",f"{sc}.mp4",cwd=O)
        if m.returncode: return sc+" MIX "+m.stderr[-400:]
        i,p=loud(f"{O}/{sc}.mp4");d=min(-16.5-i,-1.0-p)
        if abs(d)<.3: break
        db+=d
    if i<-17:   # loud single sounds hold the level down: lift the rest and limit those
        up=round(-16.5-i,1);q=f"{O}/{sc}-l.mp4"
        r=run("ffmpeg","-v","error","-y","-i",f"{O}/{sc}.mp4","-map","0","-c:v","copy","-af",f"volume={up}dB,alimiter=limit=0.84:level=false:attack=3:release=80,aresample=48000","-c:a","aac","-b:a","192k","-movflags","+faststart",q)
        if r.returncode: return sc+" LIMIT "+r.stderr[-400:]
        os.replace(q,f"{O}/{sc}.mp4");i,p=loud(f"{O}/{sc}.mp4")
    x=f"\n== {sc} {T:.1f}s loud {i} peak {p}\n"+" ".join(f"{p[0]}[{p[2]/24:.1f}-{p[3]/24:.1f} {p[4]:+}dB]" for p in P)
    b=run("ffmpeg","-i",f"{O}/{sc}.mp4","-vf","blackdetect=d=0.05","-an","-f","null","-").stderr
    x+="\nblack: "+"; ".join(re.findall(r"black_start:\S+ black_end:\S+",b))
    x+="\n"+run(PY,W+"/agent-tools/check_video_lines.py",f"{O}/{sc}.mp4",sc,"--lines",W+"/tools/voices/lines.tsv").stdout
    run("ffmpeg","-v","error","-y","-i",f"{O}/{sc}.mp4","-vf","fps=2,scale=120:-1,tile=20x8","-frames:v","1","-q:v","3",f"{O}/f-{sc}.jpg")
    # joins: 5 frames before and after every cut
    t=0;sel=[]
    for p in P[:-1]: t+=p[3]-p[2];sel+=[t-4,t-2,t-1,t,t+1,t+3]
    run("ffmpeg","-v","error","-y","-i",f"{O}/{sc}.mp4","-vf","select='"+"+".join(f"eq(n,{n})" for n in sel)+f"',scale=130:-1,tile=12x{-(-len(sel)//12)}","-fps_mode","vfr","-frames:v","1","-q:v","3",f"{O}/j-{sc}.jpg")
    return x
with ThreadPoolExecutor(3) as ex:
    for r in ex.map(build,sys.argv[4:] or list(SC)): print(r,flush=True)
