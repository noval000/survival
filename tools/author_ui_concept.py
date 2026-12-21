#!/usr/bin/env python3
"""Render the D01 art direction and screen studies using Pillow and repository art."""

import argparse
import math
import random
from functools import lru_cache
from pathlib import Path

from PIL import Image, ImageChops, ImageDraw, ImageFilter, ImageFont
RESAMPLE = getattr(Image, "Resampling", Image)

ROOT = Path(__file__).resolve().parents[1]
ART = ROOT / 'IslandSurvival/Assets/_Game/Resources/IslandUI'
OUTPUT = ROOT / 'docs/design/previews'
W, H = 1600, 900
# sRGB design tokens, straight alpha for surfaces before compositing.
INK = '#11191A'
PANEL = '#202B2C'
SURFACE = '#303C3D'
EDGE = '#667370'
TEXT = '#F2EDE1'
MUTED = '#B7C2BB'
AMBER = '#E5B574'
AMBER_DARK = '#986438'
HEALTH = '#E29884'
HUNGER = '#D8AB68'
THIRST = '#82B5C4'
ENERGY = '#B1C58C'
DISABLED = '#9AA7A0'


def rgb(color):
    return tuple(bytes.fromhex(color.lstrip('#')))


@lru_cache(maxsize=64)
def font(size, bold=False):
    name = 'DejaVuSans-Bold.ttf' if bold else 'DejaVuSans.ttf'
    return ImageFont.truetype(str(ART / 'Fonts' / name), size)


def label(im, xy, value, size=24, color=TEXT, bold=False, anchor='lt'):
    ImageDraw.Draw(im).text(xy, value, font=font(size, bold), fill=color, anchor=anchor,
                            spacing=8)


def line(im, points, color=EDGE, width=1):
    ImageDraw.Draw(im).line(points, fill=color, width=width, joint='curve')


def grad(size, top, bottom, opacity=255):
    strip = Image.new('RGBA', (1, size[1]))
    a, b = rgb(top), rgb(bottom)
    strip.putdata([tuple(round(x + (y - x) * t / max(1, size[1] - 1))
                         for x, y in zip(a, b)) + (opacity,) for t in range(size[1])])
    return strip.resize(size)


@lru_cache(maxsize=24)
def grain(size, seed=39):
    """Deterministic fine grain and larger irregular patches."""
    rng = random.Random(seed)
    layers = []
    for scale, weight in [(3, .12), (16, .22), (64, .28), (256, .38)]:
        sw, sh = min(size[0], scale * 2), min(size[1], scale)
        n = Image.new('L', (sw, sh))
        n.putdata([rng.randrange(256) for _ in range(sw * sh)])
        n = n.resize(size, RESAMPLE.BICUBIC)
        layers.append(n.point(lambda v: round(v * weight)))
    result = layers[0]
    for n in layers[1:]:
        result = ImageChops.add(result, n)
    return result


def texture(im, strength=12, seed=39):
    noise = grain(im.size, seed).point(lambda v: max(0, min(255, round(128 + (v - 128) * strength / 128))))
    result = ImageChops.add(im.convert('RGB'), Image.merge('RGB', (noise, noise, noise)), offset=-128)
    result.putalpha(im.getchannel('A'))
    return result


def rounded_mask(size, radius):
    mask = Image.new('L', size)
    ImageDraw.Draw(mask).rounded_rectangle((0, 0, size[0] - 1, size[1] - 1), radius, fill=255)
    return mask


