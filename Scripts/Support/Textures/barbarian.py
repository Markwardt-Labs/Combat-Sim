# Supports Scripts/MakeAssets.cs and is not run directly. Draws the pictures of the barbarian: the tufts that
# his furs are planted with (eight in two rows of four, each hanging from the top of its cell in thin locks
# that end in wisps, drawn pale since the material that shows them tints them), his hair, which keeps the
# layout of the long hair of the MakeHuman sources and is drawn anew as pale strands that end in pointed locks,
# his beard, which is the beard of the MakeHuman sources with the moustache that belongs to it set into a free
# corner, so that both are shown by one material, and his skin, which is a skin of the MakeHuman sources,
# weathered, with a band of dark paint smeared across the eyes and with old scars.
# Usage: python3 -I barbarian.py <output folder> <folder of the MakeHuman sources>
import math
import os
import random
import sys

from PIL import Image, ImageChops, ImageDraw, ImageFilter, ImageStat

FINE = 3
MOUSTACHE = (304, 4, 264)
# Lines on the body as places in the picture of the skin (u from the left, v from the bottom), which every
# MakeHuman body shares: the upper and the lower edge of the paint from temple to temple, where it has run
# down the cheeks, and the scars with how wide each is in pixels.
BAND = ([(0.8057, 0.3829), (0.8075, 0.3919), (0.8105, 0.4033), (0.8131, 0.4154), (0.8147, 0.4261), (0.815, 0.4363), (0.8144, 0.4475), (0.8139, 0.4593),
         (0.8141, 0.4714), (0.8146, 0.4832), (0.8141, 0.495), (0.8139, 0.507), (0.8144, 0.5189), (0.815, 0.53), (0.8147, 0.5403), (0.8131, 0.5509),
         (0.8105, 0.563), (0.8075, 0.5744), (0.8057, 0.5834)],
        [(0.852, 0.3776), (0.8532, 0.3878), (0.8553, 0.3984), (0.8583, 0.4091), (0.8593, 0.4216), (0.8603, 0.4338), (0.861, 0.4461), (0.8604, 0.4565),
         (0.8595, 0.4675), (0.856, 0.4832), (0.8595, 0.4989), (0.8604, 0.5099), (0.861, 0.5203), (0.8603, 0.5326), (0.8593, 0.5447), (0.8583, 0.5572),
         (0.8553, 0.568), (0.8532, 0.5785), (0.852, 0.5887)])
DRIPS = ([(0.8535, 0.398), (0.8597, 0.3967), (0.8662, 0.3957), (0.8728, 0.3952), (0.8798, 0.395)],
         [(0.8579, 0.4197), (0.8676, 0.4182), (0.8778, 0.4166), (0.8885, 0.4162), (0.9002, 0.4164)],
         [(0.859, 0.4409), (0.8641, 0.4404), (0.8693, 0.44), (0.8742, 0.4392), (0.8792, 0.4389)],
         [(0.8592, 0.5213), (0.8679, 0.5212), (0.8763, 0.5215), (0.8845, 0.5224), (0.8917, 0.5221)],
         [(0.8579, 0.5432), (0.8694, 0.5453), (0.8811, 0.5467), (0.8939, 0.547), (0.9081, 0.5463)],
         [(0.8544, 0.5642), (0.8608, 0.5654), (0.8675, 0.5664), (0.8745, 0.5671), (0.8819, 0.5673)])
