"""Generate original, short mono game effects. No external samples or dependencies."""
from pathlib import Path
import math
import random
import re
import struct
import sys
import uuid
import wave

ROOT = Path(__file__).resolve().parents[1]
DEST = ROOT / 'Assets/Lemko/Resources/Sfx'
RATE = 44100
rng = random.Random(704)


def tone(freq, duration, end=None):
    result = []
    phase = 0.0
    for i in range(round(duration * RATE)):
        t = i / RATE
        phase += 2 * math.pi * (freq + ((end or freq) - freq) * t / duration) / RATE
        envelope = min(1, t / .006) * math.exp(-5 * t / duration) * min(1, (duration - t) / .015)
        result.append(envelope * (math.sin(phase) + .18 * math.sin(phase * 2)))
    return result


def notes(frequencies, step=.12, duration=.25):
    result = [0.0] * round((step * (len(frequencies) - 1) + duration) * RATE)
    for n, frequency in enumerate(frequencies):
        start = round(n * step * RATE)
        for i, value in enumerate(tone(frequency, duration)):
            if start + i < len(result):
                result[start + i] += value
    return result


def rustle(duration):
    result, filtered = [], 0.0
    for i in range(round(duration * RATE)):
        t = i / (duration * RATE)
        filtered = .83 * filtered + .17 * rng.uniform(-1, 1)
        result.append(filtered * math.sin(math.pi * t) ** 2)
    return result


def button_press():
    # A short damped wooden/mechanical tap, rather than a pitched UI beep.
    noise = random.Random(19)
    body = tone(170, .065, 90)
    return [value * .6 + noise.uniform(-1, 1) * math.exp(-i / (RATE * .007)) * min(1, i / (RATE * .002))
            for i, value in enumerate(body)]


effects = {
    'click': button_press(),
    'hover': tone(740, .045, 620),
    'correct': notes([523.25, 659.25, 783.99], .085, .24),
    'wrong': notes([261.63, 220], .13, .22),
    'flip': rustle(.13),
    'match': notes([659.25, 987.77], .1, .3),
    'pickup': tone(460, .17, 880),
    'drop': tone(210, .13, 110),
    'heart': tone(185, .2, 130),
    'star': notes([1046.5, 1318.51], .1, .32),
    'fanfare': notes([523.25, 659.25, 783.99, 1046.5], .17, .5),
    'whoosh': notes([392, 523.25], .1, .22),
}

DEST.mkdir(parents=True, exist_ok=True)
folder_meta = DEST.with_suffix('.meta')
if not folder_meta.exists():
    folder_meta.write_text(f'fileFormatVersion: 2\nguid: {uuid.uuid4().hex}\nfolderAsset: yes\nDefaultImporter:\n  externalObjects: {{}}\n  userData: \n  assetBundleName: \n  assetBundleVariant: \n')
template = (ROOT / 'Assets/Lemko/Audio/Pronunciation/audio_bell_pepper.wav.meta').read_text()
written = 0
for name, samples in effects.items():
    if len(sys.argv)>1 and name not in sys.argv[1:]:
        continue
    written += 1
    peak = max(abs(x) for x in samples)
    gain = {'click': .38, 'hover': .12, 'whoosh': .22, 'wrong': .32, 'heart': .32}.get(name, .55) / peak
    path = DEST / (name + '.wav')
    with wave.open(str(path), 'wb') as output:
        output.setparams((1, 2, RATE, 0, 'NONE', 'not compressed'))
        output.writeframes(struct.pack('<' + 'h' * len(samples), *(round(x * gain * 32767) for x in samples)))
    meta = Path(str(path) + '.meta')
    if not meta.exists():
        text = re.sub(r'guid: \w+', 'guid: ' + uuid.uuid4().hex, template, count=1)
        meta.write_text(text.replace('normalize: 1', 'normalize: 0').replace('preloadAudioData: 0', 'preloadAudioData: 1'))
print(f'Generated {written} effects in {DEST}')
