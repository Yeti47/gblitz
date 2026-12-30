#!/usr/bin/env python3
"""Makes the city's images for Blacklight Veil: screens.png, signs.png, the facades, and the shopfronts.

Usage: ./signs.py    (needs numpy, Pillow with libraqm, and the Noto Sans CJK fonts)

The pictures are in art/. Every word is set here, so that it is spelled right: no image model writes it.
"""
import math
from pathlib import Path

import numpy as np
from PIL import Image, ImageDraw, ImageFilter, ImageFont

FOLDER = Path(__file__).parent
FONT = "/usr/share/fonts/google-noto-sans-cjk-vf-fonts/NotoSansCJK-VF.ttc"
FACES = {"ja": 0, "ko": 1}
CELL = 512  # of a screen


def font(language, size, weight=b"Black"):
    face = ImageFont.truetype(FONT, size, index=FACES[language])
    face.set_variation_by_name(weight)
    return face


def fitted(draw, text, language, width, size):
    """The largest font up to a size in which the text is no wider than this."""
    while size > 20 and draw.textlength(text, font=font(language, size), language=language) > width:
        size -= 4
    return font(language, size)


def neon(image, place, text, language, face, color, anchor="mm"):
    """Letters that glow: a soft halo in their colour below an almost white core."""
    halo = Image.new("RGB", image.size)
    ImageDraw.Draw(halo).text(place, text, font=face, fill=color, anchor=anchor, language=language)
    halo = halo.filter(ImageFilter.GaussianBlur(face.size / 9))
    pixels = np.minimum(np.asarray(image, np.float32) + np.asarray(halo, np.float32) * 1.3, 255)
    image.paste(Image.fromarray(pixels.astype(np.uint8)))
    core = tuple(int(c * 0.35 + 255 * 0.65) for c in color)
    ImageDraw.Draw(image).text(place, text, font=face, fill=core, anchor=anchor, language=language)


def picture_ad(art, column, row, title, language, color):
    half = art.width // 2
    inset = art.width // 64  # keeps the gutters and frames out
    box = (column * half + inset, row * half + inset, (column + 1) * half - inset, (row + 1) * half - inset)
    ad = art.crop(box).resize((CELL, CELL), Image.Resampling.LANCZOS)
    shade = Image.new("L", (CELL, CELL))
    ImageDraw.Draw(shade).rectangle((0, CELL - 130, CELL, CELL), fill=205)
    ad = Image.composite(Image.new("RGB", ad.size, (10, 4, 20)), ad, shade.filter(ImageFilter.GaussianBlur(14)))
    face = fitted(ImageDraw.Draw(ad), title, language, CELL - 40, 80)
    neon(ad, (CELL / 2, CELL - 66), title, language, face, color)
    return ad


def text_ad(lines, language, top, bottom, color):
    ramp = np.linspace(0, 1, CELL)[:, None, None]
    ad = Image.fromarray((np.array(top) * (1 - ramp) + np.array(bottom) * ramp).repeat(CELL, 1).astype(np.uint8))
    draw = ImageDraw.Draw(ad)
    draw.ellipse((56, 56, CELL - 56, CELL - 56), outline=color, width=6)
    for i, line in enumerate(lines):
        face = fitted(draw, line, language, CELL - 90, 120 if i == 0 else 64)
        neon(ad, (CELL / 2, CELL / 2 + (i - (len(lines) - 1) / 2) * 130), line, language, face, color)
    return ad


