# Skies

| File | Origin |
|---|---|
| `frostline.png` | Generated with Tencent's HY World 2.1 Panorama (`tencent/hy-world-2.1-panorama`) through OpenRouter, for the project's author |
| `ember.png` | Generated with the same model as `frostline.png` |
| `veil.png` | Made by `veil.py` from `veil_source.jpg`, which was generated with the same model as `frostline.png`. The script draws a much larger moon and a skyline |
| `glory.png` | Made by `glory.py` from `glory_source.jpg`, which was generated with Google's Nano Banana 3 (`google/gemini-nano-banana-3`) through OpenRouter. The script closes its seam, and computes the sky above it |
| `abyss.png` | Computed by `build.py`, without a source image |

A sky is the upper half of a 360° panorama (equirectangular): all around from left to right, and from straight up to the
horizon. The left and the right edge have to match. The sun belongs in the middle, because the game turns the image so
that the middle is where the scene's light comes from (`Atmosphere.SunDirection`).

The model returns the full panorama with 7680 × 3840 pixels. Of that, `frostline.png` has the upper half, shifted by 1.3%
to bring the sun to the middle, and its dark peaks along the horizon are faded into the haze, or their tips would stick
out behind the snowy mountains of Blizzard Peak like floating rocks. `ember.png` is the upper half as
it came.

The black sun in `abyss.png` is 22 degrees high, like the light of Dark Abyss in `TrackRoster.cs`. To rebuild the image
after a change, run `python3 assets/skies/build.py`.

The moon in `veil.png` is 20 degrees high, like the light of Blacklight Veil. To rebuild it, run
`python3 assets/skies/veil.py`.

The sun in `glory.png` is 17.8 degrees high, like the light of Glory's Ascent in `AscentWorld.cs`. Its source is a strip around
the horizon, 45 degrees high. To rebuild it, run `python3 assets/skies/glory.py`.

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

`veil_source.jpg`:

> 360 degree equirectangular panorama at night from a high rooftop in the middle of a vast futuristic East Asian
> metropolis, a blend of Tokyo and Seoul. All around the horizon dense skylines of neon-lit skyscrapers mixed with tiered
> pagoda rooftops and distant mountain silhouettes, glowing magenta, violet and cyan haze above the city. One enormous
> pale full moon, large and low, just above the skyline in the exact center of the image. Deep indigo to black sky with
> thin drifting violet clouds and faint stars. The lower half is only flat dark city haze. Photorealistic, high-end
> sci-fi game skybox, crisp detail, mystic atmosphere, no people, no vehicles, no text, no signs with letters.

`glory_source.jpg` (aspect ratio 8:1, resolution 4K):

> Extremely wide 360 degree panoramic strip of the sky above an endless sea of clouds at golden hour, the left and right
> edges match when joined. A continuous chain of towering majestic cumulus clouds with crisp cauliflower tops rises
> along the entire width, of very different heights, the tallest reaching two thirds of the image height, with gaps
> between them. In the exact horizontal center, at one third of the image height, a brilliant golden sun with soft rays;
> the clouds near it have blazing golden rims. Clouds are lit in gold, peach and rose on the sides towards the sun, with
> mauve and slate-violet shadows; the clouds far from the sun, at the left and right ends, are fully lit from the front
> in warm peach and gold. Behind them a clear luminous sky, warm gold near the center to soft coral and lilac at the
> ends, becoming smooth lilac-violet at the top edge, with a few feathery pink cirrus streaks. The bottom edge is a
> level bank of soft hazy peach clouds. Heavenly, glorious, photorealistic, high-end fantasy game skybox, crisp detail,
> no mountains, no buildings, no birds, no people, no text, no borders.
