# Track assets

Shapes and pictures that belong to a single track. Scripts compute most of them.

| File | Content |
|---|---|
| `blizzard_peak/spirit.py` | The spirit of Blizzard Peak: `spirit_body.glb` and `spirit_head.glb`, which the game turns after the player. `-- preview.png` also renders pictures of it |
| `ember_caldera/dragon.py` | The dragon of Ember Caldera: `dragon_head.glb`, `dragon_body.glb`, `dragon_legs.glb`, and `dragon_tail.glb`. The game strings copies of the body along its way |
| `ember_caldera/portal.py` | `portal.glb`, the claws around the mouths of the lava tube. It uses the helpers of `dragon.py` |
| `blacklight_veil/statues.py` | The swordsmen of the hall (`statue.glb`, `statue_high.glb`, `master.glb`), their swords (`katana.glb`, `hilt.glb`, `eyes.glb`), and the spirit cranes (`crane_*.glb`). It uses the helpers of `dragon.py` |
| `blacklight_veil/signs.py` | `screens.png` (16 ads), `signs.png` (upright neon signs), and the fronts of buildings (`facade_*.png`, `highrise*.png`, `shops*.png`) |
| `glorys_ascent/fan.py` | `fan.glb`, the three golden wings that turn in the mouth of Glory's Ascent's tube. It uses the helpers of `dragon.py`. `-- preview.png` also renders a picture of it |
| `glorys_ascent/statues.py` | `swan.glb`, the golden swans along the road of Glory's Ascent. It uses the helpers of `dragon.py`. `-- preview.png` also renders a picture of one |
| `glorys_ascent/valkyrie.py` | `valkyrie.glb`, the Valkyries at the gates of Glory's Ascent. It sculpts one in fine detail, and bakes that onto a light model: `valkyrie_*_normal.png` has the bumps, `valkyrie_*_orm.png` the hollows, and `valkyrie_*_light.png` a soft light from the front. `-- preview.png` also renders pictures of the result, and `-- --quick preview.png` only the sculpture, without writing the model |
| `glorys_ascent/mountain.py` | `peak.glb`, the peak above the clouds of Glory's Ascent, cut by simulated rain with the help of `assets/factions/mountains.py`. It needs numpy and OpenCV instead of Blender. `preview.png` as an argument also draws a rough picture of it |
| `glorys_ascent/banners.png`, `shield.png` | Two banners side by side, and a round shield: the pictures in `glorys_ascent/art/`, only smaller. Generated with Google's Nano Banana 3 through OpenRouter |
| `blacklight_veil/mural.png` | The crane in UV paint, generated with Google's Nano Banana 3 (`google/gemini-nano-banana-3`) through OpenRouter |

The pictures in `blacklight_veil/art/` (the ads in `ads_*.jpg`, `shops_source.jpg`, and `highrise_source.jpg`) were
generated with the same model; `signs.py` adds the lettering, and picks out what shines on the buildings.

The meshes are named after their materials (`scales`, `gold`, `steel`, `glow`, `ice`, and so on), which the game assigns. To rebuild the
models after a change:

```bash
blender --background --python assets/tracks/blizzard_peak/spirit.py
blender --background --python assets/tracks/ember_caldera/dragon.py
blender --background --python assets/tracks/ember_caldera/portal.py
blender --background --python assets/tracks/blacklight_veil/statues.py
blender --background --python assets/tracks/glorys_ascent/fan.py
blender --background --python assets/tracks/glorys_ascent/statues.py
blender --background --python assets/tracks/glorys_ascent/valkyrie.py
python3 assets/tracks/glorys_ascent/mountain.py
python3 assets/tracks/blacklight_veil/signs.py
```

## Prompts

`blacklight_veil/art/ads_source.jpg`:

> A 2x2 grid of four separate square advertising illustrations for a fictional futuristic Japanese-Korean city, thin
> black gutters exactly in the middle. Original characters only, no real brands, absolutely no text or letters anywhere.
> Top left: a cute chubby white cartoon cat happily holding a very cheesy pizza slice with long cheese strings in its
> paws, bright pink background. Top right: a steaming bowl of spicy ramen with lightning bolts crackling around it, deep
> blue background. Bottom left: a cheerful cartoon phoenix chick wearing a chef hat serving a plate of curry rice, warm
> orange background. Bottom right: a sleek cartoon red-crowned crane courier with goggles flying with a parcel, violet
> background. Bold flat anime advertising style, saturated neon colors, each subject centered with some empty space in
> the lower quarter.