SCARS = (([(0.7905, 0.5105), (0.8001, 0.5124), (0.8081, 0.515), (0.8149, 0.5173), (0.8213, 0.5192)], 3.6),
         ([(0.8528, 0.5221), (0.8618, 0.5245), (0.8695, 0.5271), (0.8768, 0.5304), (0.8838, 0.5326), (0.8909, 0.5347)], 3.6),
         ([(0.2909, 0.6236), (0.2978, 0.6152), (0.3033, 0.6102), (0.3088, 0.6057), (0.3155, 0.6018), (0.3239, 0.5996), (0.3314, 0.5968), (0.3389, 0.5934),
           (0.3466, 0.5897), (0.3531, 0.5865), (0.3593, 0.5842), (0.3644, 0.5813)], 3.4),
         ([(0.4253, 0.7576), (0.4302, 0.753), (0.4351, 0.7481), (0.4412, 0.7411), (0.4472, 0.734), (0.4526, 0.7274), (0.4586, 0.7223), (0.4664, 0.721),
           (0.4762, 0.7204)], 3.0),
         ([(0.2054, 0.6699), (0.2061, 0.6598), (0.2066, 0.6496), (0.2057, 0.6388), (0.2046, 0.6263), (0.2036, 0.6148), (0.2011, 0.605), (0.1985, 0.5971),
           (0.1958, 0.5912), (0.1944, 0.5849)], 3.0),
         ([(0.1913, 0.6555), (0.1921, 0.6463), (0.1914, 0.6369), (0.1912, 0.6273), (0.1906, 0.6179), (0.189, 0.6094), (0.1868, 0.6018), (0.1855, 0.5951),
           (0.1843, 0.5889), (0.1829, 0.5827)], 3.2),
         ([(0.1821, 0.6431), (0.1817, 0.6353), (0.1813, 0.6277), (0.1805, 0.6206), (0.1794, 0.6132), (0.1785, 0.6062), (0.1777, 0.5996), (0.1767, 0.5935),
           (0.1752, 0.5875), (0.1734, 0.5818)], 2.8),
         ([(0.1327, 0.8174), (0.1297, 0.8211), (0.1268, 0.8248), (0.1239, 0.828), (0.1211, 0.8313), (0.1185, 0.8347), (0.1163, 0.8381), (0.1142, 0.841)], 3.0))
# The edge of the long hair around the face as places in its picture, from the middle of the forehead down past
# the ear to the neck. This is the half at the left of the picture; the other half mirrors it about u = 0.3085.
HAIRLINE = ((0.0599, 0.9877), (0.0613, 0.9803), (0.0607, 0.9684), (0.059, 0.9602), (0.054, 0.9492), (0.0501, 0.935), (0.0477, 0.9147), (0.0385, 0.8875),
            (0.0294, 0.8613), (0.0233, 0.8346), (0.0168, 0.8007), (0.0122, 0.7717), (0.0106, 0.7451), (0.0109, 0.7232), (0.0127, 0.6956), (0.0177, 0.6685),
            (0.0229, 0.6309))
# Where the hair ends in its picture: the part at the left, which the cap of the hair shows, and the part at the
# right, which the sheets over it show, each as its edges in u and the v where its tips begin and where they end.
# characters_barbarian.py maps the cut ends of the hair into these.
ENDS = (((0.0, 0.618), (0.1, 0.012)), ((0.62, 1.0), (0.352, 0.288)))


def settle(picture):
    """Gives what is fully see-through the mean color of the rest, so that smaller copies do not darken at the edges."""
    alpha = picture.getchannel('A')
    mean = ImageStat.Stat(picture.convert('RGB'), alpha.point(lambda value: 255 if value > 8 else 0)).mean
    under = Image.new('RGB', picture.size, tuple(int(value) for value in mean))
    under.paste(picture.convert('RGB'), mask=alpha.point(lambda value: 255 if value > 0 else 0))
    under.putalpha(alpha)
    return under


def tone(value):
    """The color of a hair of a brightness between 0 and 1: a warm grey."""
    shade = max(0, min(255, int(255 * value)))
    return (shade, int(shade * 0.95), int(shade * 0.88), 255)


def lock(source, wide, root, half, tip, bend):
    """Returns where the middle of a lock is and how wide it is at a part of its way down."""
    wave = source.uniform(0.0, 6.0)

    def place(part):
        """The middle and the half width at a part from 0 at the root to 1 at the tip."""
        x = root + (tip[0] - root) * part ** 1.3 + bend * wide * math.sin(math.pi * part)
        swell = 1.0 + 0.2 * math.sin(part * 8.0 + wave)
        return x, tip[1] * part, half * swell * max(0.0, 1.0 - part ** 1.5) ** 0.75

    return place


