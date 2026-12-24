# Supports Scripts/MakeAssets.cs and is not run directly. Composes the foliage textures of the trees
# and the ground cover (a bough of leaves, a spray of needles, a twig in blossom, a tuft of grass)
# from CC0 atlases of single scanned leaves from ambientCG, as color pictures with transparency.
# Usage: python3 -I foliage.py <cache folder> <output folder> [name ...]
import io
import math
import os
import random
import sys
import urllib.request
import zipfile

from PIL import Image, ImageChops, ImageDraw, ImageEnhance, ImageFilter, ImageStat

AGENT = {'User-Agent': 'asset-fetch/1.0'}
SIZE = 1024


def archive(cache, atlas):
    """Returns the zip of an atlas, downloading it on first use."""
    path = os.path.join(cache, atlas, 'set.zip')
    if not os.path.exists(path) or os.path.getsize(path) == 0:
        os.makedirs(os.path.dirname(path), exist_ok=True)
        request = urllib.request.Request('https://ambientcg.com/get?file=%s_2K-JPG.zip' % atlas, headers=AGENT)
        with urllib.request.urlopen(request, timeout=300) as response:
            data = response.read()
        with open(path + '.part', 'wb') as file:
            file.write(data)
        os.replace(path + '.part', path)
    return path


def islands(mask):
    """Labels the connected patches of a small black and white picture and returns their boxes."""
    width, height = mask.size
    pixels = mask.load()
    seen = bytearray(width * height)
    boxes = []
    for start_y in range(height):
        for start_x in range(width):
            if seen[start_y * width + start_x] or not pixels[start_x, start_y]:
                continue
            stack = [(start_x, start_y)]
            seen[start_y * width + start_x] = 1
            left, top, right, bottom, count = start_x, start_y, start_x, start_y, 0
            members = []
            while stack:
                x, y = stack.pop()
                members.append((x, y))
                count += 1
                left, right, top, bottom = min(left, x), max(right, x), min(top, y), max(bottom, y)
                for near_x, near_y in ((x + 1, y), (x - 1, y), (x, y + 1), (x, y - 1)):
                    if 0 <= near_x < width and 0 <= near_y < height and not seen[near_y * width + near_x] \
                            and pixels[near_x, near_y]:
                        seen[near_y * width + near_x] = 1
                        stack.append((near_x, near_y))
            boxes.append((count, (left, top, right + 1, bottom + 1), members))
    return boxes


