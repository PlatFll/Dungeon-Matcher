"""Render the menu chip sounds from short pitched envelopes, without external samples."""
from pathlib import Path
import math
import random
import struct
import wave

RATE = 44100
OUTPUT = Path(__file__).resolve().parents[1] / "Assets/_Game/Resources/Audio/Menu"

# (Duration, noise decay, notes). A note is (onset, pitch, level, decay).
# Adjacent actions use one timbre. Only confirmations earn a second pitched step.
CUES = {
    "Press":    (.067, .006, [(0, 392, .76, .013)]),
    "PressAlt": (.066, .006, [(0, 370, .73, .013)]),
    "Page":     (.106, .009, [(0, 392, .44, .014), (.022, 523, .62, .019)]),
    "Socket":   (.138, .008, [(0, 494, .48, .016), (.027, 740, .67, .023)]),
    "Coin":     (.165, .005, [(0, 988, .50, .016), (.040, 1319, .62, .029)]),
    "Level":    (.240, .006, [(0, 523, .65, .025), (.053, 659, .61, .028), (.100, 784, .58, .039)]),
    "Release":  (.098, .006, [(0, 587, .55, .014), (.023, 440, .49, .016)]),
    "Denied":   (.092, .009, [(0, 220, .63, .020)]),
}

def render(name, spec, seed):
    duration, noise_decay, strikes = spec
    rng = random.Random(seed)
    data = []
    last = 0.0
    for i in range(round(RATE * duration)):
        t = i / RATE
        grain = rng.uniform(-1, 1)
        filtered = .83 * last + .17 * grain
        last = filtered
        sample = .14 * filtered * math.exp(-t / noise_decay)
        for start, frequency, amplitude, decay in strikes:
            age = t - start
            if age >= 0:
                attack = 1 - math.exp(-age / .0018)
                phase = math.tau * frequency * age
                # Fixed odd partials: a rounded pulse on the attack, then a soft triangle.
                triangle = math.sin(phase) - math.sin(3 * phase) / 9 + math.sin(5 * phase) / 25
                edge_tone = (.24 * math.sin(3 * phase) + .11 * math.sin(5 * phase)) * math.exp(-age / .009)
                sample += amplitude * attack * math.exp(-age / decay) * (triangle + edge_tone)
        edge = min(1, t / .0015, max(0, (duration - t - 1/RATE) / .009))
        data.append(sample * edge)
    gain = .55 / max(abs(value) for value in data)
    with wave.open(str(OUTPUT / (name + ".wav")), "wb") as clip:
        clip.setparams((1, 2, RATE, 0, "NONE", "not compressed"))
        clip.writeframes(b"".join(struct.pack("<h", round(value * gain * 32767)) for value in data))

if __name__ == "__main__":
    OUTPUT.mkdir(parents=True, exist_ok=True)
    for index, (cue, spec) in enumerate(CUES.items()):
        render(cue, spec, 12479 + index)
