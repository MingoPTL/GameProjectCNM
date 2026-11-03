"""Author the 61–85 second watcher cue; breath pulses match the visual 4.8s clock.
Uses existing project creature audio plus original filtered-noise breath synthesis.
"""
from pathlib import Path
import sys, uuid
root=Path(__file__).resolve().parents[2]
sys.path.insert(0,str(root/'Logs/Intro/AudioDeps'))
import numpy as np
import soundfile as sf
from scipy import signal
sr=48000;duration=24;rng=np.random.default_rng(155)
mix=np.zeros(duration*sr)
def insert(x,at,gain=1):
    start=int(at*sr);count=min(len(x),len(mix)-start)
    mix[start:start+count]+=x[:count]*gain
def filter(x,lo,hi):
    return signal.sosfilt(signal.butter(3,[lo,hi],fs=sr,btype='bandpass',output='sos'),x)
for cycle in range(4):
    # Soft inhale precedes a damp, rough exhale. The first plume starts at t=64.
    t=np.arange(int(1.3*sr))/sr
    inhale=filter(rng.normal(0,1,len(t)),160,1500)*np.sin(np.pi*t/1.3)**1.6
    insert(inhale,1.4+cycle*4.8,.17)
    t=np.arange(int(2.1*sr))/sr
    env=np.sin(np.pi*t/2.1)**.8
    air=filter(rng.normal(0,1,len(t)),85,2100)
    rasp=np.sin(2*np.pi*52*t+.45*np.sin(2*np.pi*17*t))*(1+.3*np.sin(2*np.pi*8*t))
    insert((air*.48+rasp*.11)*env,3+cycle*4.8,.72)

voice,original_sr=sf.read(root/'Assets/Resources/Audio/Monsters/ReaperAttack.wav',always_2d=True)
voice=voice.mean(axis=1)
voice=signal.resample(voice,int(len(voice)*sr/original_sr/.68))
voice=filter(voice,65,1250)
voice/=max(np.max(abs(voice)),1e-8)
# Slow throat growls, not full attack roars. Leave gaps for the observer's lines.
for at,gain in [(6.1,.30),(14.8,.36),(20.0,.42)]:
    length=min(len(voice),int(2.4*sr));clip=voice[:length].copy()
    clip*=np.sin(np.linspace(0,np.pi,length))**.5
    insert(clip,at,gain)
dry=mix.copy()
for delay,gain in [(.16,.13),(.29,.075)]:
    offset=int(delay*sr);mix[offset:]+=dry[:-offset]*gain
mix=filter(mix,60,2300)
mix*=min(1,.75/max(abs(mix)))
mix[:sr]*=np.linspace(0,1,sr);mix[-sr:]*=np.linspace(1,0,sr)
path=root/'Assets/Resources/Intro/Sound/WatcherBreathing.wav'
sf.write(path,mix,sr,subtype='PCM_16')
meta=Path(str(path)+'.meta')
if not meta.exists():meta.write_text('fileFormatVersion: 2\nguid: '+uuid.uuid4().hex+'\n')
assert np.isfinite(mix).all() and max(abs(mix))<.99
print('WATCHER_AUDIO_PASS seconds=',len(mix)/sr,'peak=',max(abs(mix)))
