# Materials

Surfaces that repeat without seams, for everything that is generated instead of modelled.

| Folder | Used for |
|---|---|
| `road` | The tracks |
| `metal` | Rails, pillars, gates, the towers of Dark Abyss, the coil, prongs, tunnel, and lightning rods of Stormglass Reach, the selection's platform, and parts of Ember Caldera's dragon and portals |
| `lake` | The ice of Blizzard Peak |
| `crystal` | The crystals of Blizzard Peak, and the lightning glass and lodestone of Stormglass Reach |
| `glacier` | All ice of Blizzard Peak that isn't the lake: the glacier, the cave, the ice blocks, and the spirit |
| `snow` | The bumps of the snow on Blizzard Peak, and the ripples on the water of Glory's Ascent |
| `fir` | The boughs of the firs on Blizzard Peak and Glory's Ascent |
| `stone` | The floor and the talons of the selection's platform |
| `rock` | The mountains around the platform, the rocks of Blizzard Peak and Stormglass Reach, and the mountain and standing stones of Glory's Ascent |
| `regolith` | The ground, the rift, and the floating rocks of Dark Abyss |
| `basalt` | The rock of Ember Caldera |
| `lava` | The lava of Ember Caldera |
| `dragon_scales` | The dragon of Ember Caldera |
| `dojo_wood` | The hall of statues and the old quarter of Blacklight Veil |
| `roof_tiles` | The tiled roofs of Blacklight Veil |
| `canopy` | The forests of Glory's Ascent, as seen from far above |
| `meadow` | The clearings and river banks of Glory's Ascent, and the plains of Stormglass Reach |
| `palace` | The walls of the palace of Glory's Ascent. A picture covers 36 m |
| `gilded` | Everything carved in gold there: rails, arches, and the crowns of its towers |
| `gilded_road` | The road of Glory's Ascent |
| `roots` | The wall of its tube: roots of Yggdrasil with golden sap between them. A picture covers 38 m |
| `bark` | The roots that stand out of that wall, its pillars, and those around both holes |

Each folder has these files:

| File | Content |
|---|---|
| `source.jpg` | The original, generated through OpenRouter for the project's author: with OpenAI's GPT Image 2.6 Sunburst (`openai/gpt-image-2.6-sunburst`) for `basalt`, `lava`, and `dragon_scales`, and Google's Nano Banana 3 (`google/gemini-nano-banana-3`) for the others |
| `color.png` | Colours |
| `normal.png` | Relief, with green pointing up |
| `orm.png` | Red: how open it is to light from around. Green: roughness. Blue: how metallic it is |

`build.py` makes the last three from the original. It closes the seams, evens out large patches that would give away the
repetition, and estimates the relief. The game only loads those three. After changing an original or a setting:

```bash
python3 assets/materials/build.py road    # or without a name, for all of them
```

`regolith` has no original: `regolith.py` computes all of its images, craters included. To rebuild it:

```bash
python3 assets/materials/regolith.py
```

`gilded_road` has no original either: `gilded_road.py` computes golden hexagons with light in their seams. To rebuild it:

```bash
python3 assets/materials/gilded_road.py
```

`palace`, `roots`, and `gilded_road` have a fourth file, `light.png`: what shines, which is the windows, the sap, and the seams.

`fir` has no original either, and doesn't repeat: `fir.py` draws two boughs needle by needle. The alpha of `color.png` is
their outline, and the green of `orm.png` is how likely snow lies there, instead of the roughness. To rebuild it:

```bash
python3 assets/materials/fir.py
```

## Prompts

All with an aspect ratio of 1:1, and a resolution of 2K with Nano Banana 3, or 1024 × 1024 in high quality with
Sunburst.

`basalt`:

> Seamless tileable texture, top-down orthographic photograph of rough volcanic basalt rock: dark charcoal and
> near-black stone with angular fractured blocks, deep narrow cracks, porous pumice patches, faint rusty-brown and grey
> ash dust. Evenly lit with flat diffuse light, no shadows from a direction, no perspective, fills the whole frame edge
> to edge, photorealistic PBR albedo map, very high detail, no text.

`lava`:

> Seamless tileable texture, top-down orthographic view of the surface of a lava lake: large irregular plates of cooled
> black and very dark brown crust with ropy pahoehoe folds, separated by a network of wide and thin cracks filled with
> intensely glowing molten lava, bright yellow-white in the wide centers fading to deep orange and red at the edges, a
> few small pools of churning molten rock. High contrast: the crust is almost black, only the molten parts are bright.
> No perspective, fills the whole frame edge to edge, photorealistic, very high detail, no text.

`dragon_scales`:

> Seamless tileable texture, flat orthographic view of futuristic mechanical armor plating for a robotic Chinese
> dragon: overlapping rounded scale-shaped plates in deep crimson lacquered metal with thin engraved traditional
> Chinese cloud and swirl patterns, fine gold inlay lines, small rivets and precise panel seams, slight wear showing
> bare steel on edges. Evenly lit with flat diffuse light, no directional shadows, no perspective, fills the whole
> frame edge to edge, photorealistic PBR albedo map, very high detail, no text, no characters.