def pieces(cache, atlas, base='bottom', least=0.004):
    """Cuts an atlas into its leaves: pictures with transparency, each turned to stand on its stem."""
    with zipfile.ZipFile(archive(cache, atlas)) as bundle:
        color = Image.open(io.BytesIO(bundle.read('%s_2K-JPG_Color.jpg' % atlas))).convert('RGB')
        opacity = Image.open(io.BytesIO(bundle.read('%s_2K-JPG_Opacity.jpg' % atlas))).convert('L')
    step = 4
    small = opacity.resize((opacity.width // step, opacity.height // step), Image.BOX).point(lambda v: 255 if v > 24 else 0)
    found = []
    for count, box, members in islands(small):
        if count < least * small.width * small.height:
            continue
        own = Image.new('L', small.size, 0)
        own_pixels = own.load()
        for x, y in members:
            own_pixels[x, y] = 255
        own = own.filter(ImageFilter.MaxFilter(5)).resize(opacity.size, Image.BILINEAR)
        left, top, right, bottom = (max(0, box[0] * step - 8), max(0, box[1] * step - 8),
                                    min(opacity.width, box[2] * step + 8), min(opacity.height, box[3] * step + 8))
        area = (left, top, right, bottom)
        alpha = ImageChops.multiply(opacity.crop(area), own.crop(area))
        piece = color.crop(area).convert('RGBA')
        piece.putalpha(alpha)
        turn = {'bottom': 0, 'right': 90, 'left': -90, 'top': 180}[base]
        if turn:
            piece = piece.rotate(-turn, expand=True, resample=Image.BICUBIC)
        piece = piece.crop(piece.getchannel('A').point(lambda v: 255 if v > 24 else 0).getbbox())
        foot = piece.getchannel('A').crop((0, int(piece.height * 0.97), piece.width, piece.height)).point(
            lambda v: 255 if v > 24 else 0).getbbox()
        stem = (foot[0] + foot[2]) / 2.0 if foot else piece.width / 2.0
        found.append((box[1] // 40, box[0], piece, stem))
    found.sort(key=lambda entry: (entry[0], entry[1]))
    return [(piece, stem) for _, _, piece, stem in found]


class Canvas:
    """A picture with transparency that leaves and twigs are laid onto."""

    def __init__(self, width=SIZE, height=SIZE, seed=1):
        self.image = Image.new('RGBA', (width, height), (0, 0, 0, 0))
        self.rand = random.Random(seed)

    def twig(self, points, width, color=(74, 60, 46)):
        """Draws a twig along points, thinning toward its end."""
        over = 3
        layer = Image.new('RGBA', (self.image.width * over, self.image.height * over), (0, 0, 0, 0))
        draw = ImageDraw.Draw(layer)
        count = len(points) - 1
        for index in range(count):
            thickness = max(1.0, width * (1.0 - 0.75 * index / count)) * over
            a, b = points[index], points[index + 1]
            draw.line((a[0] * over, a[1] * over, b[0] * over, b[1] * over), fill=color + (255,), width=int(round(thickness)))
            radius = thickness / 2.0
            draw.ellipse((b[0] * over - radius, b[1] * over - radius, b[0] * over + radius, b[1] * over + radius),
                         fill=color + (255,))
        self.image.alpha_composite(layer.resize(self.image.size, Image.LANCZOS))

    def lay(self, piece, stem, at, angle, length, shade=1.0, tint=None, flip=False):
        """Lays a leaf with its stem at a point, pointing at an angle (0 is up, positive turns clockwise)."""
        scale = length / piece.height
        size = (max(2, int(piece.width * scale)), max(2, int(piece.height * scale)))
        leaf = piece.resize(size, Image.LANCZOS)
        stem_x = stem * scale
        if flip:
            leaf = leaf.transpose(Image.FLIP_LEFT_RIGHT)
            stem_x = size[0] - stem_x
        if shade != 1.0 or tint is not None:
            alpha = leaf.getchannel('A')
            body = ImageEnhance.Brightness(leaf.convert('RGB')).enhance(shade)
            if tint is not None:
                body = ImageChops.multiply(body, Image.new('RGB', size, tint))
            leaf = body.convert('RGBA')
            leaf.putalpha(alpha)
        reach = int(math.hypot(max(stem_x, size[0] - stem_x), size[1])) + 2
        board = Image.new('RGBA', (reach * 2, reach * 2), (0, 0, 0, 0))
        board.paste(leaf, (int(reach - stem_x), reach - size[1]))
        board = board.rotate(-angle, resample=Image.BICUBIC)
        left, top = int(at[0]) - reach, int(at[1]) - reach
        source = (max(0, -left), max(0, -top), min(board.width, self.image.width - left), min(board.height, self.image.height - top))
        if source[2] > source[0] and source[3] > source[1]:
            self.image.alpha_composite(board, (max(0, left), max(0, top)), source)

    def save(self, folder, name):
        """Writes the picture as the color of a texture set."""
        path = os.path.join(folder, name, name + '_Color.png')
        os.makedirs(os.path.dirname(path), exist_ok=True)
        alpha = self.image.getchannel('A')
        covered = alpha.resize((1, 1), Image.BOX).getpixel((0, 0)) / 255.0
        # What is see-through takes the mean color of what is not, or the smaller copies of the picture darken at every edge.
        mean = ImageStat.Stat(self.image.convert('RGB'), alpha.point(lambda value: 255 if value > 127 else 0)).mean
        under = Image.new('RGB', self.image.size, tuple(int(value) for value in mean))
        under.paste(self.image.convert('RGB'), mask=alpha)
        under.putalpha(alpha)
        self.image = under
        self.image.save(path, optimize=True)
        print('%s: %d x %d, %d%% covered' % (os.path.relpath(path), self.image.width, self.image.height, covered * 100))


def along(points, share):
    """Returns the point and the heading (degrees from up, clockwise) at a share of the way along points."""
    spans = [math.dist(points[index], points[index + 1]) for index in range(len(points) - 1)]
    goal = share * sum(spans)
    for index, span in enumerate(spans):
        if goal <= span or index == len(spans) - 1:
            part = min(1.0, goal / span) if span > 0 else 0.0
            a, b = points[index], points[index + 1]
            return ((a[0] + (b[0] - a[0]) * part, a[1] + (b[1] - a[1]) * part),
                    math.degrees(math.atan2(b[0] - a[0], -(b[1] - a[1]))))
        goal -= span
    return points[-1], 0.0


def stalk(rand, start, heading, length, wander=10.0, steps=8, pull=0.0):
    """Returns the points of a twig that starts at a point and wanders along a heading (degrees from up)."""
    points = [start]
    angle = heading
    for _ in range(steps):
        angle += rand.uniform(-wander, wander) + pull
        last = points[-1]
        step = length / steps
        points.append((last[0] + math.sin(math.radians(angle)) * step, last[1] - math.cos(math.radians(angle)) * step))
    return points


def frame(rand, twigs, spread=(35.0, 62.0), droop=0.0, subs=2, reach=(0.3, 0.42)):
    """Returns the twigs of a bough: the main one, those that leave it to both sides, and theirs."""
    main = stalk(rand, (SIZE / 2, SIZE - 12), rand.uniform(-4, 4), SIZE * 0.74, 6)
    side, small = [], []
    for index in range(twigs):
        share = 0.14 + 0.82 * index / twigs + rand.uniform(-0.03, 0.03)
        origin, heading = along(main, min(share, 0.97))
        way = 1 if index % 2 == 0 else -1
        length = SIZE * rand.uniform(*reach) * (1.0 - 0.45 * share)
        points = stalk(rand, origin, heading + way * rand.uniform(*spread), length, 9, 6, way * droop)
        side.append(points)
        for sub in range(subs):
            origin, heading = along(points, 0.3 + 0.5 * (sub + rand.uniform(0.2, 0.8)) / subs)
            turn = (1 if (sub + index) % 2 == 0 else -1) * rand.uniform(30, 55)
            small.append(stalk(rand, origin, heading + turn, length * rand.uniform(0.3, 0.45), 10, 4, way * droop))
    return main, side, small


def bough(cache, folder, name, atlas, seed, leaf=(64, 92), gap=34, twigs=10, spread=(35, 62), fan=58, droop=0.0,
          tints=((1.0, 1.0, 1.0),), keep=None, base='bottom', twig_color=(74, 60, 46), layers=3, twig_width=8.0, ends=3,
          narrow=1.0):
    """Composes a bough: a main twig with side twigs that carry leaves on both sides and a few at each end."""
    leaves = pieces(cache, atlas, base)
    if keep is not None:
        leaves = [leaves[index] for index in keep]
    if narrow != 1.0:
        leaves = [(piece.resize((max(2, int(piece.width * narrow)), piece.height), Image.LANCZOS), stem * narrow)
                  for piece, stem in leaves]
    canvas = Canvas(seed=seed)
    rand = canvas.rand
    main, side, small = frame(rand, twigs, spread, droop)
    for layer in range(layers):
        shade = 0.6 + 0.4 * layer / max(1, layers - 1)
        if layer == layers - 1:
            canvas.twig(main, twig_width, twig_color)
            for points in side:
                canvas.twig(points, twig_width * 0.5, twig_color)
            for points in small:
                canvas.twig(points, twig_width * 0.3, twig_color)
        for points in [main] + side + small:
            span = sum(math.dist(points[index], points[index + 1]) for index in range(len(points) - 1))
            count = max(2, int(span / gap))
            for index in range(count):
                share = (index + 0.6 + rand.uniform(-0.25, 0.25)) / count
                if points is main and share < 0.3:
                    continue
                spot, heading = along(points, min(share, 1.0))
                way = 1 if (index + layer) % 2 == 0 else -1
                piece, stem = rand.choice(leaves)
                tone = rand.choice(tints)
                canvas.lay(piece, stem, spot, heading + way * rand.uniform(fan * 0.6, fan * 1.25) + droop * 4, rand.uniform(*leaf),
                           shade * rand.uniform(0.86, 1.08), tuple(int(255 * value) for value in tone), rand.random() < 0.5)
            spot, heading = along(points, 1.0)
            for index in range(ends):
                piece, stem = rand.choice(leaves)
                tone = rand.choice(tints)
                canvas.lay(piece, stem, spot, heading + (index - (ends - 1) / 2.0) * 40 + rand.uniform(-12, 12), rand.uniform(*leaf),
                           shade * rand.uniform(0.9, 1.1), tuple(int(255 * value) for value in tone), rand.random() < 0.5)
    canvas.save(folder, name)


def blossom(rand, size):
    """Draws one cherry blossom seen from the front, a little turned."""
    over = 4
    side = size * over
    image = Image.new('RGBA', (side, side), (0, 0, 0, 0))
    turn = rand.uniform(0, 72)
    pale = rand.uniform(0.0, 1.0)
    petal_color = (int(250 - 12 * pale), int(214 + 22 * pale), int(226 + 14 * pale))
    for index in range(5):
        petal = Image.new('RGBA', (side, side), (0, 0, 0, 0))
        draw = ImageDraw.Draw(petal)
        width, height = side * 0.34, side * 0.46
        draw.ellipse((side / 2 - width / 2, side * 0.04, side / 2 + width / 2, side * 0.04 + height), fill=petal_color + (255,))
        draw.polygon(((side / 2 - width * 0.1, side * 0.02), (side / 2, side * 0.085), (side / 2 + width * 0.1, side * 0.02)),
                     fill=(0, 0, 0, 0))
        draw.line((side / 2, side * 0.14, side / 2, side * 0.46), fill=(238, 180, 200, 255), width=max(1, over // 2))
        image.alpha_composite(petal.rotate(turn + index * 72 + rand.uniform(-5, 5), resample=Image.BICUBIC))
    draw = ImageDraw.Draw(image)
    core = side * 0.1
    draw.ellipse((side / 2 - core, side / 2 - core, side / 2 + core, side / 2 + core), fill=(214, 96, 132, 255))
    for index in range(9):
        angle = math.radians(index * 40 + rand.uniform(-10, 10))
        reach = side * rand.uniform(0.1, 0.17)
        x, y = side / 2 + math.cos(angle) * reach, side / 2 + math.sin(angle) * reach
        draw.line((side / 2, side / 2, x, y), fill=(236, 150, 170, 255), width=max(1, over // 3))
        dot = side * 0.014
        draw.ellipse((x - dot, y - dot, x + dot, y + dot), fill=(246, 214, 120, 255))
    squash = rand.uniform(0.62, 1.0)
    image = image.resize((size, max(2, int(size * squash))), Image.LANCZOS)
    return image


def blossoms(cache, folder, name, seed):
    """Composes a cherry bough in bloom, with a few young leaves."""
    canvas = Canvas(seed=seed)
    rand = canvas.rand
    young = pieces(cache, 'LeafSet014')
    main, side, small = frame(rand, 10, (38.0, 66.0), 0.0, 3, (0.3, 0.44))
    dark = (52, 40, 38)
    canvas.twig(main, 9.0, dark)
    for points in side:
        canvas.twig(points, 4.5, dark)
    for points in small:
        canvas.twig(points, 2.5, dark)
    for layer in range(3):
        for points in [main] + side + small:
            span = sum(math.dist(points[index], points[index + 1]) for index in range(len(points) - 1))
            count = max(2, int(span / 36))
            for index in range(count):
                share = (index + 0.7 + rand.uniform(-0.3, 0.3)) / count
                if points is main and share < 0.25:
                    continue
                spot, heading = along(points, min(share, 1.0))
                if layer == 0 and rand.random() < 0.25:
                    piece, stem = rand.choice(young)
                    canvas.lay(piece, stem, spot, heading + rand.choice((-1, 1)) * rand.uniform(30, 70), rand.uniform(30, 48),
                               rand.uniform(0.75, 0.95), (224, 190, 150), rand.random() < 0.5)
                for _ in range(rand.randint(1, 3)):
                    size = rand.randint(27, 38)
                    flower = blossom(rand, size)
                    shade = (0.74 + 0.13 * layer) * rand.uniform(0.94, 1.04)
                    body = ImageEnhance.Brightness(flower.convert('RGB')).enhance(shade).convert('RGBA')
                    body.putalpha(flower.getchannel('A'))
                    offset = (spot[0] + rand.uniform(-20, 20) - size / 2, spot[1] + rand.uniform(-20, 20) - size / 2)
                    left, top = int(offset[0]), int(offset[1])
                    source = (max(0, -left), max(0, -top), min(body.width, SIZE - left), min(body.height, SIZE - top))
                    if source[2] > source[0] and source[3] > source[1]:
                        canvas.image.alpha_composite(body, (max(0, left), max(0, top)), source)
    canvas.save(folder, name)


def needles(cache, folder, name, seed):
    """Composes a cedar bough: flat sprays that hang off its twigs to both sides."""
    sprays = pieces(cache, 'LeafSet019', 'right')
    canvas = Canvas(seed=seed)
    rand = canvas.rand
    main, side, small = frame(rand, 9, (34.0, 58.0), 2.0, 0, (0.3, 0.46))
    brown = (86, 62, 44)
    for layer in range(2):
        shade = 0.68 if layer == 0 else 1.0
        if layer == 1:
            canvas.twig(main, 10.0, brown)
            for points in side:
                canvas.twig(points, 4.5, brown)
        for points in [main] + side:
            span = sum(math.dist(points[index], points[index + 1]) for index in range(len(points) - 1))
            count = max(2, int(span / 58))
            for index in range(count + 1):
                share = min(1.0, (index + 0.5 + rand.uniform(-0.2, 0.2)) / count)
                if points is main and share < 0.22:
                    continue
                spot, heading = along(points, share)
                way = 1 if (index + layer) % 2 == 0 else -1
                piece, stem = rand.choice(sprays)
                turn = 0.0 if index == count else way * rand.uniform(24, 50)
                canvas.lay(piece, stem, spot, heading + turn, SIZE * rand.uniform(0.2, 0.3), shade * rand.uniform(0.88, 1.06), None,
                           rand.random() < 0.5)
    canvas.save(folder, name)


def bamboo(cache, folder, name, seed):
    """Composes a bamboo twig: thin and jointed, with fans of narrow leaves at its joints and its ends."""
    leaves = [(piece.resize((max(2, int(piece.width * 0.7)), piece.height), Image.LANCZOS), stem * 0.7)
              for piece, stem in pieces(cache, 'LeafSet013')]
    canvas = Canvas(seed=seed)
    rand = canvas.rand
    main, side, small = frame(rand, 9, (40.0, 62.0), 3.0, 1, (0.28, 0.42))
    green = (96, 112, 52)
    canvas.twig(main, 5.0, green)
    for points in side:
        canvas.twig(points, 3.0, green)
    for points in small:
        canvas.twig(points, 2.0, green)
    for layer in range(2):
        shade = 0.7 if layer == 0 else 1.0
        for points in side + small + [main]:
            for share in ((0.45, 0.75, 1.0) if points is not main else (0.7, 0.86, 1.0)):
                spot, heading = along(points, share)
                fan = rand.randint(3, 5)
                for index in range(fan):
                    piece, stem = rand.choice(leaves)
                    angle = heading + (index - (fan - 1) / 2.0) * rand.uniform(24, 34) + rand.uniform(-8, 8)
                    canvas.lay(piece, stem, spot, angle, rand.uniform(96, 140), shade * rand.uniform(0.85, 1.05),
                               (150, 205, 150), rand.random() < 0.5)
    canvas.save(folder, name)


def grass(cache, folder, name, seed):
    """Composes two tufts of grass side by side, dark at the root."""
    blades = pieces(cache, 'Foliage001')
    canvas = Canvas(SIZE, SIZE // 2, seed)
    rand = canvas.rand
    half = SIZE // 2
    for tuft in range(2):
        middle = half * tuft + half / 2
        order = sorted(range(34), key=lambda _: rand.random())
        for index in order:
            piece, stem = rand.choice(blades)
            lean = rand.gauss(0, 17)
            height = half * rand.uniform(0.5, 0.98) * (1.0 - min(0.45, abs(lean) / 90.0))
            canvas.lay(piece, stem, (middle + rand.uniform(-half * 0.2, half * 0.2), half - 2), lean, height,
                       rand.uniform(1.1, 1.5), (rand.randint(215, 255), 255, rand.randint(200, 240)), rand.random() < 0.5)
    fade = Image.linear_gradient('L').resize((SIZE, half))
    dark = fade.point(lambda v: 255 - int(max(0, v - 170) * 0.9))
    body = ImageChops.multiply(canvas.image.convert('RGB'), Image.merge('RGB', (dark, dark, dark)))
    # Grass under an overcast sky is dull, and the scans were lit by the sun.
    body = ImageEnhance.Color(body).enhance(0.68).convert('RGBA')
    body.putalpha(canvas.image.getchannel('A'))
    canvas.image = body
    canvas.save(folder, name)


def main():
    cache, folder = sys.argv[1], sys.argv[2]
    wanted = sys.argv[3:]
    jobs = {
        'LeavesOak': lambda: bough(cache, folder, 'LeavesOak', 'LeafSet016', 11),
        'LeavesMaple': lambda: bough(cache, folder, 'LeavesMaple', 'LeafSet027', 12, leaf=(104, 148), gap=52, twigs=8, spread=(40, 70),
                                     fan=50, droop=2.5, twig_color=(58, 44, 40), twig_width=6.0, layers=2, ends=2),
        'LeavesCedar': lambda: needles(cache, folder, 'LeavesCedar', 13),
        'LeavesBamboo': lambda: bamboo(cache, folder, 'LeavesBamboo', 14),
        'Blossom': lambda: blossoms(cache, folder, 'Blossom', 15),
        'Grass': lambda: grass(cache, folder, 'Grass', 16),
    }
    for name, job in jobs.items():
        if not wanted or name in wanted:
            job()


main()