def glass(im, rect, radius=14, top=SURFACE, bottom=INK, opacity=233, edge=EDGE, shadow=True):
    """Layered patinated metal, thin bevel and low soft contact shadow."""
    x, y, w, h = rect
    mask = rounded_mask((w, h), radius)
    if shadow:
        shadow_mask = Image.new('L', (w + 28, h + 28))
        shadow_mask.paste(mask.point(lambda v: v * 3 // 5), (14, 14))
        shadow_layer = Image.new('RGBA', shadow_mask.size, (3, 8, 8, 255))
        shadow_layer.putalpha(shadow_mask.filter(ImageFilter.GaussianBlur(8)))
        im.alpha_composite(shadow_layer, (x - 14, y - 9))
    plate = texture(grad((w, h), top, bottom, opacity), 8)
    plate.putalpha(mask.point(lambda v: v * opacity // 255))
    d = ImageDraw.Draw(plate)
    d.rounded_rectangle((0, 0, w - 1, h - 1), radius, outline=edge, width=1)
    if w >= 30 and h >= 24:
        hi = Image.new('RGBA', plate.size)
        hd = ImageDraw.Draw(hi)
        hd.rounded_rectangle((2, 2, w - 3, h - 3), max(1, radius - 2), outline=(236, 240, 222, 23), width=1)
        hd.line((radius + 4, 1, min(w - radius - 5, radius + w // 3), 1), fill=rgb(edge) + (220,), width=1)
        plate.alpha_composite(hi)
    im.alpha_composite(plate, (x, y))


def icon(name, size, color=TEXT):
    """Original hand-drawn glyph geometry in a 64-unit grid, supersampled."""
    s = 4
    im = Image.new('RGBA', (64 * s, 64 * s))
    d = ImageDraw.Draw(im)
    def path(points, width=3):
        d.line([(round(x * s), round(y * s)) for x, y in points], fill=color,
               width=round(width * s), joint='curve')
    def poly(points):
        d.polygon([(round(x * s), round(y * s)) for x, y in points], fill=color)
    def ellipse(box, width=3, filled=False):
        d.ellipse(tuple(round(v * s) for v in box), outline=color, width=round(width * s),
                  fill=color if filled else None)
    if name == 'heart':
        path([(32, 54), (12, 33), (9, 23), (13, 14), (22, 12), (32, 20), (42, 12),
              (51, 14), (55, 23), (52, 33), (32, 54)], 4)
        path([(13, 31), (23, 31), (28, 25), (34, 39), (40, 31), (51, 31)], 3)
    elif name == 'food':
        path([(16, 8), (16, 30), (23, 36), (30, 30), (30, 8)], 3.5)
        path([(23, 8), (23, 55)], 3.5)
        path([(45, 55), (45, 8), (39, 13), (35, 29), (45, 31)], 3.5)
    elif name == 'water':
        path([(32, 7), (15, 30), (13, 40), (18, 49), (25, 54), (39, 54), (47, 49),
              (51, 40), (48, 30), (32, 7)], 3.5)
        path([(23, 32), (21, 40), (25, 46), (31, 47)], 3)
    elif name == 'energy':
        poly([(36, 5), (13, 36), (29, 36), (25, 59), (51, 26), (35, 26)])
    elif name == 'bag':
        path([(14, 54), (10, 48), (10, 24), (15, 15), (49, 15), (54, 24), (54, 48),
              (50, 54), (14, 54)], 3.5)
        path([(24, 15), (24, 9), (40, 9), (40, 15)], 3)
        path([(18, 34), (46, 34), (46, 47), (18, 47), (18, 34)], 3)
        path([(18, 22), (46, 22)], 3)
    elif name == 'hammer':
        poly([(29, 26), (36, 30), (18, 56), (11, 51)])
        path([(17, 15), (26, 6), (50, 22), (42, 33), (17, 15)], 4)
        path([(29, 9), (37, 5), (54, 16), (50, 22)], 3)
    elif name == 'build':
        path([(7, 29), (32, 9), (57, 29)], 4)
        path([(13, 26), (13, 54), (50, 54), (50, 26)], 3.5)
        path([(26, 54), (26, 36), (39, 36), (39, 54)], 3)
    elif name == 'shield':
        path([(32, 8), (51, 15), (49, 37), (42, 48), (32, 56), (22, 48), (15, 37), (13, 15), (32, 8)], 3.5)
        path([(22, 31), (29, 38), (43, 23)], 3.5)
    elif name == 'map':
        path([(7, 15), (23, 9), (41, 15), (57, 9), (57, 49), (41, 55), (23, 49), (7, 55), (7, 15)], 3)
        path([(23, 9), (23, 49)], 3)
        path([(41, 15), (41, 55)], 3)
    elif name == 'pause':
        poly([(19, 13), (27, 13), (27, 51), (19, 51)])
        poly([(37, 13), (45, 13), (45, 51), (37, 51)])
    elif name == 'attack':
        # Closed fist, thumb tucked across the palm.
        path([(15, 50), (13, 34), (9, 27), (10, 19), (17, 16), (21, 20), (22, 11),
              (29, 9), (32, 15), (35, 9), (42, 11), (44, 17), (48, 14), (54, 19),
              (54, 38), (45, 49), (45, 55), (17, 55), (15, 50)], 3.5)
        path([(21, 20), (21, 31), (31, 36), (40, 29), (47, 30)], 3.5)
        path([(32, 15), (32, 27)], 3)
        path([(44, 17), (44, 27)], 3)
    elif name == 'jump':
        path([(12, 29), (32, 10), (52, 29)], 5)
        path([(32, 10), (32, 44)], 5)
        path([(15, 54), (49, 54)], 3)
    elif name == 'run':
        ellipse((34, 5, 47, 18), filled=True)
        path([(30, 22), (39, 27), (49, 26)], 5)
        path([(30, 22), (22, 33), (37, 39), (32, 55)], 5)
        path([(23, 33), (13, 44), (5, 44)], 5)
        path([(30, 22), (17, 21), (11, 31)], 4)
    elif name == 'lock':
        path([(20, 28), (20, 16), (24, 10), (40, 10), (44, 16), (44, 28)], 3.5)
        path([(14, 28), (50, 28), (50, 55), (14, 55), (14, 28)], 3.5)
        ellipse((29, 35, 35, 41), filled=True)
        path([(32, 40), (32, 47)], 3)
    elif name == 'arrow':
        path([(25, 16), (42, 32), (25, 48)], 4)
    elif name == 'close':
        path([(17, 17), (47, 47)], 4)
        path([(17, 47), (47, 17)], 4)
    elif name == 'person':
        ellipse((23, 7, 41, 25), 3.5)
        path([(12, 55), (12, 41), (19, 32), (45, 32), (52, 41), (52, 55), (12, 55)], 3.5)
    elif name == 'settings':
        for yy, xx in [(14, 22), (32, 42), (50, 26)]:
            path([(8, yy), (56, yy)], 3)
            poly([(xx - 4, yy - 7), (xx + 4, yy - 7), (xx + 4, yy + 7), (xx - 4, yy + 7)])
    elif name == 'network':
        ellipse((9, 9, 55, 55), 3)
        path([(9, 32), (55, 32)], 3)
        path([(32, 9), (22, 20), (20, 32), (22, 44), (32, 55)], 3)
        path([(32, 9), (42, 20), (44, 32), (42, 44), (32, 55)], 3)
    elif name == 'hand':
        path([(21, 53), (12, 35), (15, 30), (23, 36), (23, 10), (29, 8), (33, 12),
              (33, 29), (38, 21), (43, 24), (43, 31), (49, 25), (55, 30), (53, 43), (46, 53), (21, 53)], 3)
    else:
        raise ValueError(f'Unknown glyph: {name}')
    return im.resize((size, size), RESAMPLE.LANCZOS)


def glyph(im, center, name, size=36, color=TEXT):
    im.alpha_composite(icon(name, size, color), (round(center[0] - size / 2), round(center[1] - size / 2)))


def circle_button(im, center, diameter, name, state='normal'):
    """Circular control art study with outer lip, inner etched ring and state color."""
    scale = 2
    sz = diameter * scale
    face = Image.new('RGBA', (sz, sz))
    p = lambda n: round(n * sz)
    bounds = lambda n: (p(n), p(n), sz - p(n) - 1, sz - p(n) - 1)
    mask = Image.new('L', face.size)
    ImageDraw.Draw(mask).ellipse(bounds(.035), fill=255)
    top, bottom, edge, fg = {
        'normal': ('#485956', '#172223', '#93A29A', TEXT),
        'pressed': (AMBER_DARK, '#4D3422', AMBER, TEXT),
        'active': ('#665A41', '#26302A', AMBER, AMBER),
        'disabled': ('#37403E', '#212B2A', '#5E6B66', DISABLED),
    }[state]
    dark = Image.new('RGBA', face.size, (4, 10, 9, 0))
    dark.putalpha(mask.filter(ImageFilter.GaussianBlur(p(.035))).point(lambda v: v * 2 // 3))
    face.alpha_composite(dark, (0, p(.02)))
    disc = texture(grad(face.size, top, bottom), 17)
    disc.putalpha(mask.point(lambda v: v * (170 if state == 'disabled' else 223) // 255))
    face.alpha_composite(disc)
    d = ImageDraw.Draw(face)
    d.ellipse(bounds(.035), outline=edge, width=max(2, p(.012)))
    d.arc(bounds(.075), 200, 340, fill=rgb(TEXT) + (140,), width=p(.009))
    d.arc(bounds(.075), 20, 160, fill='#111918', width=p(.016))
    d.ellipse(bounds(.105), outline='#67726A' if state == 'normal' else edge, width=max(1, p(.006)))
    for a in range(0, 360, 90):
        theta = math.radians(a)
        d.line([(sz / 2 + sz * r * math.cos(theta), sz / 2 + sz * r * math.sin(theta)) for r in (.445, .475)],
               fill=edge, width=p(.010))
    if state == 'active':
        d.arc(bounds(.022), 230, 310, fill=AMBER, width=p(.028))
    if state == 'disabled':
        glyph(face, (sz * .76, sz * .74), 'lock', p(.20), DISABLED)
    glyph(face, (sz / 2, sz / 2), name, p(.47), fg)
    face = face.resize((diameter, diameter), RESAMPLE.LANCZOS)
    im.alpha_composite(face, (round(center[0] - diameter / 2), round(center[1] - diameter / 2)))


def button(im, rect, title, symbol=None, primary=False, state='normal', size=25):
    x, y, w, h = rect
    if primary:
        top, bottom, edge, fg = '#E7BA79', '#B58046', '#F3D297', '#1B211D'
    else:
        top, bottom, edge, fg = SURFACE, INK, '#78857C', TEXT
    if state == 'pressed':
        top, bottom, edge, fg = '#805A34', '#523820', AMBER, TEXT
    elif state == 'active':
        top, bottom, edge, fg = '#4B4634', PANEL, AMBER, AMBER
    elif state == 'disabled':
        top, bottom, edge, fg = '#303B39', '#222C2A', '#55635F', DISABLED
    glass(im, rect, 9, top, bottom, 247 if primary else 229, edge)
    if symbol:
        glyph(im, (x + 38, y + h / 2), symbol, min(34, h - 20), fg)
        label(im, (x + 68, y + h / 2), title, size, fg, True, 'lm')
        if w > 320:
            glyph(im, (x + w - 30, y + h / 2), 'arrow', 23, fg)
    else:
        label(im, (x + w / 2, y + h / 2), title, size, fg, True, 'mm')


def progress(im, rect, fraction, color=AMBER):
    x, y, w, h = rect
    d = ImageDraw.Draw(im)
    d.rounded_rectangle((x, y, x + w, y + h), h // 2, fill='#101819', outline='#58635E')
    end = round(x + 2 + (w - 4) * max(0, min(1, fraction)))
    if end > x + 2:
        d.rounded_rectangle((x + 2, y + 2, end, y + h - 2), max(1, h // 2 - 2), fill=color)
        if end > x + 9:
            d.line((x + 5, y + 3, end - 3, y + 3), fill='#E3D8BD')


def item(im, name, center, size):
    with Image.open(ART / 'Items' / (name + '.png')) as source:
        pic = source.convert('RGBA')
        box = pic.getbbox()
        if box:
            pic = pic.crop(box)
        ratio = size / max(pic.size)
        pic = pic.resize(tuple(max(1, round(n * ratio)) for n in pic.size), RESAMPLE.LANCZOS)
        im.alpha_composite(pic, (round(center[0] - pic.width / 2), round(center[1] - pic.height / 2)))


def slot(im, rect, name=None, count=None, fraction=None, selected=False, locked=False, index=None, pressed=False):
    x, y, w, h = rect
    glass(im, rect, 7, '#735433' if pressed else '#454637' if selected else '#303A39', '#1A2423', 238,
          AMBER if selected or pressed else '#576861', False)
    d = ImageDraw.Draw(im)
    if selected:
        d.rounded_rectangle((x + 1, y + 1, x + w - 2, y + h - 2), 7, outline=AMBER, width=2)
        line(im, [(x + 12, y + 2), (x + w - 12, y + 2)], AMBER, 2)
    if name:
        item(im, name, (x + w / 2, y + h / 2 - 5), round(min(w, h) * .68))
    elif locked:
        glyph(im, (x + w / 2, y + h / 2 - 4), 'lock', round(min(w, h) * .38), '#84918A')
    else:
        # Small etched corners establish an empty slot without cluttering the grid.
        for dx, dy, sx, sy in [(9, 9, 1, 1), (w - 10, 9, -1, 1), (9, h - 10, 1, -1), (w - 10, h - 10, -1, -1)]:
            line(im, [(x + dx, y + dy + 7 * sy), (x + dx, y + dy), (x + dx + 7 * sx, y + dy)], '#61716A')
    if count is not None:
        label(im, (x + w - 9, y + h - 10), str(count), 19, TEXT, True, 'rb')
    if fraction is not None:
        progress(im, (x + 8, y + h - 10, w - 16, 6), fraction, ENERGY)
    if index is not None:
        label(im, (x + 7, y + 7), str(index), 15, AMBER if selected else MUTED)


def wordmark(im, x, y, scale=1):
    """Custom condensed Cyrillic livery and coastline seal."""
    def coords(points):
        return [(x + round(a * scale), y + round(b * scale)) for a, b in points]
    line(im, coords([(0, 32), (19, 10), (32, 24), (48, 2), (79, 32)]), AMBER, max(2, round(3 * scale)))
    line(im, coords([(3, 43), (20, 38), (39, 43), (57, 38), (76, 43)]), AMBER, max(2, round(2 * scale)))
    line(im, coords([(91, 23), (151, 23)]), AMBER, max(1, round(2 * scale)))
    label(im, (x + round(165 * scale), y + round(23 * scale)), 'ОСТРОВ 39', max(12, round(19 * scale)), AMBER, True, 'lm')
    for j, (word, size, width) in enumerate([('ВЫЖИВАНИЕ', 83, 570), ('НА ОСТРОВЕ', 83, 570)]):
        f = font(round(size * scale), True)
        bb = f.getbbox(word)
        layer = Image.new('RGBA', (bb[2] - bb[0], bb[3] - bb[1]))
        ImageDraw.Draw(layer).text((-bb[0], -bb[1]), word, font=f, fill=TEXT)
        layer = layer.resize((round(width * scale), round(layer.height * 1.15)), RESAMPLE.LANCZOS)
        # Irregular fine patina in the lettering, bounded by the glyph alpha.
        layer = texture(layer, 9, seed=81)
        im.alpha_composite(layer, (x, y + round((65 + j * 77) * scale)))


def coast(width=W, height=H):
    """Atmospheric coastal illustration for the concept comps, with terrain and surf."""
    rng = random.Random(391)
    # Design at fixed dimensions; wider HUD crops leave additional room for safe zones.
    im = grad((W, H), '#708A8C', '#DDC2A0')
    clouds = grain((W, 460), 99)
    mist = Image.new('RGBA', clouds.size, (226, 214, 188, 0))
    mist.putalpha(clouds.point(lambda v: max(0, min(65, (v - 110) * 2))))
    im.alpha_composite(mist, (0, 0))
    # Diffuse late afternoon light.
    sun = Image.new('RGBA', (W, H))
    ImageDraw.Draw(sun).ellipse((1050, 90, 1360, 395), fill=(249, 216, 154, 95))
    im.alpha_composite(sun.filter(ImageFilter.GaussianBlur(85)))
    horizon = 402
    sea = texture(grad((W, H - horizon), '#748B87', '#25484C'), 55, 23)
    im.alpha_composite(sea, (0, horizon))
    d = ImageDraw.Draw(im)
    for _ in range(2100):
        y = rng.randrange(horizon, H)
        depth = (y - horizon) / (H - horizon)
        xx = rng.randrange(W)
        length = rng.randrange(3, max(4, round(14 + 52 * depth)))
        col = rng.choice(['#6F918D', '#658984', '#507779', '#486C71', '#7F9B94'])
        d.line((xx, y, xx + length, y + rng.randrange(-1, 2)), fill=col, width=1)
    def ridge(points, shade, light, seed, rough=9):
        arng = random.Random(seed)
        profile = []
        for (x1, y1), (x2, y2) in zip(points, points[1:]):
            steps = max(1, max(abs(x2 - x1), abs(y2 - y1)) // 4)
            for i in range(steps):
                t = i / steps
                profile.append((round(x1 + (x2 - x1) * t), round(y1 + (y2 - y1) * t + arng.uniform(-rough, rough))))
        profile.append(points[-1])
        mask = Image.new('L', (W, H))
        ImageDraw.Draw(mask).polygon(profile, fill=255)
        layer = texture(grad((W, H), light, shade), 35, seed)
        layer.putalpha(mask)
        im.alpha_composite(layer)
        return profile
    ridge([(0, 355), (95, 303), (210, 337), (320, 280), (422, 321), (520, 285), (625, 365),
           (770, 405), (840, 420), (0, 430)], '#637E7C', '#A0AAA1', 17, 4)
    ridge([(690, 415), (810, 372), (905, 280), (1010, 228), (1080, 300), (1130, 274),
           (1230, 332), (1325, 305), (1450, 352), (1600, 310), (1600, 460), (1040, 440), (690, 420)],
          '#405F59', '#84958A', 25, 6)
    ridge([(915, 439), (1000, 384), (1110, 356), (1205, 285), (1260, 297), (1350, 222),
           (1460, 266), (1600, 223), (1600, 495), (1390, 475), (1170, 459), (915, 442)],
          '#304A42', '#617565', 38, 8)
    # Sloping near headland and rocky tidal margin with more pronounced texture.
    shore = [(620, 900), (800, 815), (910, 770), (960, 715), (1070, 680), (1100, 635),
             (1220, 611), (1290, 557), (1390, 535), (1480, 487), (1600, 470), (1600, 900)]
    d = ImageDraw.Draw(im)
    for offset, col, width_px in [(-18, '#A6B4A9', 5), (-10, '#C7C9B6', 3), (-4, '#768F83', 5)]:
        wave = [(x + offset, y + rng.randrange(-4, 5)) for x, y in shore[:-1]]
        d.line(wave, fill=col, width=width_px, joint='curve')
    ridge(shore, '#574E3C', '#B1A18A', 43, 7)
    foreground = [(890, 900), (975, 827), (1055, 787), (1110, 723), (1200, 704),
                  (1280, 630), (1375, 618), (1450, 540), (1600, 521), (1600, 900)]
    ridge(foreground, '#282F24', '#788064', 68, 13)
    d = ImageDraw.Draw(im)
    # Small irregular stone facets add readable shoreline detail.
    for _ in range(390):
        x = rng.randint(820, 1599)
        y = rng.randint(540, 899)
        threshold = 900 - (x - 620) * .43
        if y < threshold + 15 or y > threshold + 110:
            continue
        s = rng.randint(3, 18)
        pts = [(x-s, y), (x-s//2, y-s//2), (x+s//2, y-s), (x+s, y+1), (x+s//2, y+s//2)]
        d.polygon(pts, fill=rng.choice(['#646458', '#77786B', '#414B43', '#959384']))
        d.line(pts[:3], fill='#B1AA93', width=1)
    # Hand-built conifers in perspectival bands. Vary trunks, crown and light edges.
    def tree(x, y, h, color, bright):
        trunk = max(1, h // 35)
        d.line((x, y, x, y - h + 8), fill='#313B31', width=trunk)
        for j in range(10):
            t = j / 10
            yy = y - h + t * h * .88
            span = max(2, h * (.035 + t * .215))
            left = x - span * rng.uniform(.72, 1.18)
            right = x + span * rng.uniform(.72, 1.18)
            d.polygon([(x, yy - h*.09), (left, yy + h*.18), (x-span*.25, yy+h*.13),
                       (x, yy+h*.17), (right, yy+h*.18)], fill=color)
            if j % 3 == 0:
                d.line((x, yy - h*.055, right - span*.12, yy+h*.155), fill=bright, width=1)
            for k in range(3):
                bx = x + rng.uniform(-.78, .78) * span
                by = yy + rng.uniform(.03, .15) * h
                d.line((x, yy, bx, by), fill=rng.choice([color, bright, color]), width=max(1, h // 65))
    trees = []
    for _ in range(630):
        x = rng.randint(990, 1599)
        y = rng.randint(410, 910)
        near = 900 - (x - 890) * .52
        if y > near + 4:
            h = int(rng.uniform(28, 68) * (1 + (y - 520) / 270))
            trees.append((y, x, h, rng.choice(['#293D31', '#34493A', '#3C4B37', '#455541']), '#5E6D53'))
        elif 1040 < x and y < 470 and rng.random() < .4:
            trees.append((y, x, rng.randint(12, 31), '#435D4D', '#687F67'))
    for y, x, h, color, bright in sorted(trees):
        tree(x, y, h, color, bright)
    # Out-of-focus grasses at the immediate cliff edge.
    for _ in range(320):
        x = rng.randrange(780, W)
        y = rng.randrange(830, 920)
        if y < 900 - (x - 800) * .25:
            continue
        h = rng.randrange(10, 57)
        d.line((x, y, x + rng.randrange(-14, 15), y - h), fill=rng.choice(['#536147', '#68714D', '#9B9466', '#344138']), width=rng.randrange(1, 3))
    return texture(im, 12, 7).resize((width, height), RESAMPLE.LANCZOS)


def shade(im, opacity=180, left=False):
    if left:
        width, height = im.size
        mask = Image.new('L', (width, 1))
        mask.putdata([round(opacity * (1 - min(1, x / (width * .80))) ** 1.25) for x in range(width)])
        layer = Image.new('RGBA', im.size, rgb(INK) + (0,))
        layer.putalpha(mask.resize(im.size))
    else:
        layer = Image.new('RGBA', im.size, rgb(INK) + (opacity,))
    im.alpha_composite(layer)


def menu(scene):
    im = scene.copy()
    shade(im, 247, left=True)
    # The brand dominates the composition. The menu remains a single thumb-friendly column.
    wordmark(im, 76, 80, 1.06)
    line(im, [(76, 333), (608, 333)], '#859088')
    label(im, (76, 351), 'Одиночная и локальная игра', 25, MUTED)
    label(im, (76, 385), 'доступны без учётной записи.', 25, MUTED)
    button(im, (76, 455, 510, 86), 'Одиночная игра', 'build', True, size=27)
    button(im, (76, 557, 510, 78), 'Сетевая игра', 'network', size=26)
    button(im, (76, 651, 510, 78), 'Локальная песочница', 'map', size=25)
    button(im, (76, 761, 248, 64), 'Настройки', 'settings', size=22)
    button(im, (338, 761, 248, 64), 'Профиль', 'person', size=22)
    return im


def joystick(im, center, size):
    x, y = center
    s = size * 2
    layer = Image.new('RGBA', (s, s))
    d = ImageDraw.Draw(layer)
    d.ellipse((6, 6, s - 7, s - 7), fill=(18, 30, 30, 105), outline=(197, 211, 199, 160), width=3)
    d.ellipse((22, 22, s - 23, s - 23), outline=(169, 190, 178, 80), width=2)
    for a in range(0, 360, 45):
        theta = math.radians(a)
        d.line([(s / 2 + s * r * math.cos(theta), s / 2 + s * r * math.sin(theta)) for r in (.43, .47)],
               fill=(216, 224, 206, 170), width=3)
    d.ellipse((s*.24, s*.24, s*.76, s*.76), outline=(193, 205, 190, 45), width=2)
    im.alpha_composite(layer.resize((size, size), RESAMPLE.LANCZOS), (x-size//2, y-size//2))
    # Thumb cap with inset face, no glyph.
    cap = Image.new('RGBA', (112, 112))
    cap_mask = Image.new('L', cap.size)
    ImageDraw.Draw(cap_mask).ellipse((4, 4, 107, 107), fill=210)
    cap = texture(grad(cap.size, '#6B7A70', '#263432'), 20)
    cap.putalpha(cap_mask)
    cd = ImageDraw.Draw(cap)
    cd.ellipse((4, 4, 107, 107), outline='#B1BBA8', width=2)
    cd.ellipse((12, 12, 99, 99), outline='#4E6058', width=2)
    im.alpha_composite(cap, (x - 37, y - 78))


def nav(im, x, y, selected=None):
    for i, (name, title) in enumerate([('bag', 'Инвентарь'), ('hammer', 'Крафт'), ('build', 'Строить'),
                                      ('map', 'Карта'), ('pause', 'Пауза')]):
        xx = x + i * 135
        glass(im, (xx, y, 128, 84), 9, '#4D4937' if selected == name else SURFACE, INK, 222,
              AMBER if selected == name else '#697A72', False)
        glyph(im, (xx + 64, y + 26), name, 32, AMBER if selected == name else TEXT)
        label(im, (xx + 64, y + 65), title, 17, AMBER if selected == name else TEXT, False, 'mm')
        if selected == name:
            line(im, [(xx + 20, y + 82), (xx + 108, y + 82)], AMBER, 3)


QUICK = [('stone_axe', None, .76), ('wooden_spear', None, .91), ('wood', 184, None),
         ('stone', 92, None), ('bandage', 3, None), ('drinking_water', 2, None)]


def quickbar(im, x, y, cell=90):
    for i, (name, count, durability) in enumerate(QUICK):
        slot(im, (x + (cell + 8) * i, y, cell, cell), name, count, durability, i == 0, index=i+1)


def hud(scene):
    im = scene.copy()
    shade(im, 16)
    nav(im, 884, 30)
    glass(im, (42, 30, 304, 232), 14, SURFACE, INK, 218)
    for i, (name, title, value, col) in enumerate([
        ('heart', 'Здоровье', 88, HEALTH), ('food', 'Голод', 67, HUNGER),
        ('water', 'Жажда', 54, THIRST), ('energy', 'Выносливость', 93, ENERGY)]):
        yy = 47 + i * 52
        glyph(im, (68, yy + 14), name, 31, col)
        label(im, (93, yy), title, 18)
        label(im, (326, yy), str(value), 18, TEXT, True, 'rt')
        progress(im, (93, yy + 27, 232, 10), value / 100, col)
    glass(im, (1350, 132, 204, 48), 9, SURFACE, INK, 205, '#7C8B80', False)
    label(im, (1452, 156), 'Одиночная игра', 18, MUTED, False, 'mm')
    # An unbroken central view and a narrow high-contrast reticle.
    for color, width in [('#172423', 5), (TEXT, 2)]:
        for a in range(0, 360, 90):
            theta = math.radians(a)
            line(im, [(800 + r * math.cos(theta), 455 + r * math.sin(theta)) for r in (9, 20)], color, width)
    ImageDraw.Draw(im).ellipse((798, 453, 802, 457), fill=TEXT)
    joystick(im, (181, 727), 235)
    circle_button(im, (1451, 715), 148, 'attack')
    circle_button(im, (1451, 535), 115, 'jump')
    circle_button(im, (1275, 788), 108, 'run', 'active')
    label(im, (1451, 802), 'Удар', 19, TEXT, True, 'mt')
    label(im, (1451, 601), 'Прыжок', 18, TEXT, True, 'mt')
    label(im, (1275, 850), 'Бег', 18, AMBER, True, 'mt')
    glass(im, (627, 695, 346, 42), 8, SURFACE, INK, 206, '#748378', False)
    label(im, (800, 716), 'Топор', 20, TEXT, True, 'mm')
    quickbar(im, 510, 755, 90)
    return im


def modal(scene, title, active):
    im = scene.filter(ImageFilter.GaussianBlur(2))
    shade(im, 166)
    glass(im, (40, 35, 1520, 830), 18, '#2F3C3A', '#152020', 246, '#78857A')
    label(im, (77, 66), title, 38, TEXT, True)
    line(im, [(77, 125), (1524, 125)], '#69766C')
    for i, (symbol, text) in enumerate([('bag', 'Инвентарь'), ('hammer', 'Крафт')]):
        button(im, (936 + i * 224, 56, 211, 56), text, symbol, state='active' if symbol == active else 'normal', size=20)
    circle_button(im, (1500, 83), 66, 'close')
    return im


def inventory(scene):
    im = modal(scene, 'Инвентарь', 'bag')
    label(im, (76, 150), 'ЭКИПИРОВКА', 20, MUTED, True)
    label(im, (348, 150), 'ОСНОВНЫЕ ЯЧЕЙКИ', 20, MUTED, True)
    label(im, (1036, 150), '9 / 24', 20, MUTED, True, 'rt')
    for i, name in enumerate(['Голова', 'Лицо', 'Тело', 'Руки', 'Ноги', 'Ступни', 'Рюкзак', 'Аксессуар']):
        x = 76 + i % 2 * 116
        y = 189 + i // 2 * 108
        slot(im, (x, y, 106, 98), locked=True)
        label(im, (x + 53, y + 76), name, 16, MUTED, False, 'mm')
    label(im, (76, 635), 'Ячейки пока', 18, MUTED)
    label(im, (76, 660), 'недоступны', 18, MUTED)
    contents = [('wood', 184), ('stone', 92), ('iron_ore', 27), ('metal', 12), ('charcoal', 16), ('berries', 7),
                ('cooked_berries', 4), ('wooden_storage', 1), ('sleeping_bag', 1)]
    for i in range(24):
        x = 348 + i % 6 * 116
        y = 189 + i // 6 * 108
        data = contents[i] if i < len(contents) else (None, None)
        slot(im, (x, y, 106, 98), *data, selected=i == 0)
    label(im, (348, 635), 'БЫСТРЫЕ СЛОТЫ', 20, MUTED, True)
    quickbar(im, 348, 670, 106)
    glass(im, (1070, 150, 454, 627), 13, SURFACE, INK, 241, '#69796F', False)
    label(im, (1095, 176), 'ПРЕДМЕТ', 18, AMBER, True)
    # Large specimen in a shallow inset well, using the existing item art.
    glass(im, (1095, 215, 403, 230), 10, '#39443E', '#202B29', 255, '#52675D', False)
    item(im, 'wood', (1297, 330), 196)
    label(im, (1095, 469), 'Дерево', 35, TEXT, True)
    label(im, (1095, 523), '184 шт.', 23, AMBER, True)
    label(im, (1095, 570), 'Основной материал для', 23, MUTED)
    label(im, (1095, 601), 'строительства и крафта.', 23, MUTED)
    button(im, (1095, 690, 403, 62), 'Разделить', primary=True, size=25)
    button(im, (348, 791, 334, 57), 'Сортировать', size=22)
    button(im, (696, 791, 340, 57), 'Выбросить', size=22)
    return im


def crafting(scene):
    im = modal(scene, 'Крафт', 'hammer')
    # Six recipe cards correspond to the existing paginated catalog.
    for i, text in enumerate(['Все', 'Инструменты', 'Оружие', 'Станции', 'Хранение', 'Защита']):
        button(im, (76 + i * 160, 145, 151, 54), text, state='active' if i == 0 else 'normal', size=17)
    recipes = [('stone_axe', 'Топор', '10 с', '30 дерева'), ('stone_pickaxe', 'Кирка', '15 с', '20 дерева · 30 камня'),
               ('research_table', 'Исследовательский\nстол', '30 с', '150 дерева · 100 камня'),
               ('weapon_forge', 'Кузница', '60 с', '200 дерева · 300 камня'),
               ('building_hammer', 'Молоток', '10 с', 'Нужно исследование'),
               ('wooden_storage', 'Деревянный ящик', '15 с', 'Нужно исследование')]
    for i, (name, title, seconds, cost) in enumerate(recipes):
        x, y = 76 + i % 3 * 324, 218 + i // 3 * 240
        glass(im, (x, y, 310, 226), 12, '#454638' if i == 0 else SURFACE, INK, 248, AMBER if i == 0 else EDGE, False)
        item(im, name, (x + 155, y + 77), 129)
        title_lines = title.splitlines()
        for j, part in enumerate(title_lines):
            label(im, (x + 16, y + (131 if len(title_lines) > 1 else 151) + j * 26), part, 21, TEXT, True)
        label(im, (x + 16, y + 191), cost, 18, MUTED)
        label(im, (x + 293, y + 15), seconds, 17, AMBER, True, 'rt')
        if i >= 4:
            glyph(im, (x + 24, y + 25), 'lock', 26, MUTED)
    label(im, (76, 716), '‹     1 / 3     ›', 21, MUTED, True)
    glass(im, (76, 754, 958, 94), 11, SURFACE, INK, 247, EDGE, False)
    item(im, 'bandage', (129, 800), 63)
    label(im, (177, 773), 'Бинт · Изготовление', 23, TEXT, True)
    progress(im, (177, 816, 540, 12), .62)
    label(im, (733, 818), '2 с', 19, MUTED, True, 'lm')
    button(im, (812, 771, 205, 58), 'Отменить', size=22)
    glass(im, (1050, 145, 474, 703), 13, SURFACE, INK, 245, '#758277', False)
    glass(im, (1076, 165, 422, 48), 8, '#172121', '#101819', 255, EDGE, False)
    label(im, (1094, 190), 'Поиск рецептов', 19, MUTED, False, 'lm')
    item(im, 'stone_axe', (1287, 306), 185)
    label(im, (1076, 420), 'Топор', 35, TEXT, True)
    label(im, (1076, 473), 'Ручное изготовление · 10 с', 23, MUTED)
    line(im, [(1076, 516), (1498, 516)], EDGE)
    label(im, (1076, 535), 'Требуется', 22, TEXT, True)
    item(im, 'wood', (1109, 601), 51)
    label(im, (1150, 601), 'Дерево', 23, TEXT, False, 'lm')
    label(im, (1498, 601), '184 / 30', 23, ENERGY, True, 'rm')
    line(im, [(1076, 646), (1498, 646)], EDGE)
    button(im, (1076, 663, 68, 61), '−', size=28)
    label(im, (1287, 694), '1 шт.', 23, TEXT, True, 'mm')
    button(im, (1430, 663, 68, 61), '+', size=28)
    button(im, (1076, 755, 422, 72), 'Изготовить', 'hammer', True, size=26)
    return im


def kit(scene):
    im = texture(grad((1600, 1120), '#2D3B38', '#111A1B'), 10)
    label(im, (52, 48), 'Художественная концепция', 44, TEXT, True)
    label(im, (53, 111), 'Графит · латунь · камень · лес', 24, MUTED)
    # Brand within an atmospheric fragment, swatches alongside.
    fragment = scene.resize((760, 428), RESAMPLE.LANCZOS)
    shade(fragment, 237, left=True)
    mask = rounded_mask(fragment.size, 14)
    fragment.putalpha(mask)
    wordmark(fragment, 28, 57, .81)
    im.alpha_composite(fragment, (52, 166))
    label(im, (52, 615), 'Знак и типографика', 24, TEXT, True)
    label(im, (52, 652), 'Заголовок / 38', 38, TEXT, True)
    label(im, (52, 709), 'Кнопка / 25', 25, TEXT, True)
    label(im, (52, 748), 'Описание / 23   •   Количество / 19', 23, MUTED)
    label(im, (852, 166), 'ПАЛИТРА', 20, AMBER, True)
    swatches = [('Графит', INK), ('Панель', PANEL), ('Камень', EDGE), ('Кость', TEXT),
                ('Латунь', AMBER), ('Лес', ENERGY), ('Вода', THIRST), ('Глина', HEALTH)]
    for i, (name, color) in enumerate(swatches):
        x, y = 852 + i % 4 * 174, 205 + i // 4 * 108
        d = ImageDraw.Draw(im)
        d.rounded_rectangle((x, y, x + 158, y + 57), 8, fill=color, outline='#77857D')
        label(im, (x, y + 66), name, 19, TEXT)
        label(im, (x + 158, y + 89), color, 15, MUTED, False, 'rb')
    label(im, (852, 442), 'ФАКТУРА И ФОРМА', 20, AMBER, True)
    glass(im, (852, 480, 323, 114), 14, SURFACE, INK, 230, EDGE)
    label(im, (870, 499), 'Панель', 23, TEXT, True)
    label(im, (870, 542), 'Мелкое зерно, фаска', 18, MUTED)
    button(im, (1192, 480, 357, 72), 'Основное действие', primary=True, size=23)
    button(im, (1192, 566, 357, 60), 'Недоступно', state='disabled', size=22)
    label(im, (852, 654), 'СИМВОЛЫ', 20, AMBER, True)
    for i, (name, col) in enumerate([('heart', HEALTH), ('food', HUNGER), ('water', THIRST), ('energy', ENERGY),
                                    ('bag', TEXT), ('hammer', TEXT), ('build', TEXT), ('shield', TEXT), ('lock', MUTED)]):
        glyph(im, (886 + i * 80, 713), name, 44, col)
    line(im, [(52, 797), (1548, 797)], EDGE)
    label(im, (52, 818), 'КРУГЛЫЕ КНОПКИ / СОСТОЯНИЯ', 20, AMBER, True)
    for i, (state, text, diameter) in enumerate([('normal', 'Обычное', 130), ('pressed', 'Нажатие', 119),
                                                ('active', 'Активное', 130), ('disabled', 'Недоступно', 130)]):
        xx = 127 + i * 190
        circle_button(im, (xx, 931), diameter, 'attack', state)
        label(im, (xx, 1019), text, 19, TEXT, False, 'mt')
    line(im, [(810, 828), (810, 1074)], EDGE)
    label(im, (852, 818), 'ЭСКИЗ ДВИЖЕНИЯ ПРИ НАЖАТИИ', 20, AMBER, True)
    for i, (diam, state, ms) in enumerate([(102, 'normal', '0 мс'), (98, 'pressed', '45 мс'),
                                          (94, 'pressed', '90 мс'), (102, 'normal', '210 мс')]):
        xx = 916 + i * 176
        circle_button(im, (xx, 933), diam, 'jump', state)
        label(im, (xx, 1002), ms, 19, MUTED, False, 'mt')
        if i < 3:
            glyph(im, (xx + 88, 933), 'arrow', 23, MUTED)
    label(im, (852, 1059), 'Масштаб 1 → 0,92 → 1, мягкий возврат.', 20, MUTED)
    label(im, (52, 1066), 'Эскизы D01 · визуальная система', 19, MUTED)
    return im


def component_states(_scene):
    """Contact sheet of rectangular controls, inputs, slots and feedback studies."""
    im = texture(grad((1600, 1000), '#303D39', '#152020'), 9)
    label(im, (52, 48), 'Компоненты и обратная связь', 40, TEXT, True)
    label(im, (52, 107), 'Эскизы состояний элементов', 23, MUTED)
    headings = ['Обычное', 'Нажатие / фокус', 'Активное / выбор', 'Недоступное']
    states = ['normal', 'pressed', 'active', 'disabled']
    columns = [240, 570, 900, 1230]
    for x, title in zip(columns, headings):
        label(im, (x + 150, 178), title, 22, MUTED, True, 'mm')
    for y, title in [(227, 'Кнопка'), (354, 'Вкладка'), (481, 'Поле'), (613, 'Ячейка')]:
        label(im, (52, y + 34), title, 23, TEXT, True, 'lm')
        line(im, [(52, y - 15), (1548, y - 15)], '#57665F')
    for i, (x, state) in enumerate(zip(columns, states)):
        inset = 4 if state == 'pressed' else 0
        button(im, (x + inset, 227 + inset, 300 - 2*inset, 78 - 2*inset), 'Изготовить',
               primary=True, state=state, size=25)
        button(im, (x + inset, 354 + inset, 300 - 2*inset, 64 - 2*inset), 'Инвентарь', 'bag',
               state=state, size=23)
        filled = i in (1, 2)
        glass(im, (x, 481, 300, 75), 9, '#1F2929', INK, 250, AMBER if i == 1 else EDGE, False)
        label(im, (x + 16, 496), 'Логин', 17, AMBER if i == 1 else MUTED)
        label(im, (x + 16, 529), 'Выживший' if filled else '3–40 символов', 21,
              TEXT if filled else DISABLED, False, 'lm')
        if i == 1:
            end = x + 16 + round(font(21).getlength('Выживший')) + 4
            line(im, [(end, 517), (end, 540)], AMBER, 2)
        elif i == 3:
            glyph(im, (x + 273, 519), 'lock', 25, DISABLED)
        slot(im, (x + 85, 613, 130, 130), 'wood' if i < 3 else None,
             184 if i < 3 else None, selected=i == 2, locked=i == 3, pressed=i == 1)
    line(im, [(52, 775), (1548, 775)], EDGE)
    label(im, (52, 798), 'ПОДСКАЗКА', 19, AMBER, True)
    glass(im, (52, 839, 434, 110), 12, SURFACE, INK, 234, EDGE)
    glyph(im, (103, 893), 'hand', 43)
    label(im, (147, 862), 'Дерево', 27, TEXT, True)
    label(im, (147, 908), 'Осталось: 63 · Удар', 22, MUTED)
    label(im, (520, 798), 'ХОД ИЗГОТОВЛЕНИЯ', 19, AMBER, True)
    glass(im, (520, 839, 484, 110), 12, SURFACE, INK, 234, EDGE)
    item(im, 'bandage', (571, 895), 65)
    label(im, (615, 858), 'Бинт · 2 с', 23, TEXT, True)
    progress(im, (615, 913, 363, 13), .62)
    label(im, (1038, 798), 'РЕЗУЛЬТАТ', 19, AMBER, True)
    for i, (title, color) in enumerate([('Рецепт изучен', ENERGY), ('Нет свободного места', HEALTH)]):
        yy = 839 + i * 58
        glass(im, (1038, yy, 510, 52), 8, SURFACE, INK, 243, color, False)
        line(im, [(1047, yy + 10), (1047, yy + 42)], color, 3)
        label(im, (1065, yy + 26), title, 22, color, True, 'lm')
    return im


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--output', type=Path, default=OUTPUT)
    studies = {'01-art-direction': kit, '02-main-menu': menu, '03-gameplay-hud': hud,
               '04-inventory': inventory, '05-crafting': crafting, '06-component-states': component_states}
    parser.add_argument('--study', choices=studies, action='append', help='Render selected studies only')
    args = parser.parse_args()
    args.output.mkdir(parents=True, exist_ok=True)
    scene = coast()
    for name, render in studies.items():
        if args.study and name not in args.study:
            continue
        image = render(scene).convert('RGB')
        path = args.output / (name + '.png')
        image.save(path, format='PNG', compress_level=3)
        print(f'{path.name}: {image.width}x{image.height}, {path.stat().st_size} bytes')


if __name__ == '__main__':
    main()
