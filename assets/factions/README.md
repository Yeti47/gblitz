# Factions

| File | Origin |
|---|---|
| `talon_federation/crest.png` | Generated with OpenAI's GPT Image 2.6 Sunburst through OpenRouter, for the project's author |

The game doesn't load these images. `../fonts/hud/build.py` turns them into layers of the HUD's atlas, makes both halves
exactly alike, and leaves the colours to the game. The simple shapes of light in a faction's home are in its C# file
(such as `TalonFederation.cs`), and follow the image by hand.

A crest needs a transparent background and three flat colours: a dark outline, and a light and a dark tone. Its folder's
name is what the game calls it.

## Prompts

`talon_federation/crest.png`:

> Emblem of a sci-fi racing faction of birds of prey, as a flat, professional vector-style logo. A single bold, perfectly
> symmetrical mark: a stern eagle head seen from the front, wings raised and spread to both sides in three broad
> blade-like feathers each, and below it three large curved talons that converge downwards to a point, so that the whole
> outline forms a shield. Warm gold (#FFCC7A) shapes with one darker gold tone for shading, and a thick dark navy
> (#141826) outline. Large simple shapes with clear gaps, readable at 90 pixels. Isolated and centered on a plain pure
> white background. No text, no letters, no surrounding circle, no gradients, no shadow.
