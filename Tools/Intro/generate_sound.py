"""Original deterministic synthetic temp sound design; no external samples."""
from pathlib import Path
import math, random, struct, wave, json, uuid
root=Path(__file__).resolve().parents[2]
out=root/'Assets/Resources/Intro/Sound'
out.mkdir(parents=True,exist_ok=True)
random.seed(614)
sr=24000
def write(name,duration,fn):
    low=0.; samples=bytearray()
    for i in range(int(sr*duration)):
        t=i/sr; noise=random.uniform(-1,1); low=low*.94+noise*.06
        v=fn(t,noise,low)*min(1,t*40,(duration-t)*40)
        samples.extend(struct.pack('<h',round(max(-.98,min(.98,v))*32767)))
    with wave.open(str(out/(name+'.wav')),'wb') as f:
        f.setnchannels(1);f.setsampwidth(2);f.setframerate(sr);f.writeframes(samples)
write('TransportDrone',8,lambda t,n,l: .23*math.sin(2*math.pi*58*t)+.11*math.sin(2*math.pi*116*t)*(1+.3*math.sin(2*math.pi*8*t))+.35*l+.035*n)
write('RadioStatic',4,lambda t,n,l: .18*(n-l)+.025*math.sin(2*math.pi*1800*t))
def engine_strike(t,n,l):
    # Three layers: sharp fuel ignition, low pressure thump, metal/air tail.
    # Soft limiting keeps the louder cinematic hit below digital clipping.
    crack=.95*n*math.exp(-t*5)
    pressure=.82*math.sin(2*math.pi*(48*t-1.8*t*t))*math.exp(-t*.95)
    tail=(1.5*l+.22*n+.12*math.sin(2*math.pi*127*t))*math.exp(-t*.55)
    alarm=.13*math.sin(2*math.pi*710*t)*(1 if t%1<.35 else 0)*min(1,t)
    return .94*math.tanh((crack+pressure+tail)*1.5)+alarm*.25
write('EngineStrike',5,engine_strike)
write('CrashRumble',8,lambda t,n,l: (.4*math.sin(2*math.pi*(41*t-.8*t*t))+.8*l+.3*n)*math.exp(-t*.5)+.07*math.sin(2*math.pi*1900*t)*math.exp(-t*.2))
# Stable .meta GUIDs are written once, never changed on regeneration.
for path in [root/'Assets/Scripts/AircraftSet.cs',root/'Assets/Resources/Intro/MissionDialogue.json',root/'Assets/Resources/Intro/MissionVoice',out]+list(out.glob('*.wav'))+list((root/'Assets/Resources/Intro/MissionVoice').glob('*.wav')):
    meta=Path(str(path)+'.meta')
    if not meta.exists():meta.write_text('fileFormatVersion: 2\nguid: '+uuid.uuid4().hex+'\n'+('folderAsset: yes\n' if path.is_dir() else ''),encoding='utf-8')
data=json.loads((root/'Assets/Resources/Intro/MissionDialogue.json').read_text())
for line in data['cues']:
    with wave.open(str(root/'Assets/Resources/Intro/MissionVoice'/(line['id']+'.wav'))) as f: length=f.getnframes()/f.getframerate()
    print(line['id'],round(length,2),'slot',line['end']-line['start'])
    assert length < line['end']-line['start'], 'Voice exceeds slot: '+line['id']
