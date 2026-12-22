#!/usr/bin/env python3
"""D13: independent import, Safe Area geometry and preview checks."""

import math
import re
import tempfile
from pathlib import Path

from PIL import Image

import author_mobile_ui as mobile
import author_ui_resources as resources
from validate_ui_resources import verify_project_guids


def imports():
    groups = {'compressed': 0, 'retained': 0}
    for path in sorted(mobile.ROOT.rglob('*.png')):
        text, settings, (w, h), mode = mobile.texture_info(path)
        blocks = mobile.MOBILE_BLOCK.findall(text)
        assert blocks == (['Android', 'iPhone'] if settings else []), path
        assert ''.join(match.group() for match in mobile.MOBILE_BLOCK.finditer(text)) == settings, path
        for key, value in (('isReadable', 0), ('enableMipMap', 0), ('nPOTScale', 0), ('filterMode', 1), ('wrapU', 1), ('wrapV', 1)):
            assert re.search(rf'^\s+{key}: {value}$', text, re.M), (path, key)
        assert all(int(limit) >= max(w, h) for limit in re.findall(r'maxTextureSize: (\d+)', text)), path
        if mode == 'RGBA':
            assert 'alphaUsage: 1' in text and 'alphaIsTransparency: 1' in text, path
            # The editor/desktop and the uncompressed mobile UI retain precision.
            assert 'textureCompression: 0\n    overridden: 0' in text, path
        if settings:
            assert w % 4 == h % 4 == 0
            assert 'textureFormat: 45' in settings if mode == 'RGB' else 'textureFormat: 47' in settings
            assert 'textureFormat: 50' in settings if mode == 'RGB' else 'textureFormat: 48' in settings
            assert settings.count('compressionQuality: 100') == settings.count('allowsAlphaSplitting: 0') == 2
        groups['compressed' if settings else 'retained'] += 1
    for name in ('Menu/wordmark.png', 'Art/Brand/logo_ru.png', 'Hud/hud_reticle.png', 'Components/cooldown_atlas.png',
                 'Components/feedback_sheen.png', 'Items/stone_axe.png', 'SystemUI/track.png', 'Menu/mist.png'):
        assert not mobile.texture_info(mobile.ROOT / name)[1], name
    assert mobile.optimize_imports(mobile.ROOT) == 0, 'Повторный запуск меняет метаданные'
    # Recreate sidecars from the shared exporter, which is used by D02–D12.
    count = 0
    with tempfile.TemporaryDirectory() as tmp:
        root = Path(tmp)
        for path in sorted(mobile.ROOT.rglob('*.png')):
            if path.parent.name == 'Items':
                continue
            text = path.with_suffix('.png.meta').read_text()
            relative = path.relative_to(mobile.ROOT)
            asset_root = root / 'Art' if relative.parts[0] == 'Art' else root
            dest = root / relative
            dest.parent.mkdir(parents=True, exist_ok=True)
            border = tuple(map(int, re.search(r'spriteBorder: \{x: (\d+), y: (\d+), z: (\d+), w: (\d+)\}', text).groups()))
            with Image.open(path) as image:
                resources.texture_meta(dest, asset_root, image, border)
            assert dest.with_suffix('.png.meta').read_text() == text, path
            count += 1
    return groups, count


def resolve(reported, width, height):
    x, y, w, h = reported
    if not all(map(math.isfinite, reported)) or min(w, h) <= 0:
        return 0, 0, width, height
    left, bottom = max(0, x), max(0, y)
    right, top = min(width, x + w), min(height, y + h)
    return (left, bottom, right - left, top - bottom) if left < right and bottom < top else (0, 0, width, height)


def gui(area, height):
    x, y, w, h = area
    return x, height - y - h, w, h


def contains(outer, inner):
    x, y, w, h = inner
    a, b, aw, ah = outer
    return min(w, h) > 0 and x >= a - 1e-5 and y >= b - 1e-5 and x + w <= a + aw + 1e-5 and y + h <= b + ah + 1e-5


