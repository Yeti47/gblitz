#!/usr/bin/env python3
"""Synthesizes every sound effect of the game. Usage: ./build.py    (needs numpy)

Loops are built only from waves that fit a whole number of times into their length, and from noise made the same way
(in the frequency domain). They repeat without a seam, at any playback speed.
"""
import wave
from pathlib import Path
import numpy as np

RATE = 48000
rng = np.random.default_rng(7)  # the same sounds every time


def times(seconds):
    return np.arange(int(seconds * RATE)) / RATE


def noise(seconds, shape):
    """Noise with a spectrum: shape maps frequencies in Hz to amplitudes."""
    count = int(seconds * RATE)
    frequency = np.fft.rfftfreq(count, 1 / RATE)
    spectrum = shape(np.maximum(frequency, 1)) * np.exp(2j * np.pi * rng.random(len(frequency)))
    spectrum[0] = 0
    signal = np.fft.irfft(spectrum, count)
    return signal / signal.std()


def band(low, high, slope=0.0, edge=4):
    """A band between two frequencies, falling off by the slope within it (1 is pink-ish, 2 is dark)."""
    return lambda f: (f / low) ** (-slope / 2) / np.sqrt((1 + (low / f) ** (2 * edge)) * (1 + (f / high) ** (2 * edge)))


def tone(t, frequency, phase=None):
    return np.sin(2 * np.pi * (frequency * t + (rng.random() if phase is None else phase)))


def sweep(t, start, end, speed):
    """A sine that falls (or rises) from one frequency towards another."""
    frequency = end + (start - end) * np.exp(-speed * t)
    return np.sin(2 * np.pi * np.cumsum(frequency) / RATE)


def loop(name, signal, level):
    save(name, signal / np.sqrt(np.mean(signal ** 2)) * level)


def shot(name, signal, peak=0.8):
    fade = np.minimum(1, (len(signal) - np.arange(len(signal))) / (0.02 * RATE))
    fade *= np.minimum(1, np.arange(len(signal)) / (0.001 * RATE))  # no click at the start
    save(name, signal * fade / np.abs(signal * fade).max() * peak)


def save(name, signal):
    peak = np.abs(signal).max()
    if peak > 0.95:
        signal = np.tanh(signal / 0.95) * 0.95  # rounds off rare peaks; without memory, so loops stay seamless
    with wave.open(str(Path(__file__).parent / f"{name}.wav"), "wb") as file:
        file.setnchannels(1)
        file.setsampwidth(2)
        file.setframerate(RATE)
        file.writeframes((signal * 32767).astype("<i2").tobytes())


# --- Loops. Frequencies are multiples of 0.5 Hz, which fit into 2 seconds.
t = times(2)

# Turbine: a rich hum of slightly detuned harmonics that beat against each other, with a compressor's whine on top.
hum = sum(tone(t, 58 * n + d) / n ** 1.15 for n in range(1, 34) for d in (-0.5 * (n % 3), 0, 0.5 * (n % 4 + 1)))
whine = sum(a * np.sin(2 * np.pi * f * t + 1.5 * tone(t, 5.5)) for f, a in ((928, 0.5), (1392, 0.32), (2204, 0.16)))
loop("engine", np.tanh(0.55 * hum) + 0.30 * whine + 0.22 * noise(2, band(60, 320, 1)), 0.17)

# Thrust: the roar of the jets, uneven like fire.
rumble = 1 + 0.35 * noise(2, band(4, 22)).clip(-2, 2)
loop("thrust", np.tanh(0.8 * noise(2, band(70, 1500, 1.5)) * rumble) + 0.12 * noise(2, band(1500, 6000, 1)), 0.17)

# Wind over the hull: bright, with slow gusts.
gusts = 1 + 0.22 * noise(2, band(0.5, 3)).clip(-2, 2)
loop("wind", noise(2, band(350, 5200, 1.2, 2)) * gusts, 0.15)

# Hover-boosters: a pressurized hiss around a buzzing core.
buzz = sum(tone(t, 164 * n) / n for n in range(1, 12))
loop("booster", noise(2, band(500, 4200, 0.8, 2)) * (1 + 0.3 * tone(t, 41)) + 0.55 * buzz, 0.15)

# Charging pads: electric, and pitched up by the game as the charge rises.
charge = sum(tone(t, 196 * n + d) / n ** 1.3 for n in (1, 2, 3, 5, 7) for d in (-1, 1))
loop("charge", charge * (1 + 0.45 * tone(t, 24)), 0.14)

# Scraping along a rail: narrow, metallic bands and grit.
metal = sum(noise(2, band(f * 0.985, f * 1.015, 0, 8)) for f in (610, 1130, 1720, 2890, 4300))
grit = np.abs(noise(2, band(18, 90))).clip(0, 2.5)
loop("scrape", (metal * 0.5 + noise(2, band(900, 7000, 1))) * (0.35 + grit), 0.16)

