#!/usr/bin/env python3
"""D03: bake the discrete cooldown ring and render the reusable component contact sheets."""

import argparse
from pathlib import Path

from PIL import Image, ImageChops, ImageDraw, ImageOps

import author_ui_concept as concept
import author_ui_resources as resources

STEPS, COLUMNS, CELL, PADDING = 24, 5, 132, 2
FRAME = CELL - 2 * PADDING
COMPONENTS = concept.ART / 'Components'


def load(name):
    with Image.open(resources.ART / (name + '.png')) as image:
        return image.convert('RGBA')


def cooldown_frames():
    track, fill = load('Controls/cooldown_track'), load('Controls/cooldown_fill')
    for i in range(STEPS + 1):
        frame = track.copy()
        if i:
            mask = Image.new('L', frame.size)
            if i == STEPS:
                mask.paste(255, (0, 0, *mask.size))
            else:
                ImageDraw.Draw(mask).pieslice((0, 0, frame.width - 1, frame.height - 1), -90,
                                               -90 + 360 * i / STEPS, fill=255)
            layer = fill.copy()
            layer.putalpha(ImageChops.multiply(fill.getchannel('A'), mask))
            frame.alpha_composite(layer)
        yield frame.resize((FRAME, FRAME), concept.RESAMPLE.LANCZOS)