def overlap(a, b):
    return min(a[0]+a[2], b[0]+b[2]) > max(a[0], b[0])+1e-5 and min(a[1]+a[3], b[1]+b[3]) > max(a[1], b[1])+1e-5


def geometry():
    cases = [(size, gui(safe, size[1])) for _, size, safe, _, _ in mobile.DEVICES]
    cases += [((2400, 1080), (90, 38, 2280, 1000)), ((2400, 1080), (30, 38, 2280, 1000))]
    cases += [((1280, 720), rect) for rect in ((-20,-8,1310,740),(0,0,0,720),(0,0,1280,0),
              (1300,0,25,50),(float('nan'),0,100,100),(40,20,2000,1000))]
    checks = 0
    for (width, height), reported in cases:
        safe = resolve(reported, width, height)
        assert contains((0, 0, width, height), safe)
        s = gui(safe, height)
        assert gui(s, height) == safe
        x, y, w, h = s
        unit, gap = min(h, w*.75), min(h, w*.75)*.012
        scale = min(w/1280, h/720)
        assert scale*1280 <= w+1e-5 and scale*720 <= h+1e-5
        checks += 3
        for mirror in (False, True):
            envelope = min(min(w,h)*.115, min(w*.14,h*.18))*1.4+unit*.014
            home = x+w-unit*.23 if mirror else x+unit*.23
            zone = (home-envelope,y+h-2*envelope-unit*.018,2*envelope,2*envelope)
            reserve = unit*(2*.12*1.4+.014+.025)
            left = x+(reserve if mirror else unit*.23+envelope)+gap
            right = x+w-(unit*.23+envelope if mirror else reserve)-gap
            row_w = min(right-left, unit*.79)
            cell = (row_w-5*gap)/6
            row = (min(max(x+(w-row_w)/2,left),right-row_w),y+h-gap-cell,row_w,cell)
            assert contains(s, row)
            for factor in (.75, .8, 1, 1.25, 1.4):
                button = unit*.12*factor
                outer = x+unit*.025 if mirror else x+w-unit*.025-button
                inner = outer+(button+unit*.014 if mirror else -button-unit*.014)
                bottom = y+h-unit*.025-button
                rects = (zone,(outer,bottom,button,button),(inner,bottom,button,button),
                         (outer,bottom-button-unit*.014,button,button))
                for rect in rects:
                    assert contains(s,rect) and not overlap(row,rect), (s,row,rect)
                    checks += 2
                for i, rect in enumerate(rects):
                    for prev in rects[:i]:
                        assert not overlap(rect,prev)
                        checks += 1
        # All map-marker anchors, including corners, stay within the graphic.
        mx,my,mw,mh = x+w/2-h*.25,y+h*.25,h*.5,h*.5
        for px in (mx,mx+mw/2,mx+mw):
            for py in (my,my+mh/2,my+mh):
                lw,lh = min(180,mw*.48),min(24,mh*.12)
                lx = px+7 if px+7+lw <= mx+mw else px-7-lw
                label = (min(max(lx,mx),mx+mw-lw),min(max(py-lh*.5,my),my+mh-lh),lw,lh)
                assert contains((mx,my,mw,mh),label)
                checks += 1
    assert resolve((-10,5,200,125),160,100)==(0,5,160,95)
    return len(cases), checks


def main():
    groups, count = imports()
    cases, checks = geometry()
    for name, size in (('41-mobile-safe-area.png',(1600,2170)),('42-mobile-textures.png',(1600,1110))):
        with Image.open(mobile.concept.OUTPUT / name) as image:
            assert image.mode == 'RGB' and image.size == size
            image.verify()
    print(groups, f'{count} воспроизведённых метаданных, {cases} Safe Area, {checks} проверок геометрии, {verify_project_guids()} GUID')
    print(mobile.budget(mobile.ROOT))


if __name__ == '__main__':
    main()
