# Supports Scripts/MakeAssets.cs and is not run directly. Downloads the CC0 texture sets listed in
# a manifest from Poly Haven and ambientCG into a cache and writes each one as Color, Normal
# (OpenGL), ORM (ambient occlusion, roughness, metallic) and, where asked for, Height.
# Usage: python3 -I fetch.py <manifest.json> <cache folder> <output folder> [name ...]
import io
import json
import os
import sys
import urllib.request
import zipfile

from PIL import Image, ImageOps, ImageStat

AGENT = {'User-Agent': 'Mozilla/5.0 (asset pipeline)'}


def get(url, path):
    if os.path.exists(path) and os.path.getsize(path) > 0:
        return path
    os.makedirs(os.path.dirname(path), exist_ok=True)
    request = urllib.request.Request(url, headers=AGENT)
    with urllib.request.urlopen(request, timeout=120) as response:
        data = response.read()
    with open(path + '.part', 'wb') as file:
        file.write(data)
    os.replace(path + '.part', path)
    return path


def polyhaven(entry, cache):
    folder = os.path.join(cache, entry['name'])
    index = get('https://api.polyhaven.com/files/' + entry['id'], os.path.join(folder, 'files.json'))
    with open(index, encoding='utf8') as file:
        files = json.load(file)
    res = '%dk' % entry['res']
    maps = {}
    for key, names in (('color', ('Diffuse', 'diff', 'Color', 'col')), ('normal', ('nor_gl',)), ('arm', ('arm',)),
                       ('rough', ('Rough', 'rough')), ('ao', ('AO', 'ao')), ('height', ('Displacement', 'disp'))):
        for name in names:
            if name in files and res in files[name] and 'jpg' in files[name][res]:
                maps[key] = get(files[name][res]['jpg']['url'], os.path.join(folder, key + '.jpg'))
                break
    return maps


def ambientcg(entry, cache):
    folder = os.path.join(cache, entry['name'])
    tag = '%s_%dK-JPG' % (entry['id'], entry['res'])
    archive = get('https://ambientcg.com/get?file=' + tag + '.zip', os.path.join(folder, 'set.zip'))
    maps = {}
    with zipfile.ZipFile(archive) as bundle:
        for key, suffix in (('color', 'Color'), ('normal', 'NormalGL'), ('rough', 'Roughness'), ('metal', 'Metalness'),
                            ('ao', 'AmbientOcclusion'), ('height', 'Displacement'), ('opacity', 'Opacity')):
            member = '%s_%s.jpg' % (tag, suffix)
            if member in bundle.namelist():
                path = os.path.join(folder, key + '.jpg')
                if not os.path.exists(path):
                    with open(path, 'wb') as file:
                        file.write(bundle.read(member))
                maps[key] = path
    return maps


def gray(path, size, fallback):
    if path is None:
        return Image.new('L', (size, size), fallback)
    return Image.open(path).convert('L').resize((size, size), Image.LANCZOS)


def turned(entry, image, is_normal=False):
    """Turns the picture of a set marked as turned by a quarter, for wood whose grain must run along V. Normals turn with it."""
    if not entry.get('turned'):
        return image
    image = image.transpose(Image.ROTATE_90)
    if is_normal:
        red, green, blue = image.split()
        image = Image.merge('RGB', (ImageOps.invert(green), red, blue))
    return image


def convert(entry, maps, out):
    size = 1024 * entry['res']
    name = entry['name']
    folder = os.path.join(out, name)
    os.makedirs(folder, exist_ok=True)
    color = Image.open(maps['color']).convert('RGB').resize((size, size), Image.LANCZOS)
    if entry.get('neutral'):
        # A cloth that is tinted by its material keeps only its weave: no hue, and a fixed mean.
        luma = ImageOps.grayscale(color)
        mean = max(ImageStat.Stat(luma).mean[0], 1.0)
        luma = luma.point(lambda value: min(255, int(value * 190.0 / mean)))
        color = Image.merge('RGB', (luma, luma, luma))
    turned(entry, color).save(os.path.join(folder, name + '_Color.jpg'), quality=86)
    normal = Image.open(maps['normal']).convert('RGB').resize((size, size), Image.LANCZOS)
    turned(entry, normal, True).save(os.path.join(folder, name + '_Normal.jpg'), quality=88, subsampling=0)
    if 'arm' in maps:
        orm = Image.open(maps['arm']).convert('RGB').resize((size, size), Image.LANCZOS)
    else:
        orm = Image.merge('RGB', (gray(maps.get('ao'), size, 255), gray(maps.get('rough'), size, 128),
                                  gray(maps.get('metal'), size, 0)))
    turned(entry, orm).save(os.path.join(folder, name + '_ORM.jpg'), quality=84)
    if entry.get('height') and 'height' in maps:
        turned(entry, gray(maps['height'], size // 2, 128)).save(os.path.join(folder, name + '_Height.jpg'), quality=85)
    if 'opacity' in maps:
        turned(entry, gray(maps['opacity'], size, 255)).save(os.path.join(folder, name + '_Opacity.jpg'), quality=92)


def main():
    manifest, cache, out = sys.argv[1:4]
    only = set(sys.argv[4:])
    with open(manifest, encoding='utf8') as file:
        entries = json.load(file)
    lines = ['# Texture sets', '', 'All sets are CC0. Made by `Scripts/MakeAssets.cs` from these sources:', '']
    for entry in entries:
        page = ('https://polyhaven.com/a/' if entry['src'] == 'ph' else 'https://ambientcg.com/a/') + entry['id']
        lines.append('- `%s`: %s' % (entry['name'], page))
        if only and entry['name'] not in only:
            continue
        if not only and os.path.exists(os.path.join(out, entry['name'], entry['name'] + '_ORM.jpg')):
            continue
        try:
            maps = polyhaven(entry, cache) if entry['src'] == 'ph' else ambientcg(entry, cache)
            convert(entry, maps, out)
            print('ok', entry['name'], sorted(maps))
        except Exception as error:
            print('FAILED', entry['name'], error)
    with open(os.path.join(out, 'Sources.md'), 'w', encoding='utf8') as file:
        file.write('\n'.join(lines) + '\n')


main()
