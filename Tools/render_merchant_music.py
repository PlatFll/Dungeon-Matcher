"""Render the original shop waltz to a mono WAV. Usage: python render_merchant_music.py OUTPUT.wav"""
from array import array
from functools import lru_cache
from math import exp, pi, sin
from pathlib import Path
import sys
import wave

RATE = 32000
BEAT = .6
# Root, upper voicing, and melody. Melody entries are (beat, MIDI pitch, beats held).
BARS = [
    (50, (57, 62, 65), [(0, 69, .8), (1, 72, .45), (1.6, 69, .8)]),
    (43, (58, 62, 67), [(.5, 67, .8), (1.5, 65, 1.1)]),
    (48, (58, 64, 67), [(0, 64, .45), (.55, 67, .85), (2, 70, .65)]),
    (41, (57, 60, 65), [(0, 69, 1.65)]),
    (46, (57, 62, 65), [(0, 65, .8), (1, 69, .45), (1.6, 72, .95)]),
    (43, (58, 62, 67), [(.45, 70, .9), (1.5, 67, .8)]),
    (45, (55, 61, 64), [(0, 64, .8), (1.5, 61, .4), (2, 64, .65)]),
    (50, (57, 62, 65), [(0, 62, 1.75)]),
    (53, (57, 60, 65), [(.5, 69, .4), (1, 72, .9), (2, 76, .6)]),
    (48, (55, 60, 64), [(0, 74, 1.2), (1.5, 72, .9)]),
    (46, (57, 62, 65), [(0, 70, .8), (1, 69, .45), (1.6, 65, .8)]),
    (41, (57, 60, 65), [(.45, 67, .45), (1, 69, 1.25)]),
    (43, (58, 62, 67), [(0, 70, .85), (1, 67, .45), (1.6, 62, .9)]),
    (46, (57, 62, 65), [(.5, 65, .85), (1.5, 69, .9)]),
    (45, (55, 61, 64), [(0, 67, .85), (1, 64, .55), (2, 61, .75)]),
    (50, (57, 62, 65), [(0, 62, 1.55), (2.5, 65, .35)]),
]


@lru_cache(maxsize=None)
def voice(pitch, length, instrument):
    hz = 440 * 2 ** ((pitch - 69) / 12)
    decay, attack, release, partials = {
        'lute': (2.8, .007, .16, ((1, 1), (2, .32), (3, .19), (5, .07))),
        'bass': (2.2, .015, .10, ((1, 1), (2, .47), (3, .18))),
        'keys': (2.9, .010, .24, ((1, 1), (2, .19), (3.99, .18))),
    }[instrument]
    sound = array('f')
    held = length * BEAT
    for n in range(round((held + release) * RATE)):
        t = n / RATE
        phase = 2 * pi * hz * t
        body = sum(gain * sin(ratio * phase) * exp(-t * (ratio - 1))
                   for ratio, gain in partials)
        env = min(1, t / attack) * exp(-decay * t) * min(1, (held + release - t) / release)
        sound.append(body * env)
    return sound


def render(path):
    mix = array('f', [0]) * round(len(BARS) * 3 * BEAT * RATE)

    def note(beat, pitch, length, instrument, gain):
        start = round(beat * BEAT * RATE)
        for n, value in enumerate(voice(pitch, length, instrument)):
            mix[(start + n) % len(mix)] += gain * value

    for i, (root, chord, melody) in enumerate(BARS):
        bar = i * 3
        note(bar, root, 1.3, 'bass', .68)
        if i % 4 == 2:
            note(bar + 2.5, root + 7, .38, 'bass', .30)
        for beat, gain in [(1.015, .24), (2.03, .18)]:
            for j, pitch in enumerate(chord):
                note(bar + beat + j * .024, pitch, .50, 'lute', gain)
        for beat, pitch, length in melody:
            note(bar + beat, pitch, length, 'keys', .62)

    # One quiet room reflection also wraps across the musical loop boundary.
    delay = round(.084 * RATE)
    reflected = array('f', (s + .09 * mix[i-delay] for i, s in enumerate(mix)))
    gain = 27000 / max(map(abs, reflected))
    pcm = array('h', (round(s * gain) for s in reflected))
    if sys.byteorder != 'little':
        pcm.byteswap()
    with wave.open(str(path), 'wb') as out:
        out.setparams((1, 2, RATE, 0, 'NONE', 'not compressed'))
        out.writeframes(pcm.tobytes())


if __name__ == '__main__':
    render(Path(sys.argv[1]))
