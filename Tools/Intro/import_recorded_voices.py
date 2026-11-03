"""Import user-owned numbered takes and author a separate lab-radio sound bed.

Run with bundled Python. Optional dependencies live in Logs/Intro/AudioDeps.
Original MP3s in ThoaiNV are never modified. No network assets are downloaded.
"""
from pathlib import Path
import sys, json, re, hashlib, uuid
root = Path(__file__).resolve().parents[2]
sys.path.insert(0, str(root/'Logs/Intro/AudioDeps'))
import numpy as np
import soundfile as sf
from scipy import signal

SR = 48000
rng = np.random.default_rng(617)
out = root/'Assets/Resources/Intro'
qa = root/'Logs/Intro/RecordedVoiceQA'
qa.mkdir(parents=True, exist_ok=True)

def load(path):
    x, sr = sf.read(path, always_2d=True)
    x = x.mean(axis=1)
    if sr != SR:
        from math import gcd
        g = gcd(sr, SR)
        x = signal.resample_poly(x, SR//g, sr//g)
    return x

def band(x, low=160, high=4400):
    return signal.sosfilt(signal.butter(3, [low,high], btype='bandpass', fs=SR, output='sos'), x)

def fade(x, seconds=.02):
    x=x.copy(); n=min(int(seconds*SR),len(x)//2)
    x[:n]*=np.linspace(0,1,n); x[-n:]*=np.linspace(1,0,n)
    return x

def peak(x, value=.85):
    return x * value / max(np.max(np.abs(x)), 1e-9)

def write(path,x):
    sf.write(path,x,SR,subtype='PCM_16')
    meta=Path(str(path)+'.meta')
    if not meta.exists(): meta.write_text('fileFormatVersion: 2\nguid: '+uuid.uuid4().hex+'\n')

data=json.loads((out/'MissionDialogue.json').read_text(encoding='utf-8'))
files={int(re.search(r'RAVEN\s+(\d+)',p.name).group(1)):p for p in (root/'ThoaiNV').glob('RAVEN *.mp3')}
assert set(files)==set(range(1,15)), 'Need exactly 14 numbered takes'
manifest=[]; voices={}
for i,cue in enumerate(data['cues'],1):
    source=files[i]; x=load(source)
    # Remove only exterior digital silence, retain breaths and 60 ms safety handles.
    active=np.flatnonzero(np.abs(x)>.002)
    first=max(0,active[0]-int(.06*SR)); last=min(len(x),active[-1]+int(.08*SR))
    x=fade(x[first:last],.008)
    if i in (2,3,6,10,13):
        x=.62*x+.38*band(x)  # Mild communication-mic colour, preserve intelligibility.
    rms=np.sqrt(np.mean(x*x)); gain=min(2.5,.105/max(rms,1e-9),.88/max(abs(x)))
    x*=gain
    write(out/'MissionVoice'/f'RAVEN_{i:02}.wav',x); voices[i]=x
    cue['voice']='User supplied English recording'
    cue['rate']=0
    if i==9: cue['start']=77.5;cue['end']=82.6
    assert len(x)/SR <= cue['end']-cue['start'], (i,len(x)/SR)
    manifest.append(dict(id=cue['id'],source=str(source.relative_to(root)),sha256=hashlib.sha256(source.read_bytes()).hexdigest(),
                         duration=round(len(x)/SR,4),trimStart=round(first/SR,4),peak=round(float(max(abs(x))),4)))
data['voiceSource']='ThoaiNV user supplied English recordings'
(out/'MissionDialogue.json').write_text(json.dumps(data,ensure_ascii=False,indent=2)+'\n',encoding='utf-8')

# A single mic captures the room: no exaggerated stereo movement in a radio call.
duration=23; n=duration*SR; t=np.arange(n)/SR
stems={key:np.zeros(n) for key in ('alarm','creature','heavy_steps','running','panic')}
def add(key, x, at, gain=1):
    offset=int(at*SR); count=min(len(x),n-offset)
    if count>0: stems[key][offset:offset+count]+=x[:count]*gain

# Two-tone evacuation siren with a little harshness and room reflections.
freq=620+210*np.sin(2*np.pi*.66*t)
phase=np.cumsum(freq)*2*np.pi/SR
stems['alarm']=.095*(np.sin(phase)+.22*np.sin(phase*3))*(.72+.28*np.sin(2*np.pi*1.3*t)**2)

monster=load(root/'Assets/Resources/Audio/Monsters/ReaperAttack.wav')
for at,rate,gain in [(3.5,.72,.20),(10.1,.58,.28),(17.3,.65,.34)]:
    slowed=signal.resample(monster,int(len(monster)/rate))
    add('creature',fade(peak(band(slowed,80,2400))),at,gain)

# Heavy approaching footsteps: layered low thud, hard-floor click and scraping grit.
for j,at in enumerate([2.4,4.1,5.8,9.6,11.2,12.7,16.2,17.6,19.,20.3]):
    u=np.arange(int(.6*SR))/SR
    thud=np.sin(2*np.pi*(65*u-22*u*u))*np.exp(-u*12)
    grit=band(rng.normal(0,1,len(u)),250,2100)*np.exp(-u*35)
    add('heavy_steps',peak(fade(thud+.3*grit,.006)),at,.19+.009*j)

steps=[load(root/f'Assets/Resources/Audio/Player/Footstep{i}.ogg') for i in range(1,5)]
for begin,end in [(1.,5.),(7.1,12.2),(14.3,21.8)]:
    at=begin; j=0
    while at<end:
        foot=steps[j%4]; foot=signal.resample(foot,int(len(foot)*.76))
        u=np.arange(len(foot))/SR
        heel=rng.normal(0,.10,len(foot))*np.exp(-u*65)+.12*np.sin(2*np.pi*980*u)*np.exp(-u*48)
        add('running',fade(peak(foot+heel),.004),at,.11+rng.uniform(0,.06))
        at+=rng.uniform(.24,.34); j+=1

# Non-verbal crowd panic: existing player vocal hurt plus authored strained cries.
# These are sound-design vocalisations, not extra character dialogue or human recordings.
hurt=load(root/'Assets/Resources/Audio/Player/Hurt.ogg')
for at,rate in [(2.,1.12),(6.2,.93),(12.1,1.28),(18.9,1.05)]:
    add('panic',peak(fade(signal.resample(hurt,int(len(hurt)/rate)))),at,.16)
for at,base,seconds in [(4.8,295,1.1),(8.9,220,.8),(14.9,340,1.2),(20.2,260,.9)]:
    u=np.arange(int(seconds*SR))/SR
    f=base*(1+.11*np.sin(2*np.pi*4.8*u))*(1-.12*u/seconds)
    phase=np.cumsum(f)*2*np.pi/SR
    cry=sum(np.sin(phase*k)/k**1.3 for k in range(1,13))
    env=np.sin(np.pi*np.minimum(1,u/seconds))**.6
    cry=band(cry,550,2700)*env
    add('panic',peak(fade(cry,.05)),at,.11)

bed=sum(stems.values())
# Concrete laboratory reflections, then transmission coloration.
for delay,gain in [(.093,.22),(.177,.15),(.283,.10)]:
    k=int(delay*SR); bed[k:]+=sum(stems.values())[:-k]*gain
bed=band(np.tanh(bed*1.1),180,3600)
# Duck the captured room when Emma speaks, with smooth syllable envelope.
speech=np.zeros(n)
for number,offset in [(2,0),(3,13)]:
    v=voices[number]; k=int(offset*SR); count=min(len(v),n-k)
    speech[k:k+count]+=v[:count]
env=signal.sosfilt(signal.butter(2,5,fs=SR,output='sos'),abs(speech))
duck=1-.57*np.clip(env/.055,0,1)
bed=fade(bed*duck,.18)
bed*=min(1,.44/max(abs(bed)))
write(out/'Sound/LabDistress.wav',bed)
for key,x in stems.items():sf.write(qa/f'{key}.wav',peak(x,.65),SR,subtype='PCM_16')
preview=np.clip(speech+bed*.75,-.98,.98)
sf.write(qa/'Emma_Distress_Preview.wav',preview,SR,subtype='PCM_16')
(out/'RecordedVoiceManifest.json').write_text(json.dumps(manifest,indent=2)+'\n',encoding='utf-8')
meta=out/'RecordedVoiceManifest.json.meta'
if not meta.exists():meta.write_text('fileFormatVersion: 2\nguid: '+uuid.uuid4().hex+'\n')
print(json.dumps(manifest,indent=2))
print('LAB_BED_SECONDS',len(bed)/SR,'PEAK',float(max(abs(bed))))
