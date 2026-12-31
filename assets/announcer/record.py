#!/usr/bin/env python3
"""Records the lines that have no take yet, with a text-to-speech model on OpenRouter. Usage: ./record.py

Costs a fraction of a cent per line, and reads the key from OPENROUTER_API_KEY. The model never says a line the same way
twice, so the takes are kept: delete one to record it again, then run build.py.
"""
import json
import os
import urllib.request
import wave
from pathlib import Path

MODEL, VOICE, RATE = "google/gemini-3.8-flash-tts", "Erinome", 24000
STYLE = ("Female announcer of a futuristic anti-gravity racing league. Confident, commanding, crisp and clipped, "
         "with cool controlled intensity. Not shouting. Brisk pace.")
LINES = {
    "choose_glider": "Choose your glider.",
    "choose_track": "Choose your track.",
    "countdown": "Three. Two. One. Go!",  # in one go, so it sounds like counting; build.py takes it apart
    "turbo_unlocked": "Turbo unlocked.",
    "final_lap": "Final lap!",
    "health_critical": "Warning. Health critical.",
    "finish": "Finish!",
    "glider_destroyed": "Glider destroyed.",
    "off_track": "Off track!",
    # the gliders, written the way they are spoken
    "arctic_eagle": "Arctic Eagle.",
    "night_raven": "Night Raven.",
    "raging_phoenix": "Raging Phoenix.",
    "sparking_kestrel": "Sparking Kestrel.",
    "phantom_crane": "Phantom Crane.",
    "valkyrie_swan": "Valkyrie Swan.",
    "money_maker": "Money Maker.",
    "mecha_rig": "The Mecha Rig.",
    "ld_900": "L D nine hundred.",
    "ld_900_premium_pro": "L D nine hundred Premium Pro.",
    "union_buster": "Union Buster.",
    "pump_and_dump": "Pump and Dump.",
    # the tracks
    "blizzard_peak": "Blizzard Peak.",
    "dark_abyss": "Dark Abyss.",
    "ember_caldera": "Ember Caldera.",
    "blacklight_veil": "Blacklight Veil.",
    "glorys_ascent": "Glory's Ascent.",
    "stormglass_reach": "Stormglass Reach.",
}

for name, text in LINES.items():
    path = Path(__file__).parent / "takes" / f"{name}.wav"
    if path.exists():
        continue
    body = {"model": MODEL, "voice": VOICE, "input": text, "instructions": STYLE, "response_format": "pcm"}
    request = urllib.request.Request(
        "https://openrouter.ai/api/v1/audio/speech",
        json.dumps(body).encode(),
        {"Authorization": f"Bearer {os.environ['OPENROUTER_API_KEY']}", "Content-Type": "application/json"},
    )
    with urllib.request.urlopen(request, timeout=60) as response:
        kind, samples = response.headers["Content-Type"], response.read()
    if f"rate={RATE}" not in kind:
        raise SystemExit(f"{name}: expected {RATE} Hz, but got {kind}")
    with wave.open(str(path), "wb") as file:
        file.setnchannels(1)
        file.setsampwidth(2)
        file.setframerate(RATE)
        file.writeframes(samples)
    print(f"{name}: {len(samples) / 2 / RATE:.2f} s")