def screens():
    """Four by four ads, which the game shows one after another."""
    art, stars, fun = (Image.open(FOLDER / "art" / f"ads_{name}.jpg").convert("RGB") for name in
                       ("source", "stars", "fun"))
    ads = [
        picture_ad(art, 0, 0, "고양이 치즈 피자", "ko", (255, 210, 60)),
        picture_ad(art, 1, 0, "번개 라면", "ko", (80, 220, 255)),
        picture_ad(art, 0, 1, "不死鳥カレー", "ja", (255, 120, 40)),
        picture_ad(art, 1, 1, "鶴の宅配便", "ja", (200, 150, 255)),
        text_ad(["지-블리츠", "결승전"], "ko", (8, 4, 40), (90, 0, 90), (60, 240, 255)),
        text_ad(["Gブリッツ", "開催中"], "ja", (40, 0, 30), (6, 10, 50), (255, 60, 170)),
        text_ad(["夜桜まつり", "今夜"], "ja", (30, 0, 40), (110, 20, 70), (255, 170, 215)),
        text_ad(["달빛 소다", "시원하게"], "ko", (0, 20, 40), (0, 80, 90), (170, 255, 220)),
        picture_ad(stars, 0, 0, "星空ライブ", "ja", (255, 110, 220)),
        picture_ad(stars, 1, 0, "벚꽃 향수", "ko", (230, 170, 255)),
        picture_ad(stars, 0, 1, "夢の音", "ja", (90, 200, 255)),
        picture_ad(stars, 1, 1, "버블티 로봇", "ko", (90, 255, 230)),
        picture_ad(fun, 0, 0, "宇宙おにぎり", "ja", (255, 170, 70)),
        picture_ad(fun, 1, 0, "네온 드라이브", "ko", (255, 90, 190)),
        picture_ad(fun, 0, 1, "光の鯉", "ja", (200, 140, 255)),
        picture_ad(fun, 1, 1, "숯불 삼겹살", "ko", (255, 190, 80)),
    ]
    sheet = Image.new("RGB", (CELL * 4, CELL * 4))
    for i, ad in enumerate(ads):
        sheet.paste(ad, (i % 4 * CELL, i // 4 * CELL))
    sheet.save(FOLDER / "screens.png", optimize=True)


def signs():
    """Eight upright neon signs beside each other."""
    words = [("라면", "ko", (255, 70, 60)), ("노래방", "ko", (60, 230, 255)), ("지-블리츠", "ko", (255, 60, 180)),
             ("ラーメン", "ja", (255, 180, 40)), ("カラオケ", "ja", (180, 90, 255)), ("薬", "ja", (60, 255, 140)),
             ("치킨", "ko", (255, 220, 60)), ("Gブリッツ", "ja", (80, 170, 255))]
    sheet = Image.new("RGB", (2048, 1024), (6, 4, 10))
    for i, (word, language, color) in enumerate(words):
        sign = Image.new("RGB", (256, 1024), (14, 8, 22))
        ImageDraw.Draw(sign).rounded_rectangle((10, 10, 245, 1013), 28, outline=color, width=8)
        letters = [c for c in word if c != "-"]
        step = min(190, 940 // len(letters))
        face = font(language, min(170, int(step * 0.9)))
        for k, letter in enumerate(letters):
            # written downwards, the long vowel mark stands upright
            upright = "｜" if letter == "ー" else letter
            neon(sign, (128, 512 + (k - (len(letters) - 1) / 2) * step), upright, language, face, color)
        sheet.paste(sign, (i * 256, 0))
    sheet.save(FOLDER / "signs.png", optimize=True)


def facade(name, seed, warm):
    """Sixteen floors of eight windows, of which some are lit. It repeats without seams."""
    random = np.random.default_rng(seed)
    size, across, floors = 1024, 8, 16
    wall = random.normal(0, 3, (size, size))[..., None] + np.array([26, 24, 36])
    light = np.zeros((size, size, 3))
    wide, high = size // across, size // floors
    palette = [(255, 196, 120), (255, 224, 170), (255, 150, 90)] if warm else [(120, 210, 255), (190, 160, 255),
                                                                               (235, 240, 255)]
    for floor in range(floors):
        row_lit = random.random() < 0.12  # now and then a whole floor works late
        for column in range(across):
            x, y = column * wide, floor * high
            wall[y + 10:y + high - 8, x + 8:x + wide - 8] = (10, 12, 22)
            if row_lit or random.random() < 0.3:
                color = np.array(palette[random.integers(len(palette))]) * random.uniform(0.35, 1.0)
                fade = np.linspace(1.0, 0.55, high - 18)[:, None, None]
                light[y + 10:y + high - 8, x + 8:x + wide - 8] = color * fade
                light[y + 10:y + high - 8, x + wide // 2 - 2:x + wide // 2 + 2] *= 0.25
    Image.fromarray(np.clip(wall, 0, 255).astype(np.uint8)).save(FOLDER / f"{name}.png", optimize=True)
    Image.fromarray(light.astype(np.uint8)).save(FOLDER / f"{name}_light.png", optimize=True)


def lit(source, name, size, dark, bright):
    """A painted facade, and what of it shines by itself: its brightest parts."""
    image = Image.open(FOLDER / "art" / f"{source}.jpg").convert("RGB").resize((size, size), Image.Resampling.LANCZOS)
    pixels = np.asarray(image, np.float32)
    value = pixels.max(axis=2, keepdims=True)
    glow = np.clip((value - dark) / (bright - dark), 0, 1) ** 1.5
    image.save(FOLDER / f"{name}.png", optimize=True)
    Image.fromarray((pixels * glow).astype(np.uint8)).save(FOLDER / f"{name}_light.png", optimize=True)


screens()
signs()
lit("shops_source", "shops", 2048, 100, 235)
lit("highrise_source", "highrise", 2048, 130, 240)
facade("facade_warm", 3, warm=True)
facade("facade_cool", 8, warm=False)
