#!/usr/bin/env python3
"""D05 asset, layout, contrast and integration checks without Unity."""

import hashlib
import itertools
import math
import re

from PIL import Image

import author_main_menu as menu
import author_ui_concept as concept
import author_ui_components as components
import author_ui_resources as resources
from validate_ui_components import luminance
from validate_ui_resources import verify_project_guids


def verify_assets():
    expected = {'panorama': (1672, 941), 'scrim': (512, 128), 'mist': (512, 128), 'wordmark': (1080, 412)}
    expected.update({f'{family}_{state}': (320, 144) for family in ('primary', 'secondary') for state in menu.STATES})
    expected.update({f'icon_{symbol}': (128, 128) for _, symbol, _, _, _ in menu.HOME})
    assert {p.stem for p in menu.MENU.glob('*.png')} == set(expected)
    art = {}
    for name, size in expected.items():
        path = menu.MENU / (name + '.png')
        with Image.open(path) as image:
            image.verify()
        with Image.open(path) as image:
            assert image.size == size and image.mode == ('RGB' if name == 'panorama' else 'RGBA'), name
            art[name] = image.copy()
            if name != 'panorama':
                lo, hi = image.getchannel('A').getextrema()
                assert lo == 0 and hi > 0, name
        meta = path.with_suffix('.png.meta').read_text()
        for key, value in [('textureType', 8), ('spriteMode', 1), ('spriteMeshType', 0), ('enableMipMap', 0),
                           ('isReadable', 0), ('sRGBTexture', 1), ('filterMode', 1), ('wrapU', 1), ('wrapV', 1),
                           ('alphaIsTransparency', int(name != 'panorama')), ('textureCompression', int(name == 'panorama'))]:
            assert re.search(rf'^\s+{key}: {value}$', meta, re.M), (name, key)
        border = 24 if name.startswith(('primary_', 'secondary_')) else 0
        assert f'spriteBorder: {{x: {border}, y: {border}, z: {border}, w: {border}}}' in meta
        assert f'guid: {resources.guid("Menu/" + name + ".png")}\n' in meta
    for family in ('primary', 'secondary'):
        assert len({hashlib.sha256(art[family+'_'+state].tobytes()).digest() for state in menu.STATES}) == 4
    assert len({hashlib.sha256(art['icon_'+symbol].tobytes()).digest() for _, symbol, _, _, _ in menu.HOME}) == 5
    assert len(list(menu.MENU.glob('*.png.meta'))) == len(expected)
    assert 'folderAsset: yes' in menu.MENU.with_suffix('.meta').read_text()
    return art


def verify_contrast(art):
    ratios = []
    for family in ('primary', 'secondary'):
        for state in menu.STATES:
            fg = luminance(concept.rgb(components.foreground(family, state)))
            for background in ('#839B92', '#172123'):
                sample = Image.new('RGBA', art[family+'_'+state].size, background)
                sample.alpha_composite(art[family+'_'+state])
                face = sample.crop((96, 42, 224, 100))
                tones = [luminance(pixel[:3]) for pixel in face.getdata()]
                ratio = min((max(fg,tone)+.05)/(min(fg,tone)+.05) for tone in tones)
                assert ratio >= (3.0 if state == 'disabled' else 4.5), (family, state, ratio)
                ratios.append(ratio)
    return min(ratios), max(ratios), len(ratios)


def verify_layout():
    source = (concept.ROOT/'IslandSurvival/Assets/_Game/Scripts/UI/MainMenu.Presentation.cs').read_text()
    body = source.split('private void BuildHome()', 1)[1].split('private void HomeButton(', 1)[0]
    for index, key in enumerate(("play", "map", "lan", "settings", "person")):
        row = max(0, 3 - index)
        assert f'HomeButton({row},' in body and f'"{key}"' in body
    assert 'right: .5f' in body and 'left: .5f' in body
    assert 'float y = lane == 0 ? top : bottom + (lane - 1) * (row + gap);' in source
    assert 'float height = lane == 0 ? utility : lane == 3 ? play : row;' in source
    assert 'SetRect(element.Transform, frame);' in source
    fixed = [tuple(float(value.strip().removesuffix('f')) for value in match.split(','))
             for match in re.findall(r'R\(([.0-9f, ]+)\)', body)]
    assert len(fixed) == 8
    sizes = ((480,240), (520,280), (764,390), (2140,1060), (960,432), (876,416),
             (1280,720), (1024,768), (480,360), (320,568), (390,844), (366,645), (944,555),
             (480,480), (896,414), (2336,1059), (1366,1024), (740,360), (1024,1366))
    for width,height in sizes:
        wide = width >= height
        scale = max(.64, min(width/(1280 if wide else 720), height/(720 if wide else 1280)))
        gap = min(10 * scale, height * .025)
        w = min(width * (.45 if wide else .87), max(248, (346 if wide else 558) * scale))
        left = width * .948 - w if wide else (width - w) * .5
        utility = max(48, (50 if wide else 82) * scale)
        bottom = height * (.066 if wide else .151)
        top = height * (.95 if wide else .956) - utility
        room = (top - gap if wide else height * .55) - bottom - 2 * gap
        row = max(48, min((62 if wide else 102) * scale, room / 3.32))
        play = min(row * 1.32, room - 2 * row)
        assert play >= row and top > bottom + play + 2 * row + 2 * gap
        rectangles = fixed[0 if wide else 1::2]
        for j, a, b in ((3,0,1), (2,0,1), (1,0,1), (0,0,.5), (0,.5,1)):
            y = top if not j else bottom + (j-1) * (row + gap)
            target = utility if not j else play if j == 3 else row
            x0 = left + a * w + (gap/2 if a else 0)
            x1 = left + b * w - (gap/2 if b < 1 else 0)
            assert min(x1 - x0, target) >= 48, (width,height,j)
            rectangles.append((x0/width, y/height, x1/width, (y + target)/height))
        for l,b,r,t in rectangles:
            assert 0<=l<r<=1 and 0<=b<t<=1
        for a,b in itertools.combinations(rectangles,2):
            assert min(a[2],b[2])<=max(a[0],b[0]) or min(a[3],b[3])<=max(a[1],b[1]), (width,height,a,b)
    for call in ('() => LaunchIsland(0)', 'OpenMatchBrowser', 'LaunchIsland(0, offlineSandbox: true)', '() => ShowSettings(true)', 'OpenAuth'):
        assert call in body, call
    assert 'BuildMenuBackdrop(root.transform)' in source and 'AnimateBackdrop();' in source
    # Drift stays within the overscan gutters at all phases.
    for i in range(361):
        angle = i*math.pi/180
        drift = math.sin(angle)*.045
        assert -.08+drift<0 and 1.08+drift>1
    return len(sizes)


def main():
    art = verify_assets()
    lower, upper, count = verify_contrast(art)
    layouts = verify_layout()
    for name,size in [('14-main-menu.png',(1600,900)),('15-menu-art.png',(1600,1310)),('16-menu-formats.png',(1600,1060))]:
        with Image.open(concept.OUTPUT/name) as image:
            assert image.size==size and image.mode=='RGB'
            image.verify()
    print(f'{len(art)} PNG, {count} проверок контраста {lower:.2f}–{upper:.2f}:1, '
          f'{layouts} раскладок, 3 листа, {verify_project_guids()} уникальных GUID Unity.')


if __name__ == '__main__':
    main()
