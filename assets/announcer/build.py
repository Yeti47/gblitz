#!/usr/bin/env python3
"""Turns the takes into the announcer's lines: a voice that is half human, half machine. Usage: ./build.py    (needs numpy)"""
import wave
from pathlib import Path
import numpy as np

RATE = 48000
HERE = Path(__file__).parent
PITCH = 208  # of the machine's voice in Hz, a little below the human one
LEVEL = 0.16  # equally loud lines
COUNT = ("three", "two", "one", "go")


def read(path):
    with wave.open(str(path)) as file:
        rate, signal = file.getframerate(), np.frombuffer(file.readframes(file.getnframes()), "<i2") / 32768
    count = round(len(signal) * RATE / rate)
    spectrum = np.zeros(count // 2 + 1, complex)
    recorded = np.fft.rfft(signal)
    spectrum[: len(recorded)] = recorded
    return np.fft.irfft(spectrum, count) * count / len(signal)


def loudness(signal):
    """Of the voice, without the pauses."""
    size = np.abs(signal)
    return np.sqrt(np.mean(signal[size > 0.02 * size.max()] ** 2))


def trim(signal):
    """Starts right with the voice, so it answers at once."""
    loud = np.flatnonzero(np.abs(signal) > 0.01 * np.abs(signal).max())
    signal = signal[max(0, loud[0] - RATE // 100): loud[-1] + RATE // 20]
    return signal / loudness(signal) * 0.12


def split(signal, count):
    """Takes words apart at the longest pauses between them."""
    block = RATE // 100
    levels = np.abs(signal[: len(signal) // block * block]).reshape(-1, block).max(1)
    loud = np.flatnonzero(levels > 0.04 * levels.max())
    pauses = np.sort(np.argsort(np.diff(loud))[-(count - 1):])
    if np.diff(loud)[pauses].min() < 10:
        raise SystemExit(f"Expected {count} words with pauses of at least 0.1 s between them.")
    cuts = [0, *((loud[pauses] + loud[pauses + 1]) // 2 * block), len(signal)]
    return [signal[a:b] for a, b in zip(cuts, cuts[1:])]


def equalize(signal, shape):
    padded = len(signal) + RATE // 4
    frequency = np.maximum(np.fft.rfftfreq(padded, 1 / RATE), 1)
    return np.fft.irfft(np.fft.rfft(signal, padded) * shape(frequency), padded)[: len(signal)]


def band(low, high):
    return lambda f: 1 / np.sqrt((1 + (low / f) ** 4) * (1 + (f / high) ** 4))


def robotize(signal, pitch):
    """Forgets the phases: every frame becomes a single pulse, and the voice stays on one note."""
    hop, size = round(RATE / pitch), 1536
    window = np.hanning(size)
    padded = np.pad(signal, (size, size))
    count = (len(padded) - size) // hop
    frames = padded[np.arange(size) + hop * np.arange(count)[:, None]] * window
    pulses = np.fft.fftshift(np.fft.irfft(np.abs(np.fft.rfft(frames)), size), axes=1) * window
    result = np.zeros(count * hop + size)
    for i, pulse in enumerate(pulses):
        result[i * hop: i * hop + size] += pulse
    result = result[size: size + len(signal)]
    return result / loudness(result) * loudness(signal)


def tube(signal, milliseconds, feedback):
    """Echoes that are too close together to be heard as echoes. They sound like metal."""
    delay, result = int(milliseconds * RATE / 1000), signal.copy()
    for i in range(delay, len(result), delay):
        part = result[i: i + delay]
        part += feedback * result[i - delay: i - delay + len(part)]
    return result * (1 - feedback / 2)


def hall(signal, amount, seconds=0.45):
    count = int(seconds * RATE)
    tail = np.random.default_rng(3).normal(0, 1, count) * np.exp(-6 * np.arange(count) / count)
    tail[: int(0.012 * RATE)] = 0
    tail = equalize(tail, band(400, 5000))
    tail /= np.sqrt(np.sum(tail ** 2))
    size = len(signal) + count
    return np.pad(signal, (0, count)) + amount * np.fft.irfft(np.fft.rfft(signal, size) * np.fft.rfft(tail, size), size)


def echo(signal, milliseconds, amounts):
    """Repetitions, each one duller than the one before."""
    delay = int(milliseconds * RATE / 1000)
    result, repetition = np.pad(signal, (0, delay * len(amounts))), signal
    for i, amount in enumerate(amounts, 1):
        repetition = equalize(repetition, band(150, 3200))
        result[i * delay: i * delay + len(signal)] += amount * repetition
    return result


def process(signal, deep=0.2):
    """The machine's voice in a small hall. The deep part is an octave lower."""
    signal = trim(signal)
    voice = 0.6 * signal + 0.65 * robotize(signal, PITCH) + deep * robotize(signal, PITCH / 2)
    clear = lambda f: band(120, 12000)(f) * 10 ** (0.25 * np.exp(-(np.log2(f / 3200) / 0.9) ** 2))  # +5 dB
    return hall(np.tanh(3 * equalize(tube(voice, 3.1, 0.4), clear)) / 3, 0.2)


def shout(signal):
    """The same voice with the weight of a stadium: deeper, with echoes that fade away in a large hall."""
    voice = process(signal, deep=0.6)
    level = loudness(voice)
    signal = hall(echo(voice, 190, (0.5, 0.3, 0.17, 0.09)), 0.55, seconds=1.8) / level
    return signal[: np.flatnonzero(np.abs(signal) > 0.005)[-1]]  # the rest can't be heard


def save(name, signal, level=None):
    """The level is that of the voice, in case the signal is more than that."""
    signal = signal * LEVEL / (level or loudness(signal))
    if np.abs(signal).max() > 0.9:
        signal = np.tanh(signal / 0.9) * 0.9
    signal[-RATE // 50:] *= np.linspace(1, 0, RATE // 50)
    with wave.open(str(HERE / f"{name}.wav"), "wb") as file:
        file.setnchannels(1)
        file.setsampwidth(2)
        file.setframerate(RATE)
        file.writeframes((signal * 32767).astype("<i2").tobytes())
    print(f"{name}: {len(signal) / RATE:.2f} s")


for take in sorted((HERE / "takes").glob("*.wav")):
    if take.stem == "countdown":
        for word, part in zip(COUNT, split(read(take), len(COUNT))):
            if word == "go":
                save(word, shout(part), level=1)
            else:
                save(word, process(part))
    else:
        save(take.stem, process(read(take)))
