# Announcer

The voice that comments on the selection and the race. `record.py` records the lines with a text-to-speech model, and
`build.py` turns them into the voice of a machine. Which line is said when is decided in `SelectionAudio.cs`,
`TrackSelectionAudio.cs`, and `RaceAnnouncer.cs`.

| File | Line | Said |
|---|---|---|
| `choose_glider` | Choose your glider | In the selection, when the camera has arrived at the gliders |
| `arctic_eagle` and so on | The name of a glider | When it was chosen; see `Callout` in `GliderRoster.cs` |
| `choose_track` | Choose your track | In the track selection, when the track is visible |
| `blizzard_peak`, `dark_abyss`, `ember_caldera`, `blacklight_veil`, `glorys_ascent`, `stormglass_reach` | The name of the track | When it was chosen, before the race; see `Callout` in `TrackRoster.cs` |
| `three`, `two`, `one`, `go` | Three, two, one, go | With the countdown; all from the take `countdown`. The last one echoes in a larger hall |
| `turbo_unlocked` | Turbo unlocked | After the first lap |
| `final_lap` | Final lap | When the last lap begins, in races of several laps |
| `health_critical` | Warning. Health critical | When the health falls below a quarter |
| `off_track` | Off track | After a fall, while the glider dissolves |
| `finish` | Finish | At the finish |
| `glider_destroyed` | Glider destroyed | After the explosion |

To add a line, enter it in `record.py`, then run both scripts. To say a line differently, delete its take first.

## Origin

Generated with Gemini 3.8 Flash TTS by Google (voice: Erinome), through OpenRouter. Google doesn't claim ownership of
what its models generate ([terms](https://ai.google.dev/gemini-api/terms)).
