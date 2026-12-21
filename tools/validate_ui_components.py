#!/usr/bin/env python3
"""Validate the D03 atlas, component state artwork and contact sheets without Unity."""

import argparse
import re
from pathlib import Path

from PIL import Image

import author_ui_components as components
import author_ui_resources as resources
import author_ui_concept as concept
from validate_ui_resources import verify_project_guids


def luminance(rgb):
    def linear(channel):
        value = channel / 255
        return value / 12.92 if value <= .04045 else ((value + .055) / 1.055) ** 2.4
    return sum(weight * linear(value) for weight, value in zip((.2126, .7152, .0722), rgb))


def validate_contrast():
    ratios = []
    for family in ('primary', 'secondary', 'tab', 'field', 'slot', 'card', 'action'):
        folder = 'Controls' if family == 'action' else 'Surfaces'
        for state in resources.STATES:
            sprite = components.load(f'{folder}/{family}_{state}')
            fg = luminance(concept.rgb(components.foreground(family, state)))
            # Measure the central text area against the light and dark scene tones.
            for background in ('#7A918C', '#182122'):
                composite = Image.new('RGBA', sprite.size, background)
                composite.alpha_composite(sprite)
                w, h = sprite.size
                area = composite.crop((round(w*.3), round(h*.3), round(w*.7), round(h*.7)))
                bg = [luminance(pixel[:3]) for pixel in area.getdata()]
                ratio = min((max(fg, value)+.05)/(min(fg, value)+.05) for value in bg)
                assert ratio >= (3.0 if state == 'disabled' else 4.5), (family, state, background, ratio)
                ratios.append(ratio)
    return len(ratios), min(ratios), max(ratios)


def validate_atlas(root):
    path = root / 'cooldown_atlas.png'
    with Image.open(path) as image:
        image.verify()
    with Image.open(path) as image:
        atlas = image.copy()
    size = components.COLUMNS * components.CELL
    assert atlas.mode == 'RGBA' and atlas.size == (size, size)
    frames = list(components.cooldown_frames())
    assert len(frames) == components.STEPS + 1 == components.COLUMNS**2
    counts = []
    for i, expected in enumerate(frames):
        x = i % components.COLUMNS * components.CELL
        y = i // components.COLUMNS * components.CELL
        cell = atlas.crop((x,y,x+components.CELL,y+components.CELL))
        p = components.PADDING
        actual = cell.crop((p,p,p+components.FRAME,p+components.FRAME))
        assert actual.tobytes() == expected.tobytes(), i
        assert all(cell.getpixel((u,v))[3] == 0 for u,v in [(0,0),(0,p),(p,0),(components.CELL-1,p),(p,components.CELL-1)])
        # All exterior pixels are transparent, preventing sampling adjacent frames.
        alpha = cell.getchannel('A')
        alpha.paste(0, (p,p,p+components.FRAME,p+components.FRAME))
        assert alpha.getbbox() is None, i
        counts.append(sum(r > g+15 and g > b+20 and a > 100 for r,g,b,a in actual.getdata()))
    assert counts[0] == 0 and all(a < b for a,b in zip(counts,counts[1:])), counts
    meta = path.with_suffix('.png.meta').read_text(encoding='utf-8')
    for name,value in [('textureType',8),('spriteMode',1),('spriteMeshType',0),('enableMipMap',0),
                       ('sRGBTexture',1),('isReadable',0),('filterMode',1),('wrapU',1),('wrapV',1),
                       ('nPOTScale',0),('alphaIsTransparency',1),('textureCompression',0)]:
        assert re.search(rf'^\s+{name}: {value}$',meta,re.M), name
    assert all(int(limit) >= size for limit in re.findall(r'maxTextureSize: (\d+)',meta))
    assert f'guid: {resources.guid(root.name+"/cooldown_atlas.png")}\n' in meta
    # Runtime frame indexing must correspond to the baked atlas dimensions.
    source = (concept.ROOT / 'IslandSurvival/Assets/_Game/Scripts/UI/IslandArt.cs').read_text()
    for name,value in [('CooldownSteps',components.STEPS),('CooldownColumns',components.COLUMNS),
                       ('CooldownCell',components.CELL),('CooldownPadding',components.PADDING)]:
        assert re.search(rf'const int {name} = {value};',source), name
    return len(frames), path.stat().st_size


def validate_previews(root):
    for name,size in [('11-ui-component-library.png',(1600,1250)),('12-ui-compact-components.png',(1600,900))]:
        with Image.open(root/name) as image:
            assert image.mode == 'RGB' and image.size == size, name
            image.verify()


def main():
    parser=argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--assets',type=Path,default=components.COMPONENTS)
    parser.add_argument('--previews',type=Path,default=concept.OUTPUT)
    args=parser.parse_args()
    frames,size=validate_atlas(args.assets)
    pairs,minimum,maximum=validate_contrast()
    validate_previews(args.previews)
    guids=verify_project_guids()
    print(f'{frames} кадров атласа, {size} байт; {pairs} проверок контраста: {minimum:.2f}–{maximum:.2f}:1; '
          f'2 PNG-превью; {guids} уникальных GUID Unity.')


if __name__ == '__main__':
    main()
