# Factions

| File | Origin |
|---|---|
| `talon_federation/crest.png` | Generated with OpenAI's GPT Image 2.6 Sunburst through OpenRouter, for the project's author |
| `talon_federation/relief.glb` | The crest, carved into stone: made from `crest.png` by `build.py` |
| `talon_federation/talon.glb` | One of the giant talons that hold the platform: computed by `talons.py`, without any source |
| `talon_federation/mountains.glb` | The mountains around the platform: computed by `mountains.py`, without any source |
| `lucrum_dynamics/crest.png` | A bull with horns that only go up: drawn by `bull.py`, without any source |
| `lucrum_dynamics/relief.glb` | The crest, carved into stone: made from `crest.png` by `build.py` |
| `lucrum_dynamics/skyline.glb` | The city around the tower: computed by `skyline.py`, without any source |

The game uses each crest twice:

- **In a faction's home** it lies at the bottom of a pit, carved into stone and inlaid with gold. Run `build.py` after
  changing an image. It needs `../materials/stone`.
- **In menus** it draws the emblem from the HUD's atlas. Run `../fonts/hud/build.py` after changing an image: it turns the
  image into layers, makes both halves exactly alike, and leaves the colours to the game.

A crest needs a square image with a transparent background and three flat colours: a dark outline, and a light and a dark
tone. Its folder's name is what the game calls it.

## Prompts

`talon_federation/crest.png`:

> Emblem of a sci-fi racing faction of birds of prey, as a flat, professional vector-style logo. A single bold, perfectly
> symmetrical mark: a stern eagle head seen from the front, wings raised and spread to both sides in three broad
> blade-like feathers each, and below it three large curved talons that converge downwards to a point, so that the whole
> outline forms a shield. Warm gold (#FFCC7A) shapes with one darker gold tone for shading, and a thick dark navy
> (#141826) outline. Large simple shapes with clear gaps, readable at 90 pixels. Isolated and centered on a plain pure
> white background. No text, no letters, no surrounding circle, no gradients, no shadow.
