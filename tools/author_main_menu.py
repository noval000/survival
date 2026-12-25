#!/usr/bin/env python3
"""D05. Deterministic coastal key art, menu sprites and composition sheets (Pillow)."""

import argparse
import math
import random
from pathlib import Path

from PIL import Image, ImageChops, ImageDraw, ImageFilter

import author_ui_concept as concept
import author_ui_resources as resources
import author_ui_components as components

MENU = concept.ART / 'Menu'
SIZE = (1600, 900)
SAMPLE = concept.RESAMPLE
STATES = resources.STATES


def mix(a, b, t):
    return tuple(round(x + (y - x) * t) for x, y in zip(a, b))


def noise(size, frequency, seed):
    rng = random.Random(seed)
    tile = Image.new('L', frequency)
    tile.putdata([rng.randrange(256) for _ in range(tile.width * tile.height)])
    return tile.resize(size, SAMPLE.BICUBIC)


def sky_and_water():
    w, h = SIZE
    horizon = 414
    sky = concept.grad((w, horizon + 1), '#364C55', '#C2B49A')
    clouds = ImageChops.add(noise(sky.size, (12, 8), 72), noise(sky.size, (36, 16), 81), scale=2)
    cloud = Image.new('RGBA', sky.size, '#283E45')
    cloud.putalpha(clouds.point(lambda v: max(0, min(155, (v - 105) * 3))))
    sky.alpha_composite(cloud.filter(ImageFilter.GaussianBlur(2)))
    light = Image.new('RGBA', sky.size)
    ImageDraw.Draw(light).ellipse((510, 160, 1130, 520), fill=(248, 204, 139, 166))
    sky.alpha_composite(light.filter(ImageFilter.GaussianBlur(92)))
    thin_clouds = noise(sky.size, (24, 70), 150)
    cloud = Image.new('RGBA', sky.size, '#DBD0B2')
    cloud.putalpha(thin_clouds.point(lambda v: max(0, min(45, v - 170))))
    sky.alpha_composite(cloud.filter(ImageFilter.GaussianBlur(1.2)))
    im = Image.new('RGB', SIZE)
    im.paste(sky.convert('RGB'), (0, 0))
    rng = random.Random(43)
    water = Image.new('RGB', (w, h - horizon))
    pixels = []
    waves = noise((w, h-horizon), (80, 175), 361).load()
    broad = noise((w, h-horizon), (54, 60), 21).load()
    for y in range(h-horizon):
        t = y / (h-horizon)
        base = mix((140, 157, 145), (27, 62, 66), t**.53)
        for x in range(w):
            value = (waves[x, y] - 128) * (.035 + t*.12) + (broad[x, y] - 128)*.10
            reflection = math.exp(-((x-800)/(140+270*t))**2) * (1-t) * 34
            pixels.append(tuple(max(0, min(255, round(c+value+reflection*f)))
                                for c, f in zip(base, (1, .77, .35))))
    water.putdata(pixels)
    im.paste(water, (0, horizon))
    d = ImageDraw.Draw(im, 'RGBA')
    for _ in range(11000):
        y = rng.randrange(horizon, h)
        t = (y-horizon)/(h-horizon)
        x = rng.randrange(w)
        length = rng.randrange(2, 4+int(t*63))
        color = rng.choice([(184, 203, 187, 38), (11, 40, 42, 36), (222, 209, 171, 40)])
        d.line((x, y, x+length, y+rng.choice((-1, 0, 0, 1))), fill=color, width=1+int(t>.85))
    return im


