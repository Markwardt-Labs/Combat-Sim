# Supports Scripts/MakeAssets.cs and is not run directly. Sets the Godot import settings of the
# texture sets (after Godot has written their .import files once): compressed in video memory with
# mipmaps, normal maps marked as such, and nothing left for the editor to detect later. Models that
# carry foliage keep every card at any distance, since simplifying them tears holes into crowns.
# Usage: python3 -I imports.py <texture or model folder>
import os
import re
import sys


def patch(path):
    with open(path, encoding='utf8') as file:
        text = file.read()
    name = os.path.basename(path)
    if name.endswith('.glb.import'):
        solid = name.startswith(('Rock', 'Stump', 'Cliff')) or os.path.basename(os.path.dirname(path)) != 'Nature'
        values = {} if solid else {'meshes/generate_lods': 'false'}
    else:
        values = textures(name)
    changed = text
    for key, value in values.items():
        changed = re.sub(r'(?m)^%s=.*$' % re.escape(key), '%s=%s' % (key, value), changed)
    if changed != text:
        with open(path, 'w', encoding='utf8') as file:
            file.write(changed)
        return 1
    return 0


def textures(name):
    return {
        'compress/mode': '2',
        'compress/high_quality': 'true' if '_Color.' in name else 'false',
        'compress/normal_map': '1' if '_Normal.' in name else '2',
        'mipmaps/generate': 'true',
        'roughness/mode': '1',
        'detect_3d/compress_to': '0',
    }


count = 0
for folder, _, files in os.walk(sys.argv[1]):
    for file in files:
        if file.endswith('.import'):
            count += patch(os.path.join(folder, file))
print('changed', count, 'import files')