def tuft(source, cell, long, bright):
    """One tuft: many thin locks of different lengths that start side by side at the top, the longer ones
    behind the shorter ones. Each is solid near its root and frays into single hairs toward its tip, and its
    hairs are dark at the root and pale at the tip."""
    wide, tall = cell
    picture = Image.new('RGBA', cell, (0, 0, 0, 0))
    draw = ImageDraw.Draw(picture)
    locks = []
    count = source.randint(13, 17)
    for index in range(count):
        root = wide * (0.13 + 0.74 * (index + source.uniform(0.1, 0.9)) / count)
        edge = abs(2.0 * root / wide - 1.0)
        reach = tall * long * source.uniform(0.5, 1.0) * (1.0 - 0.3 * edge ** 2)
        tip = (min(wide * 0.94, max(wide * 0.06, root + wide * source.gauss(0.0, 0.06))), reach)
        locks.append((reach, lock(source, wide, root, wide * source.uniform(0.07, 0.115), tip, source.uniform(-0.04, 0.04)), source.uniform(0.7, 1.12)))
    for reach, place, shade in sorted(locks, key=lambda item: -item[0]):
        steps = 20
        top = tall * source.uniform(0.008, 0.035)
        sides = [(place(step / steps), max(0.0, min(1.0, 1.3 - 1.75 * step / steps))) for step in range(steps + 1)]
        outline = ([(x - half * core, max(top, y)) for (x, y, half), core in sides if core > 0.0]
                   + [(x + half * core, max(top, y)) for (x, y, half), core in reversed(sides) if core > 0.0])
        draw.polygon(outline, fill=tone(0.3 * bright * shade))
        hairs = []
        for _ in range(58):
            across = source.uniform(-1.0, 1.0)
            end = source.uniform(0.72, 1.06) if abs(across) < 0.55 else source.uniform(0.4, 0.95)
            hairs.append((source.uniform(0.55, 1.2), across, source.uniform(0.0, 0.25), end, source.uniform(-0.3, 0.3), source.uniform(1.5, 2.9) * FINE))
        for light, across, start, end, sway, thick in sorted(hairs, key=lambda hair: hair[0]):
            before = None
            for step in range(15):
                part = start + (end - start) * step / 14.0
                x, y, half = place(min(part, 1.0))
                y += tall * 0.1 * max(0.0, part - 1.0)
                x += half * (across + sway * math.sin(part * 7.0 + across * 5.0)) * 1.04
                if before is not None:
                    value = bright * shade * light * (0.34 + 0.66 * part ** 0.8)
                    draw.line((before, (x, y)), fill=tone(value), width=max(1, int(round(thick * (1.0 - 0.6 * step / 14.0)))))
                before = (x, y)
    return picture


