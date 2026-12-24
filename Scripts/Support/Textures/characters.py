# Supports Scripts/MakeAssets.cs and is not run directly. Draws the pictures with holes that the
# characters wear on cards: the lacing of lamellar armor, an embroidered trim and paper charms.
# All but the charms are drawn pale, since the material that shows them tints them.
# Usage: python3 -I characters.py <output folder>
import math
import os
import random
import sys

from PIL import Image, ImageChops, ImageDraw, ImageFilter, ImageStat

FINE = 4


def settle(picture):
    """Gives what is fully see-through the mean color of the rest, so that smaller copies do not darken at the edges."""
    alpha = picture.getchannel('A')
    mean = ImageStat.Stat(picture.convert('RGB'), alpha.point(lambda value: 255 if value > 8 else 0)).mean
    under = Image.new('RGB', picture.size, tuple(int(value) for value in mean))
    under.paste(picture.convert('RGB'), mask=alpha.point(lambda value: 255 if value > 0 else 0))
    under.putalpha(alpha)
    return under


def shrink(picture, size):
    """Brings a picture drawn large down to its size, which smooths its edges."""
    return picture.resize(size, Image.LANCZOS)


def lacing(path):
    """A pair of braided cords that run down the picture, which repeats sideways and downward."""
    size = 128 * FINE
    cords = Image.new('RGBA', (size, size), (0, 0, 0, 0))
    draw = ImageDraw.Draw(cords)
    wide = size * 0.2
    for middle in (size * 0.3, size * 0.7):
        for y in range(size):
            for x in range(int(middle - wide / 2.0), int(middle + wide / 2.0)):
                across = (x - middle) / (wide / 2.0)
                braid = math.sin((y + abs(across) * wide * 0.9) / size * 2.0 * math.pi * 8.0)
                shade = int(255 * (0.62 + 0.3 * (1.0 - across * across)) * (0.82 + 0.18 * braid))
                draw.point((x, y), fill=(shade, shade, shade, 255))
    settle(shrink(cords, (128, 128))).save(path)


def trim(path):
    """A band of embroidery that repeats sideways: two lines with lozenges, dots and little chevrons between them."""
    size = (256 * FINE, 64 * FINE)
    band = Image.new('RGBA', size, (0, 0, 0, 0))
    draw = ImageDraw.Draw(band)
    thread = (236, 232, 222, 255)
    for y in (0.1, 0.9):
        draw.rectangle((0, size[1] * y - 2 * FINE, size[0], size[1] * y + 2 * FINE), fill=thread)
    step = size[0] / 4.0
    for index in range(-1, 5):
        x = step * (index + 0.5)
        tall, half = size[1] * 0.27, step * 0.3
        middle = size[1] * 0.5
        draw.polygon(((x - half, middle), (x, middle - tall), (x + half, middle), (x, middle + tall)), outline=thread, width=3 * FINE)
        draw.ellipse((x - 4 * FINE, middle - 4 * FINE, x + 4 * FINE, middle + 4 * FINE), fill=thread)
        between = x + step / 2.0
        for sign in (-1.0, 1.0):
            tip = middle + sign * size[1] * 0.1
            edge = middle + sign * size[1] * 0.3
            draw.line(((between - step * 0.13, edge), (between, tip), (between + step * 0.13, edge)), fill=thread, width=3 * FINE)
    settle(shrink(band, (256, 64))).save(path)


def glyph(draw, box, ink):
    """Draws something that looks written with a brush into a box: a few bars, hooks and dots."""
    left, top, right, bottom = box
    wide, tall = right - left, bottom - top
    for _ in range(random.randint(4, 6)):
        kind = random.random()
        thick = int(random.uniform(0.07, 0.11) * wide)
        if kind < 0.4:
            y = top + random.uniform(0.12, 0.88) * tall
            draw.line(((left + random.uniform(0.02, 0.2) * wide, y), (right - random.uniform(0.02, 0.2) * wide, y + random.uniform(-0.06, 0.02) * tall)), fill=ink, width=thick)
        elif kind < 0.75:
            x = left + random.uniform(0.2, 0.8) * wide
            draw.line(((x, top + random.uniform(0.0, 0.25) * tall), (x + random.uniform(-0.05, 0.05) * wide, bottom - random.uniform(0.0, 0.2) * tall)), fill=ink, width=thick)
        elif kind < 0.92:
            x, y = left + random.uniform(0.25, 0.75) * wide, top + random.uniform(0.2, 0.6) * tall
            lean = random.choice((-1.0, 1.0))
            draw.line(((x, y), (x + lean * 0.3 * wide, y + 0.36 * tall)), fill=ink, width=thick)
        else:
            x, y = left + random.uniform(0.2, 0.8) * wide, top + random.uniform(0.2, 0.8) * tall
            draw.ellipse((x - thick, y - thick, x + thick, y + thick), fill=ink)


def charms(path, seed=5):
    """Two slips of paper side by side, each with a red seal over a column of brushed signs."""
    random.seed(seed)
    cell = (128 * FINE, 512 * FINE)
    sheet = Image.new('RGBA', (cell[0] * 2, cell[1]), (0, 0, 0, 0))
    for index in range(2):
        slip = Image.new('RGBA', cell, (0, 0, 0, 0))
        draw = ImageDraw.Draw(slip)
        left, right = cell[0] * 0.09, cell[0] * 0.91
        foot = cell[1] * (0.97 - 0.03 * index)
        draw.polygon(((left, 0), (right, 0), (right, foot - cell[1] * 0.012), (cell[0] * 0.5, foot), (left, foot - cell[1] * 0.02)), fill=(226, 216, 190, 255))
        red, ink = (150, 38, 24, 255), (30, 26, 24, 255)
        draw.rectangle((left + 6 * FINE, 6 * FINE, right - 6 * FINE, foot - cell[1] * 0.04), outline=red, width=2 * FINE)
        seal = (cell[0] * 0.27, cell[1] * 0.04, cell[0] * 0.73, cell[1] * 0.04 + cell[0] * 0.46)
        draw.rectangle(seal, fill=red)
        glyph(draw, (seal[0] + 5 * FINE, seal[1] + 5 * FINE, seal[2] - 5 * FINE, seal[3] - 5 * FINE), (226, 216, 190, 255))
        top = seal[3] + cell[1] * 0.035
        size = cell[0] * 0.5
        while top + size < foot - cell[1] * 0.06:
            glyph(draw, (cell[0] * 0.25, top, cell[0] * 0.75, top + size), ink)
            top += size * 1.16
        sheet.paste(slip, (index * cell[0], 0))
    small = shrink(sheet, (256, 512))
    grain = Image.effect_noise((256, 512), 18.0).filter(ImageFilter.GaussianBlur(0.6))
    toned = ImageChops.multiply(small.convert('RGB'), Image.merge('RGB', [grain.point(lambda value: 205 + value // 5)] * 3))
    toned.putalpha(small.getchannel('A'))
    settle(toned).save(path)


if __name__ == '__main__':
    folder = sys.argv[1]
    os.makedirs(folder, exist_ok=True)
    lacing(os.path.join(folder, 'Lacing.png'))
    trim(os.path.join(folder, 'Trim.png'))
    charms(os.path.join(folder, 'Charms.png'))
    print('drew the pictures of the characters in', folder)