`glacier`:

> Seamless tileable game texture, albedo map: vertical wall of a massive ancient glacier, a calving front of compressed
> ice. Deep saturated blue and turquoise ice with horizontal layers and folded bands, big vertical fractures and
> scalloped broken faces, milky white veins, thin seams of dark sediment, crusts of white snow on small ledges. Strictly
> frontal orthographic view, completely flat and even overcast lighting, no cast shadows, no highlights, no perspective,
> no vignette, no sky, no water. Realistic PBR material scan, evenly distributed detail without any single eye-catching
> feature. The left and right edges and the top and bottom edges match perfectly when repeated. No text, no objects.

`snow`:

> Seamless tileable game texture, albedo map: wind-blown fresh alpine snow. Soft sastrugi ripples and small drifts
> running diagonally, fine grain with tiny ice crystals, a few crusted patches, very subtle pale blue in the hollows.
> Bright white, low contrast. Strictly top-down orthographic view, completely flat and even overcast lighting, no cast
> shadows, no perspective, no vignette. Realistic PBR material scan, evenly distributed detail without any single
> eye-catching feature. The left and right edges and the top and bottom edges match perfectly when repeated. No
> footprints, no tracks, no stones, no plants, no text, no objects.

`road`:

> Seamless tileable game texture, albedo map: road surface of a futuristic anti-gravity race track. Dark graphite-blue
> composite plates with fine asphalt-like grain, a clean large grid of rectangular panels with thin recessed seams,
> small flush bolts at the panel corners, a few narrow maintenance hatches, faint worn streaks running vertically in
> driving direction, subtle scuffs. Strictly top-down orthographic view, completely flat and even lighting, no
> shadows, no highlights, no perspective, no vignette. Low contrast, dark, realistic PBR material scan. The left and
> right edges and the top and bottom edges match perfectly when repeated. No text, no logos, no road markings, no
> lights.

`metal`:

> Seamless tileable game texture, albedo map: painted metal hull plating for futuristic race track structures such as
> barriers, pillars and gates. Medium grey-blue brushed and painted steel, layered rectangular panels of different
> sizes, thin panel gaps, rows of small rivets, a few vents and service hatches, slightly chipped paint at the panel
> edges showing bare metal, light frost stains. Strictly frontal orthographic view, completely flat and even lighting,
> no shadows, no highlights, no perspective, no vignette. Realistic PBR material scan, medium contrast. The left and
> right edges and the top and bottom edges match perfectly when repeated. No text, no logos, no lights, no warning
> stripes.

`lake`:

> Seamless tileable game texture, albedo map: surface of a vast frozen lake seen from high above. Pale blue and
> turquoise ice with a natural network of white cracks and pressure ridges of different sizes, deep darker blue clear
> patches, and drifts of wind-blown snow in soft streaks. Strictly top-down orthographic view like a drone survey,
> completely flat and even lighting, no shadows, no perspective, no vignette, no horizon. Realistic, natural, evenly
> distributed detail without any single eye-catching feature. The left and right edges and the top and bottom edges
> match perfectly when repeated. No text, no objects.

`crystal`:

> Seamless tileable game texture, albedo map: face of a giant glacial ice crystal. Translucent pale cyan to deep blue
> ice with internal fracture planes, long vertical growth striations, trapped air bubbles, white hairline cracks, and
> light frost in places. Strictly frontal orthographic view, flat and even lighting, no strong highlights, no shadows,
> no perspective, no vignette. Realistic PBR material scan, evenly distributed detail. The left and right edges and
> the top and bottom edges match perfectly when repeated. No text, no objects, no background.

`stone`:

> Seamless tileable game texture, albedo map: floor of dark polished basalt and slate, honed natural stone with fine
> mineral grain, subtle lighter veins, tiny pits and light scratches from use. One continuous stone surface without
> any tiles, joints or edges. Strictly top-down orthographic view, completely flat and even lighting, no shadows, no
> highlights, no reflections, no perspective, no vignette. Realistic PBR material scan, neutral grey with a slight
> violet tint, low contrast, evenly distributed detail. The left and right edges and the top and bottom edges match
> perfectly when repeated. No text, no objects.

`rock`:

> Seamless tileable game texture, albedo map: rugged alpine rock face high in the mountains. Layered dark grey-violet
> granite with cracks, ledges and strata running mostly horizontally, a little wind-blown snow resting on small ledges
> and in crevices. Strictly frontal orthographic view, completely flat and even overcast lighting, no cast shadows, no
> perspective, no vignette, no sky. Realistic PBR material scan, evenly distributed detail without any single eye-
> catching feature. The left and right edges and the top and bottom edges match perfectly when repeated. No text, no
> objects, no plants.

`dojo_wood`:

