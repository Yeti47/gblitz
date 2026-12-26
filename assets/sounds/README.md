# Sound effects

All synthesized by `build.py`, without samples from elsewhere: run it to rebuild the files after a change. How loud and
how high each one plays at any moment is decided in `src/GBlitz/Features/Race/RaceAudio.cs`.

| File | Plays |
|---|---|
| `engine`, `thrust`, `wind` | All the time, following speed and throttle |
| `booster` | Per side, for hovering and sliding |
| `charge` | While the pads charge, rising |
| `scrape` | While touching a rail |
| `jump`, `land`, `impact_light`, `impact_heavy` | Once per event |