def export_atlas(output):
    output.mkdir(parents=True, exist_ok=True)
    frames = list(cooldown_frames())
    atlas = Image.new('RGBA', (COLUMNS * CELL, COLUMNS * CELL))
    for i, frame in enumerate(frames):
        atlas.paste(frame, (i % COLUMNS * CELL + PADDING, i // COLUMNS * CELL + PADDING))
    path = output / 'cooldown_atlas.png'
    atlas.save(path, compress_level=3)
    resources.folder_meta(output, output.parent)
    resources.texture_meta(path, output.parent, atlas, (0, 0, 0, 0))
    return frames


def plate(im, family, state, xy, size):
    """Use the same source-edge scaling as IslandArt.Draw."""
    sprite = load('Surfaces/' + family + ('_' + state if state else ''))
    slice_sprite(im, sprite, xy, size, (24, 24, 24, 24))


def slice_sprite(im, sprite, xy, size, border):
    left, bottom, right, top = border
    scale = min(1, size[0] / ((left + right) * 1.15), size[1] / sprite.height)
    dl, db, dr, dt = (round(value * scale) for value in border)
    xs, ys = (0, left, sprite.width - right, sprite.width), (0, top, sprite.height - bottom, sprite.height)
    xd, yd = (0, dl, size[0] - dr, size[0]), (0, dt, size[1] - db, size[1])
    out = Image.new('RGBA', size)
    for i in range(3):
        for j in range(3):
            w, h = xd[i + 1] - xd[i], yd[j + 1] - yd[j]
            if w > 0 and h > 0 and xs[i + 1] > xs[i] and ys[j + 1] > ys[j]:
                part = sprite.crop((xs[i], ys[j], xs[i + 1], ys[j + 1]))
                out.paste(part.resize((w, h), concept.RESAMPLE.LANCZOS), (xd[i], yd[j]))
    im.alpha_composite(out, xy)


def foreground(family, state):
    if state == 'disabled':
        return concept.DISABLED
    if family == 'primary' and state in ('normal', 'active'):
        return '#1B211D'
    return concept.AMBER if state == 'active' else concept.TEXT


def icon(im, name, xy, size, color):
    resources.composite(im, resources.tinted(load('Icons/' + name), color), xy, (size, size))


def action(im, state, xy, diameter, name='attack', text='Удар'):
    x, y = xy
    resources.composite(im, load('Controls/action_' + state), xy, (diameter, diameter))
    size = round(diameter * .43)
    color = foreground('action', state)
    icon(im, name, (x + (diameter - size) // 2, y + round(diameter * .19)), size, color)
    concept.label(im, (x + diameter // 2, y + round(diameter * .73)), text,
                  max(5, round(diameter * .19)), color, True, 'mm')


def progress(im, xy, size, fraction, name):
    slice_sprite(im, load('Progress/track'), xy, size, (16, 0, 16, 0))
    width = round(size[0] * fraction)
    if width:
        slice_sprite(im, load('Progress/' + name), xy, (width, size[1]), (16, 0, 16, 0))


def button(im, family, state, xy, size, text, glyph=None):
    plate(im, family, state, xy, size)
    x, y = xy
    w, h = size
    color = foreground(family, state)
    if glyph:
        symbol = round(h * .48)
        icon(im, glyph, (x + round(w * .065), y + (h - symbol) // 2), symbol, color)
    concept.label(im, (x + round(w * (.57 if glyph else .5)), y + h // 2), text,
                  min(round(h * .39), 25), color, True, 'mm')


def library_sheet(output):
    im = resources.sheet('Библиотека компонентов', 'Растровое представление общих компонентов Unity UI и IMGUI', (1600, 1250))
    scene = ImageOps.fit(load('Brand/menu_coast'), (1508, 205), concept.RESAMPLE.LANCZOS)
    resources.composite(im, scene, (46, 159))
    columns = [255 + i * 320 for i in range(4)]
    for x, state, heading in zip(columns, resources.STATES, resources.STATE_LABELS):
        concept.label(im, (x + 145, 145), heading, 21, concept.TEXT, True, 'mm')
        action(im, state, (x + 82, 189), 126)
        button(im, 'primary', state, (x, 385), (290, 76), 'Играть', 'play')
        button(im, 'secondary', state, (x, 474), (290, 69), 'Крафт', 'hammer')
        button(im, 'tab', state, (x, 558), (290, 62), 'Инвентарь')
        plate(im, 'field', state, (x, 638), (290, 67))
        concept.label(im, (x + 20, 671), 'Имя игрока', 23, foreground('field', state), anchor='lm')
        plate(im, 'slot', state, (x+91, 720), (108, 108))
        if state == 'disabled':
            icon(im, 'lock', (x+129, 751), 36, concept.DISABLED)
        else:
            concept.item(im, 'stone_axe', (x+145, 767), 65)
            concept.label(im, (x+184, 809), '18/40', 14, concept.TEXT, True, 'rm')
        plate(im, 'card', state, (x, 845), (290, 85))
        icon(im, 'forge', (x+16, 862), 50, foreground('card', state))
        concept.label(im, (x+79, 870), 'Кузница', 22, foreground('card', state), True)
        concept.label(im, (x+79, 901), 'Станция', 17, concept.MUTED)
    for y, title in [(247, 'Действие'), (423, 'Кнопка'), (508, 'Действие'), (590, 'Вкладка'),
                     (671, 'Поле'), (770, 'Ячейка'), (887, 'Карточка')]:
        concept.label(im, (69, y), title, 22, concept.TEXT, True, 'lm')
    plate(im, 'panel', None, (46, 953), (738, 244))
    concept.label(im, (73, 974), 'Панель характеристик', 24, concept.TEXT, True)
    for idx, (name, title, symbol, fraction) in enumerate([
        ('health','Здоровье','heart',.82), ('hunger','Голод','food',.53),
        ('thirst','Жажда','water',.68), ('energy','Силы','energy',.91)]):
        x, y = 73 + idx % 2 * 352, 1020 + idx // 2 * 81
        icon(im, symbol, (x,y), 30, concept.TEXT)
        concept.label(im, (x+36, y+15), title, 19, concept.TEXT, anchor='lm')
        concept.label(im, (x+315, y+15), str(round(fraction*100)), 19, concept.TEXT, True, 'rm')
        progress(im, (x,y+34), (315,17), fraction, name)
    for i, (family, text) in enumerate([('notice','Нужно дерево'), ('error','Недостаточно места'), ('success','Готово')]):
        xy = (811, 953 + i*82)
        plate(im, family, None, xy, (743, 73))
        concept.label(im, (xy[0]+28, xy[1]+36), text, 23, concept.TEXT, True, 'lm')
    im.convert('RGB').save(output / '11-ui-component-library.png', compress_level=6)


def compact_sheet(output, frames):
    im = resources.sheet('Компоненты в мобильном масштабе', 'Масштабирование краёв, кольцо удара и состояния малых индикаторов', (1600, 900))
    for index, (width, height) in enumerate([(844,366), (480,240)]):
        x, y = (46, 172) if index == 0 else (1025, 172)
        scene = ImageOps.fit(load('Brand/menu_coast'), (width,height), concept.RESAMPLE.LANCZOS)
        resources.composite(im, scene, (x,y))
        diameter = round(height * .12)
        inset, gap = round(height * .025), round(height * .014)
        ax, ay = x+width-inset-diameter, y+height-inset-2*diameter-gap
        action(im, 'pressed', (ax,ay), diameter)
        resources.composite(im, frames[14], (ax,ay), (diameter,diameter))
        action(im, 'normal', (ax,ay+diameter+gap), diameter, 'jump','Прыжок')
        action(im, 'disabled',(ax-diameter-gap,ay+diameter+gap),diameter,'run','Бег')
        radius=round(height*.115)
        jx,jy=x+round(height*.23)-radius,y+height-round(height*.18)-radius
        resources.composite(im,load('Controls/joystick_track_active'),(jx,jy),(radius*2,radius*2))
        knob=round(radius*.72)
        resources.composite(im,load('Controls/joystick_knob_pressed'),(jx+radius-knob//2+radius//4,jy+radius-knob//2),(knob,knob))
        plate(im,'panel',None,(x+inset,y+inset),(round(width*.3),round(height*.18)))
        icon(im,'heart',(x+inset+6,y+inset+5),round(height*.045),concept.TEXT)
        concept.label(im,(x+inset+round(height*.055)+8,y+inset+round(height*.032)), 'Здоровье',
                      round(height*.036), concept.TEXT, anchor='lm')
        concept.label(im,(x+inset+round(width*.3)-8,y+inset+round(height*.032)), '74',
                      round(height*.036), concept.TEXT, True, 'rm')
        progress(im,(x+inset+6,y+inset+round(height*.09)),(round(width*.3)-12,round(height*.017)),.74,'health')
        concept.label(im,(x,y+height+15),f'{width} × {height} · масштаб 1:1',21,concept.MUTED)
    concept.label(im,(46,600),'Кольцо оставшегося времени удара',24,concept.TEXT,True)
    for i, frame in enumerate([24,18,12,6,0]):
        x=46+i*182
        action(im,'normal',(x,647),120)
        if frame:
            resources.composite(im,frames[frame],(x,647),(120,120))
        concept.label(im,(x+60,785),f'{round(frame/STEPS*100)}%',20,concept.MUTED,anchor='mm')
    concept.label(im,(1025,600),'Индикатор',24,concept.TEXT,True)
    for i,fraction in enumerate((0,.03,.35,1)):
        y=647+i*43
        progress(im,(1025,y),(395,18),fraction,'amber')
        concept.label(im,(1490,y+9),f'{round(fraction*100)}%',19,concept.MUTED,anchor='rm')
    im.convert('RGB').save(output / '12-ui-compact-components.png', compress_level=6)


def main():
    parser=argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--assets', type=Path, default=COMPONENTS)
    parser.add_argument('--previews', type=Path, default=concept.OUTPUT)
    args=parser.parse_args()
    args.previews.mkdir(parents=True,exist_ok=True)
    frames=export_atlas(args.assets)
    library_sheet(args.previews)
    compact_sheet(args.previews,frames)


if __name__ == '__main__':
    main()
