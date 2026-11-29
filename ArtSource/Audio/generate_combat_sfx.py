"""Original Dungeon Matcher synthesis; standard-library-only, deterministic PCM exports.

Run from any directory: python ArtSource/Audio/generate_combat_sfx.py
No samples, external service, or downloaded audio are used. The clips deliberately
leave headroom; runtime gains and the six-voice budget are in CombatSoundMix.
"""
from pathlib import Path
import array
import hashlib
import json
import math
import random
import wave

ROOT = Path(__file__).resolve().parents[2]
OUT = ROOT / "Assets/_Game/Resources/Audio/Combat"
RATE = 44100
PEAK = 0.68
TAU = 2 * math.pi


def tone(t, freq, decay, overtone=0.15):
    return (math.sin(TAU * freq * t) + overtone * math.sin(TAU * freq * 2.01 * t)) * math.exp(-t / decay)


def chip(t, frequency, decay):
    # A few low harmonics keep chip transients clear on phone speakers.
    phase = TAU * frequency * t
    body = math.sin(phase) - math.sin(3 * phase) / 9 + math.sin(5 * phase) / 25
    return body * math.exp(-t / decay)


def sweep(t, high, low, decay):
    # Integral of an exponential frequency glide, without discontinuous phase.
    phase = low * t + (high - low) * decay * (1 - math.exp(-t / decay))
    return math.sin(TAU * phase)


def pluck(t, freq, decay):
    if t < 0:
        return 0.0
    return sum(math.sin(TAU * freq * k * t) * math.exp(-t * k / decay) / (k * k)
               for k in range(1, 7))


def sequence(t, notes, spacing, decay=0.15):
    return sum(pluck(t - i * spacing, note, decay) for i, note in enumerate(notes) if t >= i * spacing)


DURATIONS = {
    "GemMatch": .19, "GemLand": .085, "Explosion": .235, "PoisonBurst": .34,
    "Healing": .43, "ShieldGain": .30, "ShieldHit": .155, "PlayerHit": .16,
    "EnemyHit": .12, "PoisonTick": .105, "BardleyAbility": .57,
    "RattlebonesAbility": .52, "EnemyAbility": .285,
    "Swap": .065, "InvalidSwap": .105, "SpecialCreated": .21,
    "BlockerHit": .10, "BlockerBreak": .16, "CrystalCharge": .20, "CrystalImpact": .32,
}
VARIANTS = {"GemMatch", "GemLand", "Explosion", "EnemyHit", "Swap", "InvalidSwap", "SpecialCreated", "BlockerHit", "BlockerBreak"}
NEW_CUES = {"Swap", "InvalidSwap", "SpecialCreated", "BlockerHit", "BlockerBreak", "CrystalCharge", "CrystalImpact"}