# --- One-shots
# Jump: pressure released at once, followed by a rush of air.
t = times(0.9)
burst = noise(0.9, band(120, 2600, 1.4)) * np.exp(-6 * t) + 0.5 * noise(0.9, band(900, 7000, 1)) * np.exp(-4 * t) * (1 - np.exp(-30 * t))
shot("jump", burst * 0.6 + 1.6 * sweep(t, 230, 55, 9) * np.exp(-7 * t))

# Landing: a cushion of air taking the weight. No metal, as nothing touches.
t = times(0.55)
shot("land", 1.5 * sweep(t, 120, 42, 12) * np.exp(-9 * t) + 0.45 * noise(0.55, band(100, 1600, 1.5)) * np.exp(-10 * t))


def crash(seconds, modes, thump, decay, brightness):
    """A hit on a metal hull: a crack, a deep thump, and the hull ringing at frequencies that don't harmonize."""
    t = times(seconds)
    crack = noise(seconds, band(300, 9000, 0.6)) * np.exp(-38 * t)
    crunch = noise(seconds, band(150, 3500, 1)) * np.exp(-decay * t) * (1 + 0.6 * noise(seconds, band(20, 70)).clip(-1.5, 1.5))
    ring = sum(tone(t, f) * np.exp(-(decay * 0.55 + f / 420) * t) for f in modes) / len(modes) ** 0.5
    body = sweep(t, thump, 36, 14) * np.exp(-decay * 0.8 * t)
    return np.tanh(1.3 * (brightness * crack + 0.7 * crunch + 0.9 * ring + 1.7 * body))


shot("impact_light", crash(0.6, (512, 787, 1243, 1931, 2677), 130, 13, 0.8), 0.7)
shot("impact_heavy", crash(1.3, (173, 291, 437, 702, 1117, 1663, 2391), 105, 5.5, 1.1), 0.9)

# --- Health. New sounds go to the end: every sound uses up random numbers, so this keeps the ones above unchanged.
# Recharging: a bright chord that shimmers.
t = times(2)
chord = sum(tone(t, f) * (1 + 0.5 * tone(t, r)) / (f / 392) ** 0.6 for f, r in ((392, 5), (588, 6.5), (784, 8), (1176, 9.5), (1568, 11)))
loop("recharge", chord + 0.25 * noise(2, band(2500, 8000, 1)) * (1 + 0.5 * tone(t, 8)), 0.13)

# Explosion: a blast, debris crackling behind it, and a long rumble.
t = times(2.4)
blast = noise(2.4, band(60, 6000, 1.2)) * np.exp(-7 * t) + 1.5 * sweep(t, 95, 27, 6) * np.exp(-3 * t)
debris = noise(2.4, band(700, 6000, 0.8)) * (noise(2.4, band(12, 60)) > 1.3) * np.exp(-2.4 * t) * (1 - np.exp(-9 * t))
shot("explosion", np.tanh(1.6 * blast + 0.5 * debris + 0.7 * noise(2.4, band(35, 260, 1)) * np.exp(-2.2 * t)), 0.9)

# Alarm: two short, soft beeps.
t = times(0.3)
beeps = np.sin(2 * np.pi * 880 * t) + 0.3 * np.sin(2 * np.pi * 1760 * t)
shot("alarm", beeps * np.clip(np.minimum((t % 0.15) / 0.004, (0.09 - t % 0.15) / 0.03), 0, 1), 0.5)

# Turbo: ignition, then a roar that opens up, with a rising howl, for about as long as the burst lasts.
t = times(1.7)
envelope = (1 - np.exp(-60 * t)) * np.exp(-0.9 * t) * np.clip((1.7 - t) / 0.6, 0, 1)
roar = noise(1.7, band(55, 900, 1.3)) + 0.55 * noise(1.7, band(900, 7000, 1)) * (1 - np.exp(-5 * t))
howl = sum(sweep(t, 150 * n, 330 * n, 3.5) / n for n in (1, 2, 3, 5))
kick = 2.2 * sweep(t, 170, 38, 13) * np.exp(-8 * t)
shot("turbo", np.tanh(0.8 * (roar + 0.55 * howl) * envelope + kick), 0.9)

# Side thrust: a short, hard burst of the boosters, rushing past.
t = times(0.45)
whoosh = noise(0.45, band(260, 5200, 1)) * (1 - np.exp(-220 * t)) * np.exp(-9 * t)
shot("side_thrust", np.tanh(1.1 * whoosh + 1.3 * sweep(t, 420, 85, 11) * np.exp(-10 * t)), 0.85)

# --- Menus: short glassy notes that stay out of the music's way.
def note(seconds, frequencies, decay):
    t = times(seconds)
    return sum((np.sin(2 * np.pi * f * t) + 0.25 * np.sin(4 * np.pi * f * t)) * np.exp(-decay * np.maximum(0, t - start)) * (t >= start) for start, f in frequencies)