> Seamless tileable game texture, albedo map: wall of an ancient mystic dojo, very dark lacquered wooden planks and
> square timber framing with a few bronze rivets, subtle wood grain and wear. Strictly frontal orthographic view,
> completely flat and even lighting, no shadows, no highlights, no perspective, no vignette. Realistic PBR material
> scan, low contrast, dark. The left and right edges and the top and bottom edges match perfectly when repeated. No
> text, no objects.

`roof_tiles`:

> Seamless tileable game texture, albedo map: traditional East Asian roof of dark blue-grey glazed clay tiles, rows of
> rounded ridged tiles running vertically, slight moss and wear. Strictly top-down orthographic view, completely flat
> and even lighting, no shadows from a direction, no perspective, no vignette. Realistic PBR material scan, evenly
> distributed detail. The left and right edges and the top and bottom edges match perfectly when repeated. No text, no
> objects.

`canopy`:

> Seamless tileable game texture, albedo map: dense Nordic spruce and fir forest seen from very high above, straight
> down, like a satellite or drone survey from 800 metres. Hundreds of small pointed conifer crowns, each a tiny
> star-shaped rosette, tightly packed with a few small dark gaps between them, crowns of slightly different sizes and
> ages, rich deep green with some olive, blue-green and a few golden-tinged trees. Strictly top-down orthographic view,
> completely flat and even overcast lighting, no cast shadows from a direction, no perspective, no vignette, no horizon.
> Realistic, evenly distributed detail without any single eye-catching feature. The left and right edges and the top and
> bottom edges match perfectly when repeated. No roads, no water, no clearings, no buildings, no text.

`meadow`:

> Seamless tileable game texture, albedo map: wild Nordic mountain meadow and forest floor seen from directly above.
> Short grass in warm green and straw gold, patches of moss, heather with a little purple, low blueberry shrubs, small
> flat grey stones with lichen, some bare brown earth. Strictly top-down orthographic view, completely flat and even
> overcast lighting, no cast shadows, no perspective, no vignette. Realistic PBR material scan, evenly distributed
> detail without any single eye-catching feature. The left and right edges and the top and bottom edges match perfectly
> when repeated. No trees, no paths, no flowers in focus, no text, no objects.

`palace`:

> Seamless tileable game texture, albedo map: facade of a colossal golden palace in Norse mythology style, seen strictly
> straight-on and orthographic. Four tall narrow pointed-arch windows per row, in two rows, glowing in warm bright
> amber-white light, each framed by slender golden columns and carved gold arches. Between them walls of warm ivory
> stone and brushed gold with bands of carved Viking knotwork, slim vertical ribs, small round shield medallions, and a
> horizontal golden frieze of interlaced knotwork between the rows. Completely flat and even lighting, no cast shadows,
> no perspective, no sky, no ground. Regular, architectural, precise, rich detail. The left and right edges and the top
> and bottom edges match perfectly when repeated. No text, no runes, no letters, no people.

`gilded`:

> Seamless tileable game texture, albedo map: polished antique gold metal, carved in shallow relief with interlaced
> Viking knotwork in broad ribbons, regular square repeat, with fine engraved lines along every ribbon and darker bronze
> patina in the recesses between them. Strictly frontal orthographic view, completely flat and even lighting, no cast
> shadows, no bright highlights, no reflections, no perspective, no vignette. Realistic PBR material scan, crisp, evenly
> distributed detail without any single eye-catching feature. The left and right edges and the top and bottom edges
> match perfectly when repeated. No text, no runes, no animals, no objects.

`roots`:

> Seamless tileable game texture, albedo map: a wall of densely interwoven giant roots of the mythical world tree, seen
> strictly straight-on. Thick and thin ancient roots, smooth and polished by time, flow mostly from the bottom to the
> top of the image, twisting around and over each other like Viking knotwork, dark umber and warm brown bark with fine
> grain, small patches of deep green moss. In the narrow gaps between the roots glows bright molten golden sap, thin
> luminous veins of pure amber-gold light that contrast strongly with the dark wood. Completely flat and even lighting,
> no cast shadows from a direction, no perspective, no vignette, no tunnel. Realistic PBR material scan, crisp, evenly
> distributed detail without any single eye-catching feature. The left and right edges and the top and bottom edges
> match perfectly when repeated. No text, no runes, no leaves, no animals.

`bark` (resolution 1K):

> Seamless tileable game texture, albedo map: bark of an ancient gigantic tree root, seen strictly straight-on. Long
> flowing fibres and deep furrows run from the bottom to the top of the image, gently twisting, dark umber and warm
> grey-brown wood, with a little deep green moss in the furrows and a few very thin veins of golden amber resin.
> Completely flat and even lighting, no cast shadows from a direction, no perspective, no vignette. Realistic PBR
> material scan, crisp, evenly distributed detail without any single eye-catching feature. The left and right edges and
> the top and bottom edges match perfectly when repeated. No text, no leaves, no animals, no objects.
