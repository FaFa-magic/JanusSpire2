"""Offline chapter voice generation using the user's existing local LoRA runtime.

WAV masters and inference metadata stay in temp; only mono Ogg/Vorbis ships.
Existing successful segments are reused, so an interrupted batch can resume.
"""
import argparse
import json
import sys
from pathlib import Path

ROOT=Path(__file__).resolve().parents[1]
parser=argparse.ArgumentParser()
parser.add_argument('--lora-root',default='D:/GitClone/LoRA')
parser.add_argument('--chapter',default='chapter01')
args=parser.parse_args()
sys.path.insert(0,args.lora_root)
from app import AzurLaneTTS
import numpy as np
import soundfile as sf
from scipy.signal import resample_poly

chapter_path=ROOT/f'JanusSpire2/story/{args.chapter}.json'
chapter=json.loads(chapter_path.read_text(encoding='utf-8'))
master=ROOT/f'temp/story/voice/{args.chapter}'
out=ROOT/f'JanusSpire2/audio/story/{args.chapter}'
master.mkdir(parents=True,exist_ok=True);out.mkdir(parents=True,exist_ok=True)
tts=AzurLaneTTS()
report=[]
for i,line in enumerate(chapter['lines']):
    if 'voice' not in line:continue
    wav=master/(line['id']+'.wav')
    info=wav.with_suffix('.json')
    text=line['text']['jpn']
    if not wav.exists() or not info.exists() or json.loads(info.read_text(encoding='utf-8')).get('text')!=text:
        print(f'GENERATING {line["id"]}: {text}',flush=True)
        tts.synthesize(text,voice='al-ship-20135-ja',output=wav,steps=40,seed=1200+i,caption=line['caption'])
    data,sr=sf.read(wav,dtype='float32',always_2d=True)
    data=data.mean(axis=1)
    if len(data)<sr*.3 or not np.isfinite(data).all() or np.max(np.abs(data))<.001:
        raise RuntimeError(f'Invalid/silent audio: {wav}')
    # Trim only long digital/synthesis silence, retaining natural breathing tails.
    active=np.flatnonzero(np.abs(data)>.004)
    if len(active):data=data[max(0,active[0]-int(sr*.16)):min(len(data),active[-1]+int(sr*.28))]
    peak=float(np.max(np.abs(data)))
    if peak>.95:data*=.95/peak
    data=resample_poly(data,2,3)
    dest=out/line['voice']
    # libsndfile's Windows Vorbis writer is more reliable with bounded blocks.
    with sf.SoundFile(dest,'w',samplerate=32000,channels=1,format='OGG',subtype='VORBIS') as stream:
        for start in range(0,len(data),4096):stream.write(data[start:start+4096])
    if sf.info(dest).frames != len(data):raise RuntimeError(f'Incomplete Vorbis file: {dest}')
    line['voice_seconds']=round(len(data)/32000,3)
    report.append(dict(id=line['id'],seconds=line['voice_seconds'],bytes=dest.stat().st_size,peak=peak,text=text))
    chapter_path.write_text(json.dumps(chapter,ensure_ascii=False,indent=2)+'\n',encoding='utf-8')
    print(f'READY {line["id"]}: {line["voice_seconds"]}s {dest.stat().st_size}B',flush=True)
(master/'report.json').write_text(json.dumps(report,ensure_ascii=False,indent=2),encoding='utf-8')
print(f'COMPLETE: {len(report)} segments; {sum(x["seconds"] for x in report):.2f}s; {sum(x["bytes"] for x in report)}B',flush=True)