shot("menu_move", note(0.12, ((0, 1320),), 42), 0.5)
shot("menu_confirm", note(0.55, ((0, 880), (0.07, 1320), (0.14, 1760)), 9), 0.6)
shot("menu_back", note(0.3, ((0, 990), (0.06, 660)), 16), 0.5)
t = times(0.22)
shot("menu_deny", np.tanh(2 * (np.sin(2 * np.pi * 165 * t) + 0.6 * np.sin(2 * np.pi * 175 * t))) * np.exp(-11 * t), 0.45)

# --- Teleport, after a fall: the same glittering bits, scattering upwards and coming together again.
def bits(seconds, count, start, end, spread):
    """Many tiny, clear blips whose pitch moves from one frequency to another."""
    t = times(seconds)
    signal = np.zeros_like(t)
    for i in range(count):
        at = (i + rng.random()) / count * (seconds - 0.12)
        pitch = start * (end / start) ** (at / seconds) * 2 ** (rng.integers(-2, 3) * spread / 12)
        blip = np.maximum(0, t - at)
        signal += np.sin(2 * np.pi * pitch * blip) * np.exp(-55 * blip) * (t >= at)
    return signal


t = times(1.1)
fizz = noise(1.1, band(2500, 11000, 0.5)) * np.exp(-3.2 * t) * (noise(1.1, band(30, 160)) > 0.2)
shot("dissolve", 0.5 * bits(1.1, 46, 700, 3400, 5) * np.exp(-1.2 * t) + 0.35 * fizz + 0.8 * sweep(t, 160, 620, 2.2) * np.exp(-3.5 * t), 0.7)

t = times(1.15)
gather = np.clip(t / 0.85, 0, 1) ** 1.5 * np.exp(-9 * np.maximum(0, t - 0.88))
lock = np.maximum(0, t - 0.86)  # everything is in place
chime = sum(np.sin(2 * np.pi * f * lock) / n for n, f in enumerate((587, 880, 1175, 1760), 1)) * np.exp(-9 * lock) * (t >= 0.86)
fizz = noise(1.15, band(2500, 11000, 0.5)) * (noise(1.15, band(30, 160)) > 0.2)
shot("materialize", (0.5 * bits(1.15, 50, 3400, 900, 5) + 0.3 * fizz + 0.7 * sweep(t, 90, 420, 1.6)) * gather + 0.8 * chime + 1.2 * sweep(lock, 150, 48, 16) * np.exp(-10 * lock) * (t >= 0.86), 0.75)

# Booster pad: a slap of electricity, and a tone that shoots up and pulls the glider along.
t = times(0.8)
zap = noise(0.8, band(700, 8000, 0.7)) * np.exp(-14 * t) * (1 + 0.6 * np.sign(tone(t, 47, 0)))
rise = sum(sweep(t, 190 * n, 760 * n, 7) / n ** 1.2 for n in (1, 2, 3, 4)) * (1 - np.exp(-90 * t)) * np.exp(-4.5 * t)
shot("booster_pad", np.tanh(0.8 * zap + 0.9 * rise + 1.5 * sweep(t, 190, 48, 12) * np.exp(-9 * t)), 0.85)

# Burning: the roar of a fire right below the hull, with embers that crackle.
roar = noise(2, band(90, 1300, 1.2)) * (1 + 0.4 * noise(2, band(3, 14)).clip(-2, 2))
crackle = noise(2, band(1400, 9000, 0.4)) * (noise(2, band(25, 120)) > 1.5)
loop("burn", np.tanh(0.9 * roar + 0.8 * crackle), 0.18)

# Magnetic strip: a heavy hum that beats, as if something below the road held on.
t = times(2)
pull = sum(tone(t, 46 * n + d) / n ** 0.9 for n in range(1, 12) for d in (-1.5, 0, 2))
loop("magnet", np.tanh(0.5 * pull * (1 + 0.35 * tone(t, 9, 0))) + 0.10 * noise(2, band(300, 2400, 1)), 0.18)

# Electric shock: a sharp crack, and lightning that crackles on across the hull.
t = times(0.7)
crack = noise(0.7, band(500, 11000, 0.5)) * np.exp(-38 * t)
arcs = noise(0.7, band(1200, 9000, 0.3)) * (noise(0.7, band(20, 90)) > 0.6) * np.exp(-6 * t)
buzz = np.sign(tone(t, 100, 0)) * noise(0.7, band(200, 3000, 1)) * np.exp(-8 * t)
shot("shock", np.tanh(1.3 * crack + 0.8 * arcs + 0.5 * buzz + 1.2 * sweep(t, 160, 45, 14) * np.exp(-11 * t)), 0.85)
