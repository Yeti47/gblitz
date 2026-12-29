# Skies

| File | Origin |
|---|---|
| `frostline.png` | Generated with Tencent's HY World 2.1 Panorama (`tencent/hy-world-2.1-panorama`) through OpenRouter, for the project's author |
| `ember.png` | Generated with the same model as `frostline.png` |
| `abyss.png` | Computed by `build.py`, without a source image |

A sky is the upper half of a 360° panorama (equirectangular): all around from left to right, and from straight up to the
horizon. The left and the right edge have to match. The sun belongs in the middle, because the game turns the image so
that the middle is where the scene's light comes from (`Atmosphere.SunDirection`).

The model returns the full panorama with 7680 × 3840 pixels. Of that, `frostline.png` has the upper half, shifted by 1.3%
to bring the sun to the middle. `ember.png` is the upper half as
it came.

The black sun in `abyss.png` is 22 degrees high, like the light of Dark Abyss in `TrackRoster.cs`. To rebuild the image
after a change, run `python3 assets/skies/build.py`.

## Prompts

`frostline.png`:

> 360 degree panorama from a high viewpoint in the middle of a vast flat frozen lake on an alien ice planet, cold
> clear morning. All around the horizon a ring of jagged, snow-covered alpine mountains and towering glaciers, hazy
> blue in the distance. Dramatic sky: deep teal and blue overhead, fading to warm peach and gold light along the
> horizon, long wispy stretched cirrus clouds, faint green and violet aurora ribbons high up, and one huge pale ringed
> planet low above the mountains. The lower half is only flat, empty, pale blue ice. Photorealistic, high-end sci-fi
> game skybox, crisp detail, no people, no buildings, no vehicles, no text.

`ember.png`:

> 360 degree equirectangular panorama inside a gigantic erupting volcanic caldera, apocalyptic. The ENTIRE sky from
> horizon to zenith is filled with massive churning volcanic ash clouds, lit intensely from below in fiery orange,
> blood red and molten gold, with black smoke billows between them, no clear sky and no purple or blue anywhere. All
> around the horizon, in every direction, huge jagged black volcanoes erupting with lava fountains, bright lava streams
> running down their slopes, towering ash pillars with red lightning, showers of glowing embers. Hellish warm light,
> high contrast. The lower half is only flat dark rock. Photorealistic, high-end sci-fi game skybox, crisp detail, no
> people, no buildings, no vehicles, no text.
