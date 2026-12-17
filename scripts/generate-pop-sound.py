#!/usr/bin/env python3
"""Synthesises LaunchR's short bubble-"pop" sound effect.

Writes src/LaunchR.App/Assets/pop.wav (44.1 kHz, 16-bit mono PCM, ~140 ms).
Deterministic: noise uses a fixed seed, so re-running reproduces the same asset.
"""
import math
import random
import struct
import wave
from pathlib import Path

SAMPLE_RATE = 44100
DURATION = 0.14  # seconds
OUT = Path(__file__).resolve().parent.parent / "src" / "LaunchR.App" / "Assets" / "pop.wav"


def main() -> None:
    rng = random.Random(20261217)
    count = int(SAMPLE_RATE * DURATION)
    phase = 0.0
    samples: list[float] = []

    for i in range(count):
        t = i / SAMPLE_RATE

        # Pressure-release "bloop": fast downward pitch sweep with a quick decay.
        # Kept in a bright, higher register so it reads as a crisp bubble "pop".
        frequency = 320.0 + 1350.0 * math.exp(-t / 0.018)
        phase += 2.0 * math.pi * frequency / SAMPLE_RATE
        attack = 1.0 - math.exp(-t / 0.0007)
        swell = math.sin(phase) * math.exp(-t / 0.028)
        harmonic = 0.24 * math.sin(2.0 * phase) * math.exp(-t / 0.013)
        tail = 0.16 * math.sin(2.0 * math.pi * 380.0 * t) * math.exp(-t / 0.045) * (1.0 - math.exp(-t / 0.003))

        # Short broadband click for the burst, and a small high "ping" for snap.
        click = (
            0.50 * (rng.random() * 2.0 - 1.0) * math.exp(-t / 0.0013)
            if t < 0.02
            else 0.0
        )
        ping = (
            0.24
            * math.sin(2.0 * math.pi * 2800.0 * t)
            * math.exp(-t / 0.005)
            * (1.0 - math.exp(-t / 0.0003))
        )

        value = attack * (0.88 * swell + harmonic + tail + click) + ping

        # Fade the last 12 ms to zero to avoid a trailing click.
        remaining = DURATION - t
        if remaining < 0.012:
            value *= max(0.0, remaining / 0.012)
        samples.append(value)

    peak = max(abs(sample) for sample in samples)
    gain = 0.82 / peak
    pcm = [max(-32768, min(32767, int(round(sample * gain * 32767.0)))) for sample in samples]

    OUT.parent.mkdir(parents=True, exist_ok=True)
    with wave.open(str(OUT), "wb") as wav:
        wav.setnchannels(1)
        wav.setsampwidth(2)
        wav.setframerate(SAMPLE_RATE)
        wav.writeframes(b"".join(struct.pack("<h", value) for value in pcm))

    print(f"Wrote {OUT} ({OUT.stat().st_size} bytes, {DURATION * 1000:.0f} ms, peak {max(abs(v) for v in pcm)})")


if __name__ == "__main__":
    main()
