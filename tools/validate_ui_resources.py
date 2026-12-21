#!/usr/bin/env python3
"""Check D02 graphics and Unity import metadata without requiring the Unity Editor."""

import argparse
import hashlib
import re
from pathlib import Path

from PIL import Image

from author_ui_resources import ART, GLYPHS, PREVIEWS, STATES, guid


def expected_assets():
    assets = {f'Icons/{name}': ((128, 128), (0, 0, 0, 0))
              for group in GLYPHS.values() for name in group}
    for state in STATES:
        for control, size in [('action', 256), ('joystick_track', 256), ('joystick_knob', 128)]:
            assets[f'Controls/{control}_{state}'] = ((size, size), (0, 0, 0, 0))
        for surface in ('primary', 'secondary', 'tab', 'field', 'slot', 'card'):
            assets[f'Surfaces/{surface}_{state}'] = ((128, 128) if surface == 'slot' else (192, 112), (24,)*4)
    for surface in ('panel', 'notice', 'error', 'success'):
        assets[f'Surfaces/{surface}'] = ((192, 112), (24,)*4)
    for name in ('track', 'amber', 'health', 'hunger', 'thirst', 'energy', 'error'):
        assets[f'Progress/{name}'] = ((160, 32), (16, 0, 16, 0))
    assets.update({
        'Controls/crosshair': ((64, 64), (0,)*4),
        'Controls/cooldown_track': ((256, 256), (0,)*4),
        'Controls/cooldown_fill': ((256, 256), (0,)*4),
        'Surfaces/divider': ((192, 12), (10, 0, 10, 0)),
        'Surfaces/backdrop': ((512, 512), (0,)*4),
        'Brand/emblem': ((256, 256), (0,)*4),
        'Brand/logo_ru': ((1024, 400), (0,)*4),
        'Brand/menu_coast': ((1600, 900), (0,)*4),
    })
    return assets


def verify(root, previews):
    expected = expected_assets()
    paths = {p.relative_to(root).with_suffix('').as_posix(): p for p in root.rglob('*.png')}
    assert paths.keys() == expected.keys(), f'Missing: {expected.keys()-paths.keys()}; extra: {paths.keys()-expected.keys()}'
    digests = {}
    png_bytes = 0
    rgba_bytes = 0
    for name, path in paths.items():
        size, border = expected[name]
        with Image.open(path) as image:
            image.verify()
        with Image.open(path) as image:
            image.load()
            assert image.size == size, (name, image.size, size)
            opaque = name in ('Brand/menu_coast', 'Surfaces/backdrop')
            assert image.mode == ('RGB' if opaque else 'RGBA'), name
            if not opaque:
                alpha = image.getchannel('A')
                assert alpha.getextrema()[0] == 0 and alpha.getextrema()[1] >= 100, name
                x0, y0, x1, y1 = alpha.getbbox()
                assert x0 < x1 and y0 < y1, name
                if name.startswith('Icons/'):
                    assert 0 < x0 < x1 < size[0] and 0 < y0 < y1 < size[1], name
                    # Every reduced glyph must retain a visible opaque silhouette.
                    small = alpha.resize((32, 32), getattr(Image, "Resampling", Image).LANCZOS)
                    assert sum(a > 127 for a in small.getdata()) >= 20, name
                    assert all(min(pixel[:3]) >= 245 for pixel in image.getdata() if pixel[3] >= 128), name
            digests[name] = hashlib.sha256(image.tobytes()).hexdigest()
            rgba_bytes += size[0]*size[1]*4
        png_bytes += path.stat().st_size
        meta = path.with_suffix('.png.meta').read_text(encoding='utf-8')
        assert re.search(rf'^guid: {guid(name+".png")}$', meta, re.M), name
        for key, value in [('textureType', 8), ('spriteMode', 1), ('spriteMeshType', 0),
                           ('enableMipMap', 0), ('sRGBTexture', 1), ('isReadable', 0), ('filterMode', 1),
                           ('wrapU', 1), ('wrapV', 1), ('nPOTScale', 0), ('alphaIsTransparency', int(not opaque))]:
            assert re.search(rf'^\s+{key}: {value}$', meta, re.M), (name, key)
        left, bottom, right, top = border
        assert f'spriteBorder: {{x: {left}, y: {bottom}, z: {right}, w: {top}}}' in meta, name
        assert left+right < size[0] and top+bottom < size[1], name
        assert all(int(limit) >= max(size) for limit in re.findall(r'maxTextureSize: (\d+)', meta)), name
        assert f'textureCompression: {int(opaque)}' in meta, name
    # Four unique raster states per family, plus independent glyphs and progress fills.
    for family in ('Controls/action', 'Controls/joystick_track', 'Controls/joystick_knob',
                   'Surfaces/primary', 'Surfaces/secondary', 'Surfaces/tab', 'Surfaces/field',
                   'Surfaces/slot', 'Surfaces/card'):
        assert len({digests[f'{family}_{state}'] for state in STATES}) == 4, family
    for group in ('Icons/', 'Progress/'):
        hashes = [value for name, value in digests.items() if name.startswith(group)]
        assert len(hashes) == len(set(hashes)), group
    # Check all folder metadata and ensure there are no orphan PNG metadata files.
    folders = [root, *[path for path in root.iterdir() if path.is_dir()]]
    for folder in folders:
        meta = folder.with_name(folder.name+'.meta').read_text(encoding='utf-8')
        assert f'guid: {guid(folder.relative_to(root).as_posix())}\n' in meta, folder
        assert 'folderAsset: yes' in meta, folder
    assert len(list(root.rglob('*.png.meta'))) == len(paths)
    previews_expected = {'07-ui-icons.png': (1600, 1220), '08-ui-controls.png': (1600, 1170),
                         '09-ui-surfaces.png': (1600, 1140), '10-ui-brand-progress.png': (1600, 1330)}
    for name, size in previews_expected.items():
        with Image.open(previews/name) as image:
            assert image.mode == 'RGB' and image.size == size, name
            image.verify()
    return len(paths), len(folders), png_bytes, rgba_bytes, len(previews_expected)


def verify_project_guids():
    project = ART.parents[3]
    seen = {}
    for path in project.rglob('*.meta'):
        match = re.search(r'^guid: ([0-9a-f]{32})$', path.read_text(encoding='utf-8'), re.M)
        if match:
            value = match.group(1)
            assert value not in seen, (path, seen.get(value))
            seen[value] = path
    return len(seen)


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--assets', type=Path, default=ART)
    parser.add_argument('--previews', type=Path, default=PREVIEWS)
    args = parser.parse_args()
    assets, folders, png_bytes, rgba_bytes, previews = verify(args.assets, args.previews)
    print(f'{assets} PNG, {folders} folder metadata, {previews} previews; {png_bytes} PNG bytes, '
          f'{rgba_bytes} theoretical RGBA32 bytes (all assets, no mipmaps)')
    if args.assets == ART:
        print(f'{verify_project_guids()} unique Unity asset GUIDs')


if __name__ == '__main__':
    main()