def terrain():
    """Height field in a 3 km coastal watershed, with eroded slopes and rock faces."""
    size = 1024
    coarse = noise((size, size), (15, 15), 19).load()
    hills = noise((size, size), (40, 40), 82).load()
    fine = noise((size, size), (192, 192), 55).load()
    detail = noise((size, size), (512, 512), 105).load()
    heights = []
    for iz in range(size):
        z = iz * 3
        row = []
        for ix in range(size):
            x = (ix-512)*3
            # A mainland to the right, with a pronounced headland opening into a bay.
            coast = 285 + 155*math.sin(z/228) + 82*math.cos(z/102) - .16*z
            land = x-coast + (hills[ix, iz]-128)*.88
            slope = max(0, min(1, land/440))
            ridge = 340*math.exp(-((z-1040)/500)**2-((x-490)/370)**2)
            ridge += 280*math.exp(-((z-1640)/440)**2-((x-790)/440)**2)
            ridge += 195*math.exp(-((z-760)/235)**2-((x-870)/400)**2)
            erode = 1 - abs(hills[ix, iz]-125)/180
            height = min(land*.28, 30) + slope*(ridge*.61*erode + 38 + (coarse[ix, iz]-128)*.7)
            height += slope*((fine[ix, iz]-128)*.12+(detail[ix, iz]-128)*.055)
            # Far island across the channel, its contours softened by distance.
            island = 1-((x+420)/410)**2-((z-2070)/510)**2
            if island > 0:
                height = max(height, island*(155+(coarse[ix, iz]-128)*.82)-5)
            row.append(height)
        heights.append(row)
    return heights, fine, detail


def panorama():
    im = sky_and_water()
    w, h = SIZE
    horizon, focal, eye = 414, 1000, 95
    heights, fine, detail = terrain()
    d = ImageDraw.Draw(im)
    land_mask = Image.new('L', SIZE)
    mask_draw = ImageDraw.Draw(land_mask)
    depths = []
    z = 90
    while z < 3000:
        depths.append(z)
        z += 2.5 + z*.0026
    # Front-to-back perspective projection. Each column touches only the visible skyline.
    for sx in range(w):
        direction = (sx-w*.5)/focal
        bottom = h
        for z in depths:
            x = z*direction + 75
            ix, iz = round(x/3)+512, round(z/3)
            if not 1 <= ix < 1023:
                continue
            elevation = heights[iz][ix]
            if elevation <= 0:
                continue
            y = round(horizon+(eye-elevation)*focal/z)
            water = min(h, round(horizon+eye*focal/z)+1)
            end = min(bottom, water)
            if y >= end:
                continue
            dx = (heights[iz][ix+1]-heights[iz][ix-1])/6
            dz = (heights[iz+1][ix]-heights[iz-1][ix])/6
            grade = math.hypot(dx, dz)
            illumination = (.66 + .47*(-dx*.72-dz*.43+1.05)/math.sqrt(1+grade*grade))
            mottling = (fine[ix, iz]-128)*.21+(detail[ix, iz]-128)*.15
            if elevation < 3.5:
                color = (153, 145, 114)
            elif grade > .85 or elevation > 220:
                color = mix((77, 89, 80), (132, 129, 112), min(1, grade*.66))
            else:
                color = mix((38, 63, 45), (73, 94, 59), min(1, (elevation+12)/170))
            color = tuple(max(0, min(255, round(c*illumination+mottling))) for c in color)
            haze = 1-math.exp(-z/2350)
            color = mix(color, (145, 164, 155), haze*.79)
            d.line((sx, max(0,y), sx, end-1), fill=color)
            mask_draw.line((sx, max(0,y), sx, end-1), fill=255)
            bottom = y
            if bottom <= 0:
                break
    # Broken foam traces at the land/water contact (derived from the projected shore).
    foam = ImageChops.subtract(land_mask.filter(ImageFilter.MaxFilter(7)), land_mask)
    ImageDraw.Draw(foam).rectangle((0,0,w,horizon+6), fill=0)
    foam = ImageChops.multiply(foam, noise(SIZE,(145,110),271).point(lambda v: max(0,v-25)))
    im.paste('#BFC8B2', (0,0,w,h), foam.filter(ImageFilter.GaussianBlur(.7)))
    # Distant details are atmospheric, foreground vegetation is painted with branched silhouettes.
    # Tree placement is projected from the same world field, with a depth test against terrain.
    rng = random.Random(39)
    candidates = []
    for _ in range(24500):
        x, z = rng.uniform(-780, 1250), rng.uniform(180, 2380)
        ix, iz = round(x/3)+512, round(z/3)
        height = heights[iz][ix]
        if not 9 < height < 208:
            continue
        sx = round(w*.5 + (x-75)*focal/z)
        sy = round(horizon+(eye-height)*focal/z)
        tall = rng.uniform(7, 17)*focal/z
        if not -20 < sx < w+20 or not 0 < sy < h+30 or tall < 3:
            continue
        # Ray test: hidden trees on the back of ridges must not appear through them.
        blocked = False
        for step in range(1, 22):
            t = step/22
            zi = round(z*t/3)
            xi = round((75+(x-75)*t)/3)+512
            if heights[zi][xi] > eye+(height+3-eye)*t:
                blocked = True
                break
        if not blocked:
            candidates.append((z, sx, sy, tall))
    for z, x, y, tall in sorted(candidates, reverse=True):
        t = 1-math.exp(-z/2350)
        dark = mix((25, 50, 37), (145, 164, 155), t*.81)
        light = mix((65, 91, 57), (145, 164, 155), t*.81)
        d.line((x,y,x,y-tall), fill=dark, width=max(1,int(tall*.045)))
        for branch in range(9):
            fraction = (branch+1)/10
            yy = y-tall+fraction*tall*.89
            span = tall*(.045+fraction*.22)
            left, right = span*rng.uniform(.72, 1.16), span*rng.uniform(.72, 1.13)
            d.polygon([(x,yy-tall*.12),(x-left,yy+tall*.13),(x,yy+tall*.06),
                       (x+right,yy+tall*.15)], fill=dark)
            d.line((x, yy-tall*.065, x-left*.83, yy+tall*.11), fill=light, width=1)
    # Soft haze and film grain keep small projected details coherent at phone scale.
    im = Image.blend(im, im.filter(ImageFilter.GaussianBlur(1.15)), .65).convert('RGBA')
    return concept.texture(im, 7, 833).convert('RGB')


