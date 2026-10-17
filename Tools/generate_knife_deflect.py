"""Generate the original metallic 'keng' sound used only on successful deflects."""
import math
import random
import struct
import wave
from pathlib import Path

rate = 44100
randomizer = random.Random(17102026)
samples = []
for i in range(round(rate * .36)):
    t = i / rate
    attack = min(1, t / .0007)
    ring = sum(amplitude * math.sin(2 * math.pi * frequency * t) * math.exp(-t / decay)
               for frequency, amplitude, decay in [(1460, 1, .07), (2186, .65, .095), (3611, .42, .05), (5370, .2, .028)])
    transient = randomizer.uniform(-1, 1) * .65 * math.exp(-t / .006)
    samples.append((ring + transient) * attack * min(1, (.36 - t) / .02))
scale = .8 / max(abs(sample) for sample in samples)
path = Path(__file__).resolve().parents[1] / 'Assets/Resources/Audio/Weapons/KnifeDeflect.wav'
with wave.open(str(path), 'wb') as output:
    output.setparams((1, 2, rate, 0, 'NONE', 'not compressed'))
    output.writeframes(b''.join(struct.pack('<h', round(sample * scale * 32767)) for sample in samples))
print(path)