`blacklight_veil/mural.png`:

> A mural of a mystic red-crowned crane with sickle-shaped wings spread wide, a full moon circle behind it and stylized
> clouds, drawn as fine glowing pure white brush and line art on a solid pure black background. East Asian ink painting
> style, symmetrical and iconic, centered, fills the square frame with a small margin. Only white and black, no grey
> background, no text, no seal, no letters.

`blacklight_veil/art/shops_source.jpg`:

> Game texture sheet: four horizontal strips stacked, each strip a flat frontal elevation of a row of small street shops
> at night in a futuristic Japanese-Korean city: warm glowing sliding lattice doors, noren curtains, red paper lanterns,
> vending machines, ramen counter, dark wooden beams, tiled eaves, pink and cyan neon trim. Strictly orthographic
> straight-on view, no perspective, no street, no sky, no people, each strip fills the full width and a quarter of the
> height. Absolutely no text, letters or characters anywhere.

`blacklight_veil/art/highrise_source.jpg`:

> Seamless tileable game texture: facade of a dense Asian high-rise at night, as in Tokyo or Seoul, seen strictly
> straight-on and orthographic. Many floors of small lit windows in warm amber, soft pink and cyan, balconies, railings,
> air conditioner units, pipes, small awnings, lattice screens, thin vertical neon tubes in violet and magenta. Dark
> blue-violet walls. No perspective, no sky, no street. The left and right edges and top and bottom edges repeat without
> seams. Absolutely no text, letters or characters.

`blacklight_veil/art/ads_stars.jpg`:

> A 2x2 grid of four separate square advertising posters for a fictional futuristic Japanese-Korean city, thin black
> gutters exactly in the middle, original characters only, no real brands, absolutely no text or letters. Top left: a
> glamorous anime pop idol girl group on stage, magenta spotlights. Top right: a luminous perfume bottle with orbiting
> rings and cherry blossom petals, violet. Bottom left: stylish headphones on an anime character with pink hair and sound
> waves, deep blue. Bottom right: a cute round mascot robot drinking bubble tea, turquoise. Bold vivid neon advertising
> style, subjects centered, some empty space in the lower quarter.

`blacklight_veil/art/ads_fun.jpg`:

> A 2x2 grid of four separate square advertising posters for a fictional futuristic Japanese-Korean city, thin black
> gutters exactly in the middle, original characters only, no real brands, absolutely no text or letters. Top left: a
> shiba inu astronaut eating a rice ball, orange and space blue. Top right: a sleek original anti-gravity racing craft
> speeding with light trails, pink and cyan. Bottom left: a giant glowing koi fish swimming between skyscrapers, purple.
> Bottom right: a steaming plate of korean barbecue on a grill with flames and a happy cartoon pig chef, red. Bold vivid
> neon advertising style, subjects centered, some empty space in the lower quarter.

`glorys_ascent/art/banners_source.jpg`:

> Game texture sheet, albedo map, split exactly in the middle into two flat rectangular cloth panels that touch each
> other and fill the whole image from edge to edge, each half the image wide and the full image high. Left panel: deep
> crimson velvet banner with a large elegant golden swan with raised wings, embroidered in gold thread, inside a laurel
> wreath, above and below it bands of golden Viking knotwork, and a golden embroidered border along all edges of the
> panel. Right panel: the same crimson velvet and golden border, with a large golden valknut symbol of three interlocked
> triangles above a pair of spread golden wings. Symmetrical, heraldic, crisp. Strictly frontal orthographic view, the
> cloth is completely flat, even lighting, no folds, no shadows, no perspective, no fringe, no pole, no background
> visible, no text, no letters.

`glorys_ascent/art/shield_source.jpg`:

> Game texture, albedo map: the front of a single round Viking ceremonial shield, exactly centered, perfectly circular,
> its rim touching all four edges of the square image. Crimson lacquered wood, wide golden rim with engraved knotwork
> and evenly spaced golden rivets, and in the middle a golden emblem of a swan with spread wings around a round golden
> boss. Strictly frontal orthographic view, flat even lighting, no cast shadows, no highlights, no perspective. The
> corners outside of the shield are plain black. Symmetrical, crisp, heraldic, no text, no letters.
