# Sound effects

All synthesized by `build.py`, without samples from elsewhere: run it to rebuild the files after a change. How loud and
how high each one plays at any moment is decided in `RaceAudio.cs`, `SelectionAudio.cs`, and `TrackSelectionAudio.cs`.

| File | Plays |
|---|---|
| `engine`, `thrust`, `wind` | All the time, following speed and throttle |
| `booster` | Per side, for hovering and sliding |
| `charge` | While the pads charge, rising |
| `scrape` | While touching a rail |
| `recharge` | On a recharge strip, until the health is full |
| `burn` | On a surface that burns |
| `magnet` | On a magnetic strip, and fainter above it |
| `jump`, `land`, `impact_light`, `impact_heavy`, `turbo`, `side_thrust`, `booster_pad`, `shock`, `explosion`, `dissolve`, `materialize` | Once per event |
| `menu_move`, `menu_confirm`, `menu_back`, `menu_deny` | In the glider and the track selection |
| `alarm` | Again and again while the health is critical |