def tufts(path, seed=23):
    """Eight tufts of fur in two rows of four: long shaggy ones above and shorter, fuller ones below."""
    source = random.Random(seed)
    cell = (256 * FINE, 512 * FINE)
    sheet = Image.new('RGBA', (cell[0] * 4, cell[1] * 2), (0, 0, 0, 0))
    for index in range(8):
        long = 0.98 if index < 4 else 0.8
        made = tuft(source, cell, long, source.uniform(0.84, 1.0))
        sheet.paste(made, ((index % 4) * cell[0], (index // 4) * cell[1]))
    settle(sheet.resize((1024, 1024), Image.LANCZOS)).save(path)


def beard(path, sources):
    """The beard with its moustache: the picture of the beard, which leaves the middle of its top free, and
    the picture of the moustache made small in that place."""
    folder = os.path.join(sources, 'packs', 'bodyparts05', 'clothes')
    whole = Image.open(os.path.join(folder, 'rehmanpolanski_beard_viking', 'BeardViking.png')).convert('RGBA')
    small = Image.open(os.path.join(folder, 'rehmanpolanski_moustache_viking', 'MoustacheViking.png')).convert('RGBA')
    left, top, size = MOUSTACHE
    whole.paste(small.resize((size, size), Image.LANCZOS), (left, top))
    settle(whole).save(path)


def clouds(source, size, cell):
    """Smooth random greys, with patches about a cell (its width and its height in pixels) large."""
    small = Image.new('L', (max(2, size[0] // cell[0]), max(2, size[1] // cell[1])))
    small.putdata([source.randrange(256) for _ in range(small.size[0] * small.size[1])])
    return small.resize(size, Image.BICUBIC)


def spot(place, size):
    """The pixel of a place in a picture."""
    return place[0] * size[0], (1.0 - place[1]) * size[1]


def stroke(draw, line, size, wide):
    """Draws a line through places as round dabs, as wide in pixels as wide(part) tells along its way from 0 to 1."""
    points = [spot(place, size) for place in line]
    last = len(points) - 1
    for index in range(last):
        (x, y), (ahead, below) = points[index], points[index + 1]
        steps = max(2, int(math.hypot(ahead - x, below - y)))
        for step in range(steps + 1):
            half = wide((index + step / steps) / last) / 2.0
            at = (x + (ahead - x) * step / steps, y + (below - y) * step / steps)
            draw.ellipse((at[0] - half, at[1] - half, at[0] + half, at[1] + half), fill=255)


def frayed(shape, source, soft, cell, hard=3.0):
    """Frays the edge of a painted shape: it is blurred, pushed in and out by clouds and made hard again."""
    push = clouds(source, shape.size, cell).point(lambda value: int(128 + (value - 128) * 0.6))
    pushed = ImageChops.add(shape.filter(ImageFilter.GaussianBlur(soft)), push, 1.0, -128)
    return pushed.point(lambda value: max(0, min(255, int((value - 128) * hard + 128))))


def laid(picture, color, shape, share):
    """Lays a color onto a picture where a shape is, as thickly as a share of it."""
    return Image.composite(Image.new('RGB', picture.size, color), picture, shape.point(lambda value: int(value * share)))


def strands(source, size):
    """Hair that hangs straight down a picture, as greys: single hairs that sway a little on their way, in
    locks of a few centimeters that differ in brightness, which is what still shows from far away."""
    wide, tall = size
    ground = Image.blend(clouds(source, size, (wide // 85, tall // 3)), clouds(source, size, (wide // 340, tall // 9)), 0.4)
    draw = ImageDraw.Draw(ground)
    for _ in range(5200):
        x, y = source.uniform(0.0, wide), source.uniform(-0.3 * tall, tall)
        long, swing = source.uniform(0.15, 0.7) * tall, source.uniform(1.0, 5.0) * wide / 1024.0
        wave, start = source.uniform(0.2, 0.6) * tall, source.uniform(0.0, 6.3)
        line = [(x + swing * math.sin(start + 6.3 * long * step / 12.0 / wave), y + long * step / 12.0) for step in range(13)]
        draw.line(line, fill=int(source.triangular(70, 250, 170)), width=max(1, source.choice((1, 2, 2, 2, 3, 3, 4)) * wide // 2048))
    locks = Image.blend(clouds(source, size, (wide // 80, tall // 2)), clouds(source, size, (wide // 26, tall // 2)), 0.45)
    return ImageChops.multiply(ground, locks.point(lambda value: int(max(150, min(255, 205 + (value - 128) * 1.1)))))


def tips(source, size, broad):
    """The ends of hair as a mask that is as wide and as tall as a size: locks about so broad hang down from its
    top and end in points at different heights, with a few single hairs that reach further."""
    wide, tall = size
    mask = Image.new('L', size, 0)
    draw = ImageDraw.Draw(mask)
    x = -float(broad)
    while x < wide:
        width = broad * source.uniform(0.5, 1.7)
        reach = tall * source.uniform(0.3, 1.0)
        draw.polygon([(x, -1), (x + width, -1), (x + width, reach * 0.45), (x + width * source.uniform(0.2, 0.8), reach), (x, reach * 0.45)], fill=255)
        for _ in range(3):
            at = x + width * source.uniform(0.1, 0.9)
            draw.line([(at, 0), (at + width * source.uniform(-0.2, 0.2), min(tall, reach * source.uniform(0.9, 1.25)))], fill=255, width=max(1, int(broad / 9.0)))
        x += width * source.uniform(0.5, 0.9)
    return mask


def mane(path, sources, seed=17):
    """The hair of the barbarian, in the layout of the long hair of the MakeHuman sources. That picture has a
    highlight painted across the top of the head and black between its halves, which shows as a pale patch and
    dark bars at the parting, so the strands are drawn anew, pale and without light of their own, over all of the
    picture. What is see-through stays so where the sheets of the hair need it and at the forehead, the edge
    around the face gets thin gaps between its hairs, and the hair ends in locks instead of a fade."""
    source = random.Random(seed)
    stock = Image.open(os.path.join(sources, 'system', 'hair', 'long01', 'long01_diffuse.png')).convert('RGBA')
    size = stock.size
    wide, tall = size
    grey = strands(source, size)
    (cap, (begin, end)), (sheets, (above, below)) = ENDS
    left = int(sheets[0] * wide)
    grey.paste(strands(source, (2 * (wide - left), tall)).resize((wide - left, tall), Image.LANCZOS), (left, 0))
    fade = Image.new('L', (1, tall))
    fade.putdata([int(212 + 43 * y / tall) for y in range(tall)])
    grey = ImageChops.multiply(grey, fade.resize(size))
    picture = Image.merge('RGB', [grey.point(lambda value, scale=scale: int(value * scale)) for scale in (1.0, 0.95, 0.88)])
    given = stock.getchannel('A')
    alpha = given.copy()
    left, right = int(cap[0] * wide), int(cap[1] * wide)
    top, bottom = int((1.0 - begin) * tall), int((1.0 - end) * tall)
    ImageDraw.Draw(alpha).rectangle((left, 0, right - 1, top), fill=255)
    for first, last in ((0.02, 0.085), (0.532, 0.597)):
        box = (int(first * wide), 0, int(last * wide), int(0.1 * tall))
        alpha.paste(given.crop(box), box)
    for mirrored in (False, True):
        edge = [(0.617 - u if mirrored else u, v) for u, v in HAIRLINE]
        for _ in range(46):
            start, inset = source.uniform(0.0, len(edge) - 1.0), source.uniform(0.001, 0.012) * (-1.0 if mirrored else 1.0)
            long = source.uniform(0.3, 1.3)
            line = []
            for step in range(5):
                part = min(len(edge) - 1.001, start + long * step / 4.0)
                (u, v), (ahead, under) = edge[int(part)], edge[int(part) + 1]
                share = part - int(part)
                line.append(spot((u + (ahead - u) * share + inset, v + (under - v) * share), size))
            ImageDraw.Draw(alpha).line(line, fill=0, width=source.choice((2, 3, 3)))
    alpha.paste(tips(source, (right - left, bottom - top), wide * 0.012), (left, top))
    ImageDraw.Draw(alpha).rectangle((left, bottom, right - 1, tall), fill=0)
    left, right = int(sheets[0] * wide), wide
    top, bottom = int((1.0 - above) * tall), int((1.0 - below) * tall)
    rows = given.crop((left, top - 1, right, top)).resize((right - left, bottom - top))
    alpha.paste(ImageChops.multiply(rows, tips(source, (right - left, bottom - top), wide * 0.006)), (left, top))
    ImageDraw.Draw(alpha).rectangle((left, bottom, right - 1, tall), fill=0)
    picture.putalpha(alpha.filter(ImageFilter.GaussianBlur(0.8)))
    settle(picture.resize((1024, 1024), Image.LANCZOS)).save(path)


def skin(path, sources, seed=41):
    """The skin of the barbarian: a skin of the MakeHuman sources, a little darker and blotched by weather and
    dirt, with a band of dark paint smeared across the eyes by hand, which has run down the cheeks, and with
    scars: through the left brow and down the cheek, across the belly and the chest, three claw marks on the
    back and one on the right arm."""
    source = random.Random(seed)
    folder = os.path.join(sources, 'system', 'skins', 'young_caucasian_male2')
    name = [file for file in sorted(os.listdir(folder)) if 'diffuse' in file][0]
    picture = Image.open(os.path.join(folder, name)).convert('RGB').resize((2048, 2048), Image.LANCZOS)
    size = picture.size
    worn = Image.merge('RGB', [channel.point(lambda value, scale=scale: int(value * scale)) for channel, scale in zip(picture.split(), (0.8, 0.72, 0.66))])
    picture = Image.composite(worn, picture, clouds(source, size, (26, 26)).point(lambda value: int(46 + value * 0.2)))
    paint, runs = Image.new('L', size, 0), Image.new('L', size, 0)
    upper, lower = BAND
    ImageDraw.Draw(paint).polygon([spot(place, size) for place in upper + lower[::-1]], fill=255)
    for line in DRIPS:
        begin = source.uniform(9.0, 15.0)
        stroke(ImageDraw.Draw(runs), line, size, lambda part, begin=begin: begin * (1.0 - 0.72 * part))
    smears = clouds(source, size, (5, 90)).point(lambda value: int(190 + value * 0.25))
    paint = ImageChops.lighter(ImageChops.multiply(frayed(paint, source, 5.0, (9, 9)), smears), runs.filter(ImageFilter.GaussianBlur(1.3)))
    low, high = (1.0 - upper[-1][1]) * size[1], (1.0 - upper[0][1]) * size[1]
    fade = Image.new('L', (1, size[1]))
    fade.putdata([int(255 * max(0.0, min(1.0, (y - low) / 46.0, (high - y) / 46.0))) for y in range(size[1])])
    paint = ImageChops.multiply(paint, fade.resize(size))
    picture = laid(picture, (25, 29, 37), paint, 0.9)
    edge, core = Image.new('L', size, 0), Image.new('L', size, 0)
    for line, wide in SCARS:
        wave = source.uniform(0.0, 6.0)
        line = [(u + source.gauss(0.0, 0.0006), v + source.gauss(0.0, 0.0006)) for u, v in line]

        def width(part, wide=wide, wave=wave):
            """How wide a scar is along its way: uneven, and it runs out to a point at both ends."""
            return wide * (0.72 + 0.28 * math.sin(part * 9.0 + wave)) * min(1.0, part * 4.0 + 0.2, (1.0 - part) * 4.0 + 0.2)

        stroke(ImageDraw.Draw(edge), line, size, lambda part, width=width: width(part) + 3.4)
        stroke(ImageDraw.Draw(core), line, size, width)
    healed = clouds(source, size, (14, 14)).point(lambda value: int(max(0, min(255, 150 + (value - 128) * 2.2))))
    picture = laid(picture, (126, 76, 68), edge.filter(ImageFilter.GaussianBlur(1.5)), 0.3)
    picture = laid(picture, (224, 190, 178), ImageChops.multiply(core.filter(ImageFilter.GaussianBlur(0.8)), healed), 0.66)
    picture.save(path, quality=92)


if __name__ == '__main__':
    folder = sys.argv[1]
    os.makedirs(folder, exist_ok=True)
    tufts(os.path.join(folder, 'FurTufts.png'))
    mane(os.path.join(folder, 'HairRaider.png'), sys.argv[2])
    beard(os.path.join(folder, 'BeardRaider.png'), sys.argv[2])
    skin(os.path.join(folder, 'Skin_raider.jpg'), sys.argv[2])
    print('drew the pictures of the barbarian in', folder)