def make(name, duration, variant=0):
    rng = random.Random("Dungeon Matcher original SFX " + name + (str(variant) if variant else ""))
    low = 0.0
    values = []
    for i in range(round(duration * RATE)):
        t = i / RATE * (1 + variant * .012)
        noise = rng.uniform(-1, 1)
        low += .12 * (noise - low)
        high = noise - low
        if name == "GemMatch":
            value = chip(t, 1046.5, .027) + .38 * chip(t, 1568, .034) + .055 * high * math.exp(-t / .006)
        elif name == "GemLand":
            value = chip(t, 349, .013) + .18 * chip(t, 698, .008) + .10 * low * math.exp(-t / .006)
        elif name == "Explosion":
            value = .65 * chip(t, 147, .040) + .35 * chip(t, 98, .048) + 1.55 * low * math.exp(-t / .045)
            value += .28 * high * math.exp(-t / .012)
        elif name == "PoisonBurst":
            value = 1.1 * low * math.exp(-t / .10) + .08 * high * math.exp(-t / .07)
            for start, freq in [(0, 530), (.07, 720), (.13, 430)]:
                if t >= start:
                    value += .32 * sweep(t-start, freq, 180, .024) * math.exp(-(t-start) / .028)
        elif name == "Healing":
            value = sequence(t, [659.25, 783.99, 1046.50, 1318.5], .055, .10)
        elif name == "ShieldGain":
            value = tone(t, 523.25, .075) + .55 * tone(t, 1046.5, .082) + .27 * tone(t, 1568, .05)
        elif name == "ShieldHit":
            value = tone(t, 784, .034) + .35 * tone(t, 1681, .023) + .22 * high * math.exp(-t/.012)
        elif name == "PlayerHit":
            value = chip(t, 165, .025) + .42 * chip(t, 123, .032) + .72 * low * math.exp(-t/.020) + .08 * high * math.exp(-t/.006)
        elif name == "EnemyHit":
            value = chip(t, 247, .018) + .30 * chip(t, 165, .023) + .65 * low * math.exp(-t/.013)
        elif name == "PoisonTick":
            value = sweep(t, 650, 220, .013) * math.exp(-t/.017) + .22 * low * math.exp(-t/.02)
        elif name == "BardleyAbility":
            # A tiny plucked lute flourish in C minor, brightened by the final octave.
            value = sequence(t, [261.63, 392, 523.25, 622.25, 783.99, 1046.5], .046, .12)
        elif name == "RattlebonesAbility":
            # Crown chime over a compact bone rattle; regal, lightly spooky, never shrill.
            value = sequence(t, [392, 523.25, 783.99, 1046.5], .065, .12)
            value += .26 * low * math.exp(-t/.07) * (.65 + .35 * math.cos(TAU * 42 * t))
        elif name == "Swap":
            value = chip(t, 587, .011) + .14 * chip(t, 880, .014) + .08 * high * math.exp(-t/.005)
        elif name == "InvalidSwap":
            value = chip(t, 294, .014) + (.46 * chip(t-.026, 220, .017) if t >= .026 else 0)
        elif name == "SpecialCreated":
            value = sequence(t, [1046.5, 1318.5, 1568], .028, .045)
        elif name == "BlockerHit":
            value = tone(t, 270, .018) + .8 * low * math.exp(-t/.02)
        elif name == "BlockerBreak":
            value = sweep(t, 430, 125, .018) * math.exp(-t/.024) + 1.2 * low * math.exp(-t/.035)
        elif name == "CrystalCharge":
            value = sweep(t, 520, 1046.5, .06) * math.exp(-t/.055) + .2 * tone(t, 1568, .05)
        elif name == "CrystalImpact":
            value = tone(t, 523.25, .065) + .5 * tone(t, 1046.5, .07) + .3 * tone(t, 1568, .045) + .5 * low * math.exp(-t/.04)
        else:
            value = tone(t, 196, .05) + .38 * tone(t, 293.66, .07) + .18 * sweep(t, 630, 330, .03) * math.exp(-t/.045)
        # Quiet 1.5ms attack and 15ms fade prevent clicks at file boundaries.
        age = i / RATE
        fade = min(1, age / .0015, (duration - age) / .015)
        values.append(value * max(0, fade))
    if variant or name in NEW_CUES:
        # Remove residual DC through the same envelope, preserving quiet ends.
        # Retain the original base-clip processing for playback-level consistency.
        envelope = [max(0, min(1, i / RATE / .0015, (duration - i / RATE) / .015))
                    for i in range(len(values))]
        offset = sum(values) / sum(envelope)
        values = [value - offset * fade for value, fade in zip(values, envelope)]
    scale = PEAK / max(abs(v) for v in values)
    pcm = array.array("h", (round(v * scale * 32767) for v in values))
    return pcm


def main():
    OUT.mkdir(parents=True, exist_ok=True)
    report = {"sample_rate": RATE, "channels": 1, "sample_bits": 16,
              "authorship": "Original local deterministic synthesis; no external samples.", "clips": {}}
    exports = [(name, duration, variant) for name, duration in DURATIONS.items()
               for variant in range(4 if name in VARIANTS else 1)]
    for name, duration, variant in exports:
        pcm = make(name, duration, variant)
        filename = name + ("_" + str(variant) if variant else "")
        path = OUT / (filename + ".wav")
        with wave.open(str(path), "wb") as output:
            output.setparams((1, 2, RATE, len(pcm), "NONE", "not compressed"))
            output.writeframes(pcm.tobytes())
        peak = max(abs(v) for v in pcm) / 32768
        rms = math.sqrt(sum(v * v for v in pcm) / len(pcm)) / 32768
        report["clips"][filename] = {"seconds": len(pcm) / RATE, "peak_dbfs": round(20*math.log10(peak), 3),
                                 "rms_dbfs": round(20*math.log10(rms), 3),
                                 "sha256": hashlib.sha256(path.read_bytes()).hexdigest()}
    (Path(__file__).parent / "sfx_manifest.json").write_text(json.dumps(report, indent=2) + "\n")
    print(f"Generated {len(exports)} original mono PCM clips; peak ceiling {20*math.log10(PEAK):.2f} dBFS.")


if __name__ == "__main__":
    main()
