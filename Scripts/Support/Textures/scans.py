# Supports Scripts/MakeAssets.cs and is not run directly. Downloads CC0 scanned models (glTF with
# its buffers and textures, and the picture of the holes in its leaves if it has one) from Poly
# Haven into a cache, one after the other.
# Usage: python3 -I scans.py <cache folder> <resolution such as 2k> <id> [id ...]
import json
import os
import sys
import urllib.request

AGENT = {'User-Agent': 'asset-fetch/1.0'}


def get(url, path):
    """Downloads a file unless the cache already has it."""
    if os.path.exists(path) and os.path.getsize(path) > 0:
        return path
    os.makedirs(os.path.dirname(path), exist_ok=True)
    request = urllib.request.Request(url, headers=AGENT)
    with urllib.request.urlopen(request, timeout=300) as response:
        data = response.read()
    with open(path + '.part', 'wb') as file:
        file.write(data)
    os.replace(path + '.part', path)
    return path


def fetch(cache, res, name):
    """Fetches one model and returns the path of its glTF file."""
    folder = os.path.join(cache, name)
    index = get('https://api.polyhaven.com/files/' + name, os.path.join(folder, 'files.json'))
    with open(index, encoding='utf8') as file:
        files = json.load(file)
    entry = files['gltf'][res]['gltf']
    main = get(entry['url'], os.path.join(folder, name + '.gltf'))
    total = entry['size']
    for relative, part in entry.get('include', {}).items():
        if '..' in relative or relative.startswith('/'):
            raise ValueError('unsafe path ' + relative)
        get(part['url'], os.path.join(folder, relative))
        total += part['size']
    holes = files.get('Alpha', {}).get(res, {}).get('png')
    if holes is not None:
        get(holes['url'], os.path.join(folder, 'textures', '%s_alpha_%s.png' % (name, res)))
        total += holes['size']
    print('%s: %.1f MB' % (name, total / 1e6))
    return main


def main():
    cache, res = sys.argv[1], sys.argv[2]
    for name in sys.argv[3:]:
        fetch(cache, res, name)


main()
