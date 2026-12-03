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
parser.add_argument('--chapter',nargs='+',default=['chapter01'])
args=parser.parse_args()
sys.path.insert(0,args.lora_root)
from app import AzurLaneTTS
import numpy as np
import soundfile as sf
from scipy.signal import resample_poly

tts=AzurLaneTTS()
for chapter_name in args.chapter:
    chapter_path=ROOT/f'JanusSpire2/story/{chapter_name}.json'
    chapter=json.loads(chapter_path.read_text(encoding='utf-8'))
    master=ROOT/f'temp/story/voice/{chapter_name}'
    out=ROOT/f'JanusSpire2/audio/story/{chapter_name}'
    master.mkdir(parents=True,exist_ok=True);out.mkdir(parents=True,exist_ok=True)
    report=[]
    base_seed=2200 + int(''.join(c for c in chapter_name if c.isdigit()) or '1') * 1000
    for i,line in enumerate(chapter['lines']):
        if 'voice' not in line:continue
        wav=master/(line['id']+'.wav')
        info=wav.with_suffix('.json')
        text=line['text']['jpn']
        reference=line.get('voice_reference','default')
        previous=json.loads(info.read_text(encoding='utf-8')) if info.exists() else {}
        if not wav.exists() or previous.get('text')!=text or (chapter_name!='chapter01' and (previous.get('caption')!=line['caption'] or previous.get('voice_reference')!=reference)):
            print(f'GENERATING {line["id"]}: {text}',flush=True)
            if reference=='maid_login':
                # The user-supplied original clip conditions the shy/maid delivery.
                # Keep source audio out of the shipped PCK; only new speech is exported.
                from irodori_tts.inference_runtime import SamplingRequest, save_wav
                tts._load()
                request=SamplingRequest(text=text,caption=line['caption'],
                    ref_wav=str(ROOT/'temp/story/references/maid_login.wav'),
                    lora_adapter=str(Path(args.lora_root)/'models/azurlane/adapter'),
                    num_steps=40,seed=base_seed+i,num_candidates=1,decode_mode='sequential')
                result=tts.runtime.synthesize(request,log_fn=lambda msg:print(msg,flush=True))
                save_wav(wav,result.audio,result.sample_rate)
                info.write_text(json.dumps(dict(text=text,seed=result.used_seed,steps=40,
                    voice='al-ship-20135-ja',sample_rate=result.sample_rate,
                    watermarked=tts.runtime.watermarker.ready),ensure_ascii=False,indent=2),encoding='utf-8')
            elif reference=='default':
                tts.synthesize(text,voice='al-ship-20135-ja',output=wav,steps=40,seed=base_seed+i,caption=line['caption'])
            else:raise ValueError(f'Unknown voice reference: {reference}')
            metadata=json.loads(info.read_text(encoding='utf-8'))
            metadata.update(caption=line['caption'],voice_reference=reference)
            info.write_text(json.dumps(metadata,ensure_ascii=False,indent=2),encoding='utf-8')
        data,sr=sf.read(wav,dtype='float32',always_2d=True)
        data=data.mean(axis=1)
        if len(data)<sr*.3 or not np.isfinite(data).all() or np.max(np.abs(data))<.001:
            raise RuntimeError(f'Invalid/silent audio: {wav}')
        # Trim only long digital/synthesis silence, retaining natural breathing tails.
        active=np.flatnonzero(np.abs(data)>.001)
        if len(active):
            start=max(0,active[0]-int(sr*.28))
            # Preserve quiet initial whimpers, breaths and soft hesitations.
            if start<int(sr*.7):start=0
            data=data[start:min(len(data),active[-1]+int(sr*.35))]
        peak=float(np.max(np.abs(data)))
        if peak>.95:data*=.95/peak
        data=resample_poly(data,2,3)
        dest=out/line['voice']
        # libsndfile's Windows Vorbis writer is more reliable with bounded blocks.
        partial=dest.with_suffix('.ogg.partial')
        with sf.SoundFile(partial,'w',samplerate=32000,channels=1,format='OGG',subtype='VORBIS') as stream:
            for start in range(0,len(data),4096):stream.write(data[start:start+4096])
        if sf.info(partial).frames != len(data):raise RuntimeError(f'Incomplete Vorbis file: {partial}')
        partial.replace(dest)
        line['voice_seconds']=round(len(data)/32000,3)
        report.append(dict(id=line['id'],seconds=line['voice_seconds'],bytes=dest.stat().st_size,peak=peak,text=text))
        chapter_path.write_text(json.dumps(chapter,ensure_ascii=False,indent=2)+'\n',encoding='utf-8')
        print(f'READY {line["id"]}: {line["voice_seconds"]}s {dest.stat().st_size}B',flush=True)
    (master/'report.json').write_text(json.dumps(report,ensure_ascii=False,indent=2),encoding='utf-8')
    print(f'COMPLETE {chapter_name}: {len(report)} segments; {sum(x["seconds"] for x in report):.2f}s; {sum(x["bytes"] for x in report)}B',flush=True)