def scrim():
    """Independent screen-space tone ramp, so wide crops keep the action area legible."""
    im = Image.new('RGBA', (512, 128), (12, 22, 23, 0))
    values = []
    for y in range(128):
        v = y/127
        for x in range(512):
            u = x/511
            left = max(0, 1-u/.69)**1.25
            top = min(1, max(0, (.50-v)/.24))**1.25
            bottom = max(0, (v-.69)/.31)**1.7
            values.append(round(255*(1-(1-.87*left)*(1-.69*top)*(1-.68*bottom))))
    alpha = Image.new('L', im.size)
    alpha.putdata(values)
    im.putalpha(alpha)
    return im


def mist():
    im = Image.new('RGBA', (512, 128), (194, 210, 198, 0))
    band = noise(im.size, (10, 4), 390)
    alpha = Image.new('L', im.size)
    alpha.putdata([round(max(0, (band.getpixel((x, y))-70)/185)*92
                         * math.sin(math.pi*x/511)**.8*math.sin(math.pi*y/127)**2)
                   for y in range(128) for x in range(512)])
    im.putalpha(alpha.filter(ImageFilter.GaussianBlur(4)))
    return im


def wordmark():
    im = Image.new('RGBA', (1080, 412))
    d = ImageDraw.Draw(im)
    # Brass cartographer's mark: the D01 peaks and tide line in a compass seal.
    seal = resources.emblem().resize((166, 166), SAMPLE.LANCZOS)
    im.alpha_composite(seal, (457, 0))
    for y in (67, 83):
        d.line((104,y,428,y), fill=(229,181,116,100 if y==67 else 190), width=2)
        d.line((652,y,976,y), fill=(229,181,116,100 if y==67 else 190), width=2)
    for word, y, width, font_size in [('ВЫЖИВАНИЕ', 164, 928, 116), ('НА ОСТРОВЕ', 265, 928, 104)]:
        font = concept.font(font_size, True)
        bounds = font.getbbox(word)
        glyph = Image.new('RGBA', (bounds[2]-bounds[0], bounds[3]-bounds[1]))
        ImageDraw.Draw(glyph).text((-bounds[0],-bounds[1]),word,font=font,fill=concept.TEXT)
        glyph = glyph.resize((width, 88 if y==164 else 76), SAMPLE.LANCZOS)
        face = concept.texture(glyph, 13, y)
        im.alpha_composite(face, ((1080-width)//2, y))
    concept.label(im, (540, 382), 'О С Т Р О В   3 9', 34, concept.AMBER, True, 'mm')
    return im


def tile(primary, state):
    """Nine-sliced milled metal, sculpted bevel, subtle etched bands and state-specific brass."""
    colors = resources.PRIMARY if primary else resources.SECONDARY
    top, bottom, edge, opacity = colors[state]
    size = (320, 144)
    im = Image.new('RGBA', size)
    shadow = Image.new('RGBA', size)
    ImageDraw.Draw(shadow).rounded_rectangle((7, 9, 312, 139), 19, fill=(0, 0, 0, 185))
    im.alpha_composite(shadow.filter(ImageFilter.GaussianBlur(4)))
    body = concept.texture(concept.grad((308, 129), top, bottom, opacity), 15, 49)
    body.putalpha(concept.rounded_mask(body.size, 16).point(lambda v: round(v*opacity/255)))
    im.alpha_composite(body, (6, 4))
    d = ImageDraw.Draw(im)
    d.rounded_rectangle((6,4,313,132), 16, outline=edge, width=2)
    d.rounded_rectangle((10,8,309,128), 13, outline=(255,248,213,50), width=1)
    d.line((28, 11, 291, 11), fill=(255,242,199,89), width=2)
    d.line((28, 126, 291, 126), fill=(12,22,22,125), width=2)
    # Symmetric machined corner details live inside the preserved 24-pixel slice caps.
    for x in (17, 302):
        for y in (17, 119):
            d.ellipse((x-2,y-2,x+2,y+2), fill=edge)
    return im


def menu_glyph(name):
    im = Image.new('RGBA',(256,256))
    d = ImageDraw.Draw(im)
    d.ellipse((9,9,246,246),outline=(255,255,255,118),width=4)
    for angle in (0,90,180,270):
        d.arc((9,9,246,246),angle-8,angle+8,fill='white',width=7)
    inner = resources.glyph(name).resize((146,146),SAMPLE.LANCZOS)
    im.alpha_composite(inner,(55,55))
    return im.resize((128,128),SAMPLE.LANCZOS)


def export(output, reuse_panorama=False):
    output.mkdir(parents=True, exist_ok=True)
    resources.folder_meta(output, output.parent)
    if reuse_panorama:
        with Image.open(output / 'panorama.png') as image:
            landscape = image.copy()
    else:
        landscape = panorama()
    art = {'panorama': landscape, 'scrim': scrim(), 'mist': mist(), 'wordmark': wordmark()}
    for name in ('play', 'network', 'lan', 'settings', 'person'):
        art['icon_'+name] = menu_glyph(name)
    for primary, name in [(True, 'primary'), (False, 'secondary')]:
        for state in STATES:
            art[name+'_'+state] = tile(primary,state)
    for name, image in art.items():
        path = output / (name+'.png')
        image.save(path, compress_level=6)
        resources.texture_meta(path, output.parent, image, (24,)*4 if name.startswith(('primary_', 'secondary_')) else (0,)*4)
    return art


def fit(im, sprite, rect, envelope=False):
    x, y, width, height = rect
    scale = (max if envelope else min)(width/sprite.width, height/sprite.height)
    sprite = sprite.resize((round(sprite.width*scale),round(sprite.height*scale)), SAMPLE.LANCZOS).convert('RGBA')
    if envelope:
        left, top = (sprite.width-width)//2, (sprite.height-height)//2
        sprite = sprite.crop((left,top,left+width,top+height))
    im.alpha_composite(sprite, (x+(width-sprite.width)//2,y+(height-sprite.height)//2))


# Normalized Unity rectangles, bottom-origin. Preview uses the same home element rectangles.
# R30: the wide (landscape) layout is a compact navigation plate on the right; the narrow
# (portrait) layout stacks the same actions full-width. Touch targets are expanded at runtime
# by MainMenu.ApplyLayout, so these are the visual rectangles only.
HOME = [
    ('Одиночная игра', 'play', 'primary', (.715,.69,.955,.785), (.10,.535,.90,.625)),
    ('Сетевая игра', 'network', 'secondary', (.715,.575,.955,.67), (.10,.425,.90,.515)),
    ('Локальная песочница', 'lan', 'secondary', (.715,.46,.955,.555), (.10,.315,.90,.405)),
    ('Настройки', 'settings', 'secondary', (.715,.345,.835,.44), (.10,.205,.48,.295)),
    ('Профиль', 'person', 'secondary', (.835,.23,.955,.325), (.52,.205,.90,.295)),
]
LOGO = ((.045,.70,.40,.91), (.10,.72,.90,.91))
STATUS = ((.055,.044,.40,.12), (.06,.025,.94,.10))


def preview(art, size, safe=None, mobile_scale=None):
    w,h = size
    im = Image.new('RGBA', size, concept.INK)
    fit(im, art['panorama'], (0,0,w,h), True)
    haze = art['mist'].resize((round(w*1.16), round(h*.29)), SAMPLE.LANCZOS)
    haze.putalpha(haze.getchannel('A').point(lambda alpha: round(alpha*.90)))
    im.alpha_composite(haze,(-round(w*.08),round(h*.35)))
    im.alpha_composite(art['scrim'].resize(size, SAMPLE.LANCZOS))
    sx, sy, sw, sh = safe or (0,0,w,h)
    wide = sw>=sh
    scale = mobile_scale if mobile_scale is not None else (sh/720 if wide else sw/720)
    def rect(r):
        l,b,rr,t = r
        return sx+round(l*sw),sy+round((1-t)*sh),round((rr-l)*sw),round((t-b)*sh)
    fit(im, art['wordmark'], rect(LOGO[0 if wide else 1]))
    x,y,bw,bh = rect(STATUS[0 if wide else 1])
    text = 'Одиночная и локальная игра\nдоступны без учётной записи.'
    status_font = max(10,round(25*scale))
    while max(concept.font(status_font).getlength(line) for line in text.splitlines()) > bw*.95 and status_font>8:
        status_font -= 1
    concept.label(im,(x+bw//2,y+bh//2),text,status_font,concept.TEXT,False,'mm')
    for title, symbol, family, wide_rect, narrow_rect in HOME:
        x,y,bw,bh = rect(wide_rect if wide else narrow_rect)
        components.slice_sprite(im,art[family+'_normal'],(x,y),(bw,bh),(24,)*4)
        secondary_nav = symbol in ('person','settings')
        fg = components.foreground(family,'normal')
        if secondary_nav:
            icon_size = round(min(bw*.30,bh*.39))
            resources.composite(im,resources.tinted(art['icon_'+symbol],fg),(x+(bw-icon_size)//2,y+round(bh*.14)),(icon_size,icon_size))
            font_size = max(10,round(27*scale))
            while concept.font(font_size,True).getlength(title)>bw*.86 and font_size>8:
                font_size-=1
            concept.label(im,(x+bw//2,y+round(bh*.75)),title,font_size,fg,True,'mm')
        else:
            icon_size = round(min(bw*.18,bh*.52))
            resources.composite(im,resources.tinted(art['icon_'+symbol],fg),(x+round(bw*.06),y+(bh-icon_size)//2),(icon_size,icon_size))
            font_size = max(11,round(35*scale))
            while concept.font(font_size,True).getlength(title)>bw*.70 and font_size>9:
                font_size-=1
            concept.label(im,(x+round(bw*.60),y+bh//2),title,font_size,fg,True,'mm')
    return im.convert('RGB')


def sheets(art, output):
    output.mkdir(parents=True,exist_ok=True)
    preview(art,SIZE).save(output/'14-main-menu.png')
    sheet = resources.sheet('Главное меню / ресурсы','Панорама, знак и четыре состояния кнопок',(1600,1310))
    fit(sheet,art['panorama'],(50,150,920,518),True)
    fit(sheet,art['wordmark'],(1010,175,550,245))
    fit(sheet,art['scrim'],(1010,450,550,130))
    fit(sheet,art['mist'],(1010,590,550,90))
    for n,state in enumerate(STATES):
        x=52+n*390
        concept.label(sheet,(x,735),resources.STATE_LABELS[n],25,concept.MUTED,True)
        for j,family in enumerate(('primary','secondary')):
            y=788+j*126
            components.slice_sprite(sheet,art[family+'_'+state],(x,y),(340,100),(24,)*4)
            fg=components.foreground(family,state)
            resources.composite(sheet, resources.tinted(art['icon_play' if not j else 'icon_network'],fg),(x+18,y+28),(44,44))
            concept.label(sheet,(x+197,y+50),'Одиночная игра' if not j else 'Сетевая игра',22,fg,True,'mm')
    for i, (title,symbol,_,_,_) in enumerate(HOME):
        x=52+i*310
        resources.composite(sheet, resources.tinted(art['icon_'+symbol],concept.AMBER),(x+100,1045),(80,80))
        concept.label(sheet,(x+140,1150),title,21,concept.MUTED,False,'mm')
    concept.label(sheet,(52,1240),'PNG-превью. Композиция и импорт проверяются в Unity.',23,concept.MUTED)
    sheet.convert('RGB').save(output/'15-menu-art.png')
    sheet = resources.sheet('Главное меню / форматы экрана','Альбомные пропорции, Safe Area и резервная портретная раскладка',(1600,1060))
    sheet.alpha_composite(preview(art,(960,432),(42,8,876,416)).convert('RGBA'),(52,155))
    sheet.alpha_composite(preview(art,(480,240)).convert('RGBA'),(52,640))
    sheet.alpha_composite(preview(art,(390,700),(12,35,366,645)).convert('RGBA'),(1120,155))
    concept.label(sheet,(52,600),'20:9 · Safe Area',25,concept.MUTED)
    concept.label(sheet,(52,900),'480 × 240',25,concept.MUTED)
    sheet.alpha_composite(preview(art,(480,360)).convert('RGBA'),(560,640))
    concept.label(sheet,(560,1010),'4:3',25,concept.MUTED)
    concept.label(sheet,(1120,880),'Портретная раскладка',24,concept.MUTED)
    sheet.convert('RGB').save(output/'16-menu-formats.png')


def main():
    parser=argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--assets',type=Path,default=MENU)
    parser.add_argument('--previews',type=Path,default=concept.OUTPUT)
    parser.add_argument('--reuse-panorama',action='store_true',help='Use the existing baked panorama, regenerate the UI sprites and sheets.')
    parser.add_argument('--assets-only',action='store_true',help='Bake sprites without rendering the contact sheets.')
    args=parser.parse_args()
    art=export(args.assets,args.reuse_panorama)
    if not args.assets_only:
        sheets(art,args.previews)


if __name__ == '__main__':
    main()
