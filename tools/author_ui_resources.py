#!/usr/bin/env python3
"""Export the D02 Unity UI art kit and contact sheets using the D01 art direction."""

import argparse
import math
import uuid
from pathlib import Path

from PIL import Image, ImageChops, ImageDraw, ImageFilter, ImageOps

import author_ui_concept as concept

ART = concept.ART / 'Art'
PREVIEWS = concept.OUTPUT
STATES = ('normal', 'pressed', 'active', 'disabled')
STATE_LABELS = ('Обычное', 'Нажатое', 'Активное', 'Недоступное')
# White glyphs can be tinted independently of the background and reused by IMGUI.
GLYPHS = {
    'Actions': {
        'attack': 'Удар', 'jump': 'Прыжок', 'run': 'Бег', 'hand': 'Взаимодействие',
        'pickup': 'Поднять', 'place': 'Установить', 'rotate': 'Повернуть',
        'repair': 'Ремонт', 'upgrade': 'Улучшить', 'demolish': 'Демонтаж',
        'split': 'Разделить', 'drop': 'Выбросить', 'sort': 'Сортировать',
        'transfer': 'Перенести', 'door': 'Дверь', 'lock': 'Замок',
        'unlock': 'Отпереть', 'lockpick': 'Взлом', 'search': 'Поиск',
    },
    'Navigation': {
        'bag': 'Инвентарь', 'hammer': 'Крафт', 'build': 'Строительство',
        'map': 'Карта', 'pause': 'Пауза', 'person': 'Профиль', 'settings': 'Настройки',
        'network': 'Сетевая игра', 'lan': 'Локальная игра', 'play': 'Продолжить',
        'arrow': 'Далее', 'back': 'Назад', 'close': 'Закрыть', 'refresh': 'Обновить',
        'logout': 'Выйти', 'plus': 'Добавить', 'minus': 'Уменьшить', 'check': 'Готово',
    },
    'Vitals': {
        'heart': 'Здоровье', 'food': 'Голод', 'water': 'Жажда', 'energy': 'Выносливость',
        'temperature': 'Температура', 'humidity': 'Влажность', 'bleeding': 'Кровотечение',
        'shield': 'Защита', 'clock': 'Время', 'warning': 'Внимание',
    },
    'Stations': {
        'crate': 'Хранилище', 'furnace': 'Печь', 'research': 'Исследование',
        'forge': 'Кузница', 'claim': 'Сердце дома', 'equipment': 'Экипировка',
        'foundation': 'Фундамент', 'wall': 'Стена', 'roof': 'Крыша',
        'doorway': 'Проём',
    },
}
VITAL_COLORS = {
    'heart': concept.HEALTH, 'food': concept.HUNGER, 'water': concept.THIRST,
    'energy': concept.ENERGY, 'temperature': concept.AMBER, 'humidity': concept.THIRST,
    'bleeding': concept.HEALTH,
}
# Top, bottom, metallic edge, face opacity. All colours are sRGB.
SECONDARY = {
    'normal': ('#394644', '#172222', '#829188', 230),
    'pressed': ('#805A34', '#523820', '#E5B574', 245),
    'active': ('#59503D', '#242C27', '#E5B574', 245),
    'disabled': ('#313B39', '#222C2A', '#59655F', 191),
}
PRIMARY = dict(SECONDARY, normal=('#E9BD7D', '#B58046', '#F3D297', 255),
               active=('#F0CF91', '#AA7541', '#FFE0A6', 255))


def glyph(name):
    """Use the approved D01 silhouettes and extend them on the same 64-unit grid."""
    s = 4
    im = Image.new('RGBA', (64 * s, 64 * s))
    d = ImageDraw.Draw(im)
    white = 'white'

    def path(points, width=3.5):
        d.line([(round(x*s), round(y*s)) for x, y in points], fill=white,
               width=round(width*s), joint='curve')

    def polygon(points):
        d.polygon([(round(x*s), round(y*s)) for x, y in points], fill=white)

    def ellipse(box, width=3, filled=False):
        d.ellipse(tuple(round(v*s) for v in box), outline=white, width=round(width*s),
                  fill=white if filled else None)

    def arc(box, start, end, width=3.5):
        d.arc(tuple(round(v*s) for v in box), start, end, fill=white, width=round(width*s))

    def box(x, y, w, h):
        path([(x, y), (x+w, y), (x+w, y+h), (x, y+h), (x, y)])

    def arrow(x, y, direction=1):
        path([(x-9*direction, y-9), (x, y), (x-9*direction, y+9)], 4)

    if name == 'pickup':
        path([(32, 38), (32, 9), (20, 21)], 4)
        path([(32, 9), (44, 21)], 4)
        path([(10, 35), (10, 54), (54, 54), (54, 35), (42, 42), (22, 42), (10, 35)])
    elif name == 'place':
        path([(32, 7), (32, 33), (22, 23)], 4)
        path([(32, 33), (42, 23)], 4)
        path([(10, 41), (32, 35), (54, 41), (32, 48), (10, 41), (10, 49), (32, 57), (54, 49), (54, 41)])
    elif name in ('rotate', 'refresh'):
        arc((10, 10, 54, 54), 208, 345, 4)
        path([(55, 15), (54, 27), (42, 24)], 4)
        arc((10, 10, 54, 54), 28, 165, 4)
        path([(9, 49), (10, 37), (22, 40)], 4)
        if name == 'rotate':
            path([(28, 23), (38, 29), (28, 36), (28, 23)], 2.5)
    elif name == 'repair':
        path([(42, 8), (34, 20), (43, 29), (55, 21), (55, 32), (47, 40), (36, 40),
              (19, 57), (9, 47), (26, 30), (26, 19), (34, 10), (42, 8)], 3.5)
        ellipse((13, 44, 21, 52), 2)
    elif name == 'upgrade':
        for y in (10, 27):
            path([(13, y+14), (32, y), (51, y+14)], 4.5)
        path([(13, 51), (32, 40), (51, 51)], 3)
    elif name == 'demolish':
        path([(9, 17), (55, 17)], 4)
        path([(23, 16), (23, 9), (41, 9), (41, 16)])
        path([(14, 21), (19, 55), (45, 55), (50, 21)])
        for x in (26, 38):
            path([(x, 27), (x, 48)])
    elif name == 'split':
        box(10, 11, 16, 16)
        box(38, 37, 16, 16)
        path([(19, 33), (19, 45), (32, 45)], 3)
        arrow(32, 45)
        path([(45, 31), (45, 19), (32, 19)], 3)
        arrow(32, 19, -1)
    elif name == 'drop':
        box(17, 7, 30, 20)
        path([(32, 33), (32, 55), (21, 44)], 4)
        path([(32, 55), (43, 44)], 4)
    elif name == 'sort':
        for y, length in ((12, 24), (25, 30), (38, 35), (51, 43)):
            path([(8, y), (length, y)], 4)
        path([(53, 12), (53, 51), (45, 43)], 3.5)
        path([(53, 51), (60, 43)], 3.5)
    elif name == 'transfer':
        path([(9, 20), (55, 20)], 4)
        arrow(55, 20)
        path([(55, 44), (9, 44)], 4)
        arrow(9, 44, -1)
    elif name in ('door', 'doorway'):
        path([(10, 55), (10, 9), (54, 9), (54, 55)], 4)
        if name == 'door':
            path([(17, 55), (17, 15), (43, 22), (43, 47), (17, 55)])
            ellipse((34, 32, 39, 37), filled=True)
        else:
            path([(17, 55), (17, 17), (47, 17), (47, 55)], 3)
    elif name == 'unlock':
        path([(20, 28), (20, 17), (24, 10), (40, 10), (44, 16), (44, 20)])
        box(14, 28, 36, 27)
        ellipse((29, 35, 35, 41), filled=True)
        path([(32, 40), (32, 47)], 3)
    elif name == 'lockpick':
        ellipse((7, 10, 27, 30), 4)
        path([(24, 27), (52, 55), (57, 50), (50, 43), (45, 48)], 4)
        path([(38, 41), (44, 35)], 3)
    elif name == 'search':
        ellipse((9, 8, 41, 40), 4)
        path([(37, 37), (55, 55)], 5)
    elif name == 'lan':
        box(24, 8, 16, 14)
        path([(32, 22), (32, 35), (13, 35), (13, 43)])
        path([(32, 35), (51, 35), (51, 43)])
        box(5, 43, 16, 13)
        box(43, 43, 16, 13)
    elif name == 'play':
        polygon([(21, 10), (53, 32), (21, 54)])
    elif name == 'back':
        path([(38, 16), (21, 32), (38, 48)], 4)
    elif name == 'logout':
        path([(32, 9), (10, 9), (10, 55), (32, 55)], 4)
        path([(25, 32), (55, 32)], 4)
        arrow(55, 32)
    elif name in ('plus', 'minus'):
        path([(13, 32), (51, 32)], 4.5)
        if name == 'plus':
            path([(32, 13), (32, 51)], 4.5)
    elif name == 'check':
        path([(10, 32), (25, 47), (54, 16)], 5)
    elif name == 'temperature':
        path([(26, 38), (26, 13), (29, 8), (35, 8), (38, 13), (38, 38)])
        arc((20, 34, 44, 57), -45, 225, 3.5)
        ellipse((27, 41, 37, 51), filled=True)
        path([(32, 44), (32, 21)], 3.5)
        for y in (14, 23, 32):
            path([(42, y), (49, y)], 2.5)
    elif name == 'humidity':
        path([(32, 7), (15, 30), (13, 40), (18, 49), (25, 54), (39, 54), (47, 49),
              (51, 40), (48, 30), (32, 7)])
        ellipse((21, 29, 28, 36), filled=True)
        ellipse((36, 42, 43, 49), filled=True)
        path([(24, 47), (41, 28)], 3)
    elif name == 'bleeding':
        polygon([(29, 6), (9, 32), (7, 42), (12, 51), (21, 56), (33, 54),
                 (42, 46), (44, 36), (29, 6)])
        path([(50, 13), (50, 30)], 4)
        path([(43, 21), (57, 21)], 4)
    elif name == 'clock':
        ellipse((9, 9, 55, 55), 3.5)
        path([(32, 18), (32, 32), (43, 39)], 4)
    elif name == 'warning':
        path([(32, 8), (58, 54), (6, 54), (32, 8)], 4)
        path([(32, 24), (32, 38)], 4)
        ellipse((29, 43, 35, 49), filled=True)
    elif name == 'crate':
        path([(8, 18), (32, 8), (56, 18), (56, 49), (32, 57), (8, 49), (8, 18),
              (32, 28), (56, 18)], 3.5)
        path([(32, 28), (32, 57)], 3.5)
        path([(20, 13), (44, 23), (44, 33)], 3)
    elif name == 'furnace':
        path([(13, 54), (13, 30), (19, 17), (26, 11), (38, 11), (45, 17), (51, 30),
              (51, 54), (13, 54)], 3.5)
        path([(23, 54), (23, 41), (27, 34), (37, 34), (41, 41), (41, 54)], 3)
        polygon([(32, 42), (27, 49), (30, 53), (36, 53), (38, 48), (32, 42)])
        path([(27, 11), (27, 5), (37, 5), (37, 11)], 3)
    elif name == 'research':
        path([(8, 14), (21, 10), (32, 17), (43, 10), (56, 14), (56, 48), (44, 44),
              (32, 51), (20, 44), (8, 48), (8, 14)], 3.5)
        path([(32, 17), (32, 51)], 3)
        path([(14, 23), (25, 25)], 3)
        path([(14, 32), (25, 34)], 3)
        path([(39, 25), (50, 23)], 3)
        path([(39, 34), (50, 32)], 3)
    elif name == 'forge':
        polygon([(5, 17), (57, 17), (51, 25), (39, 29), (37, 41), (44, 47), (52, 47),
                 (52, 55), (12, 55), (12, 47), (22, 47), (27, 39), (25, 31), (13, 28)])
        path([(25, 8), (36, 8)], 3)
    elif name == 'claim':
        path([(32, 7), (54, 18), (54, 46), (32, 57), (10, 46), (10, 18), (32, 7)], 3.5)
        path([(32, 45), (19, 32), (20, 24), (26, 21), (32, 26), (38, 21), (44, 24),
              (45, 32), (32, 45)], 3)
    elif name == 'equipment':
        path([(22, 9), (14, 12), (7, 25), (17, 33), (20, 27), (20, 55), (44, 55),
              (44, 27), (47, 33), (57, 25), (50, 12), (42, 9), (38, 17), (26, 17), (22, 9)], 3.5)
    elif name == 'foundation':
        path([(6, 25), (32, 11), (58, 25), (32, 40), (6, 25), (6, 36), (32, 51),
              (58, 36), (58, 25)], 3.5)
        path([(32, 40), (32, 51)], 3)
        path([(12, 39), (12, 53), (19, 57), (19, 43)], 3)
        path([(45, 43), (45, 57), (52, 53), (52, 39)], 3)
    elif name == 'wall':
        path([(11, 15), (53, 8), (53, 49), (11, 56), (11, 15)], 3.5)
        for x in (24, 39):
            path([(x, 15-(x-11)/6), (x, 56-(x-11)/6)], 3)
        path([(11, 36), (53, 29)], 3)
    elif name == 'roof':
        # The existing construction catalog has a flat roof slab.
        path([(6, 25), (32, 10), (58, 25), (32, 40), (6, 25), (6, 33), (32, 48),
              (58, 33), (58, 25)], 3.5)
        path([(19, 18), (45, 33)], 2.5)
        path([(45, 18), (19, 33)], 2.5)
        path([(32, 40), (32, 48)], 3)
    else:
        return concept.icon(name, 128, '#FFFFFF')
    return im.resize((128, 128), concept.RESAMPLE.LANCZOS)


def tinted(im, color):
    result = Image.new('RGBA', im.size, concept.rgb(color))
    result.putalpha(im.getchannel('A'))
    return result


def circle(state, knob=False):
    """Metallic disc with low shadow, inset face and etched directional marks."""
    size = 512
    p = lambda v: round(v * size)
    bounds = lambda v: (p(v), p(v), size-p(v)-1, size-p(v)-1)
    top, bottom, edge, opacity = SECONDARY[state]
    if knob and state == 'normal':
        top, bottom, edge, opacity = '#687A70', '#273533', '#B1BBA8', 225
    im = Image.new('RGBA', (size, size))
    mask = Image.new('L', im.size)
    ImageDraw.Draw(mask).ellipse(bounds(.058), fill=255)
    shadow = Image.new('RGBA', im.size, (3, 9, 8, 0))
    shadow.putalpha(mask.filter(ImageFilter.GaussianBlur(p(.021))).point(lambda a: a*105//255))
    im.alpha_composite(shadow, (0, p(.016)))
    face = concept.texture(concept.grad(im.size, top, bottom), 16, 41)
    face.putalpha(mask.point(lambda a: a*opacity//255))
    im.alpha_composite(face)
    detail = Image.new('RGBA', im.size)
    d = ImageDraw.Draw(detail)
    d.ellipse(bounds(.058), outline=edge, width=p(.009))
    d.ellipse(bounds(.079), outline=(11, 20, 19, 170), width=p(.008))
    d.arc(bounds(.088), 200, 340, fill=(242, 237, 225, 150), width=p(.007))
    d.arc(bounds(.088), 20, 160, fill=(8, 14, 13, 185), width=p(.012))
    d.ellipse(bounds(.13), outline=concept.rgb(edge)+(120,), width=p(.004))
    for a in range(0, 360, 90):
        angle = math.radians(a)
        d.line([(size/2+size*r*math.cos(angle), size/2+size*r*math.sin(angle))
                for r in (.407, .438)], fill=edge, width=p(.008))
    if state == 'active':
        d.arc(bounds(.038), 220, 320, fill=concept.AMBER, width=p(.018))
    elif state == 'pressed':
        d.arc(bounds(.065), 25, 155, fill=concept.AMBER, width=p(.012))
    if knob:
        for i in (-1, 0, 1):
            y = p(.5 + i*.04)
            d.line((p(.40), y, p(.60), y), fill=concept.rgb(edge)+(126,), width=p(.008))
    im.alpha_composite(detail)
    return im.resize((128 if knob else 256,)*2, concept.RESAMPLE.LANCZOS)


def joystick_track(state):
    im = Image.new('RGBA', (512, 512))
    d = ImageDraw.Draw(im)
    edge = concept.AMBER if state in ('active', 'pressed') else '#A8B6AA'
    opacity = {'normal': 105, 'pressed': 135, 'active': 116, 'disabled': 65}[state]
    d.ellipse((17, 17, 494, 494), fill=(18, 30, 30, opacity),
              outline=concept.rgb(edge)+(165,), width=4)
    d.ellipse((34, 34, 477, 477), outline=(169, 190, 178, 90), width=3)
    d.ellipse((131, 131, 380, 380), outline=(193, 205, 190, 55), width=3)
    for a in range(0, 360, 45):
        angle = math.radians(a)
        d.line([(256+512*r*math.cos(angle), 256+512*r*math.sin(angle)) for r in (.412, .458)],
               fill=concept.rgb(edge)+(175,), width=4 if a % 90 == 0 else 2)
    if state == 'active':
        d.arc((18, 18, 493, 493), 225, 315, fill=concept.AMBER, width=7)
    elif state == 'pressed':
        d.arc((18, 18, 493, 493), 45, 135, fill=concept.AMBER, width=7)
    return im.resize((256, 256), concept.RESAMPLE.LANCZOS)


def ring(color, opacity):
    im = Image.new('RGBA', (512, 512))
    ImageDraw.Draw(im).ellipse((10, 10, 501, 501), outline=concept.rgb(color)+(opacity,), width=14)
    return im.resize((256, 256), concept.RESAMPLE.LANCZOS)


def crosshair():
    im = Image.new('RGBA', (256, 256))
    d = ImageDraw.Draw(im)
    for color, width in [((12, 20, 20, 215), 12), ((255, 255, 255, 240), 5)]:
        for angle in range(0, 360, 90):
            a = math.radians(angle)
            d.line([(128+r*math.cos(a), 128+r*math.sin(a)) for r in (38, 100)],
                   fill=color, width=width)
    d.ellipse((118, 118, 138, 138), fill=(12, 20, 20, 200))
    d.ellipse((124, 124, 132, 132), fill='white')
    return im.resize((64, 64), concept.RESAMPLE.LANCZOS)


def plate(family, state='normal'):
    """Nine-slice-safe layered surfaces. Details are kept inside fixed margins."""
    square = family == 'slot'
    width, height = (128, 128) if square else (192, 112)
    s = 2
    im = Image.new('RGBA', (width*s, height*s))
    top, bottom, edge, opacity = (PRIMARY if family == 'primary' else SECONDARY)[state]
    radius = 10 if square else 12
    if family in ('panel', 'card', 'notice', 'error', 'success'):
        radius = 15 if family == 'panel' else 12
        if state == 'normal':
            top, bottom, edge, opacity = '#303C3D', '#182122', '#697871', 244
        if family in ('error', 'success'):
            edge = concept.HEALTH if family == 'error' else concept.ENERGY
            top, bottom = ('#493832', '#211E1C') if family == 'error' else ('#344138', '#1B2825')
    if family in ('field', 'slot') and state == 'normal':
        top, bottom, edge, opacity = '#25312F', '#182222', '#586B63', 239
    if family == 'field' and state == 'pressed':
        top, bottom = '#423A2C', '#1B2523'
    if family in ('field', 'slot') and state == 'active':
        top, bottom = '#494735', '#202B2C'
    # The four fixed caps contain the shadow, bevel and state corner ornaments.
    rect = (5*s, 4*s, (width-5)*s, (height-7)*s)
    mask = Image.new('L', im.size)
    ImageDraw.Draw(mask).rounded_rectangle(rect, radius*s, fill=255)
    shadow = Image.new('RGBA', im.size, (5, 10, 10, 0))
    shadow.putalpha(mask.filter(ImageFilter.GaussianBlur(2.1*s)).point(lambda a: a*95//255))
    im.alpha_composite(shadow, (0, 2*s))
    face = concept.texture(concept.grad(im.size, top, bottom), 13, 47)
    face.putalpha(mask.point(lambda a: a*opacity//255))
    im.alpha_composite(face)
    detail = Image.new('RGBA', im.size)
    d = ImageDraw.Draw(detail)
    d.rounded_rectangle(rect, radius*s, outline=edge, width=2*s if state == 'active' else s)
    inner = (rect[0]+3*s, rect[1]+3*s, rect[2]-3*s, rect[3]-3*s)
    d.rounded_rectangle(inner, (radius-3)*s, outline=(238, 241, 220, 34), width=s)
    d.line((rect[0]+radius*s, rect[1]+2*s, rect[2]-radius*s, rect[1]+2*s),
           fill=(245, 239, 211, 75 if state != 'disabled' else 25), width=s)
    d.line((rect[0]+radius*s, rect[3]-2*s, rect[2]-radius*s, rect[3]-2*s),
           fill=(7, 15, 14, 130), width=s)
    if family == 'primary' and state == 'active':
        d.line((19*s, rect[3]-3*s, (width-19)*s, rect[3]-3*s), fill='#FFE0A6', width=2*s)
    if family == 'tab':
        tab_edge = concept.AMBER if state in ('active', 'pressed') else edge
        d.line((19*s, rect[3]-3*s, (width-19)*s, rect[3]-3*s), fill=tab_edge, width=3*s)
    if family in ('panel', 'card', 'slot'):
        # Engraved corner detail entirely inside each 24px slice.
        for x, y, dx, dy in [(13, 12, 1, 1), (width-13, 12, -1, 1),
                             (13, height-15, 1, -1), (width-13, height-15, -1, -1)]:
            d.line([(x*s, (y+8*dy)*s), (x*s, y*s), ((x+8*dx)*s, y*s)],
                   fill=concept.rgb(edge)+(185 if state == 'active' else 85,), width=s)
    im.alpha_composite(detail)
    return im.resize((width, height), concept.RESAMPLE.LANCZOS)


def bar(color=None):
    """Horizontal track or fill with a fixed-width rounded cap and top facet."""
    im = Image.new('RGBA', (320, 64))
    mask = Image.new('L', im.size)
    ImageDraw.Draw(mask).rounded_rectangle((2, 2, 317, 61), 28, fill=255)
    if color:
        rgb = concept.rgb(color)
        bottom = '#' + bytes(round(v*.64) for v in rgb).hex()
        face = concept.texture(concept.grad(im.size, color, bottom), 10)
        edge = color
    else:
        face = concept.grad(im.size, '#11191A', '#25302E')
        edge = '#5B6A64'
    face.putalpha(mask)
    im.alpha_composite(face)
    d = ImageDraw.Draw(im)
    d.rounded_rectangle((2, 2, 317, 61), 28, outline=edge, width=3)
    d.line((29, 9, 290, 9), fill=(239, 233, 209, 120) if color else '#101616', width=3)
    return im.resize((160, 32), concept.RESAMPLE.LANCZOS)


def emblem():
    im = Image.new('RGBA', (512, 512))
    d = ImageDraw.Draw(im)
    gold = concept.AMBER
    d.arc((35, 35, 476, 476), 205, 335, fill=gold, width=5)
    d.arc((35, 35, 476, 476), 25, 155, fill=gold, width=5)
    d.line([(82, 300), (176, 187), (235, 253), (314, 143), (433, 300)], fill=gold, width=14, joint='curve')
    d.line([(93, 337), (175, 318), (256, 337), (339, 318), (421, 337)], fill=gold, width=8, joint='curve')
    for x in (48, 464):
        d.ellipse((x-5, 251, x+5, 261), fill=gold)
    return im.resize((256, 256), concept.RESAMPLE.LANCZOS)


def logo():
    im = Image.new('RGBA', (1024, 400))
    concept.wordmark(im, 32, 14, 1.68)
    return im


def coastal_background():
    """D01 landscape illustration with a softer atmospheric grade for menu use."""
    base = concept.coast().convert('RGB')
    # Soften the small scale grain for a quieter backdrop, then add natural haze.
    base = Image.blend(base, base.filter(ImageFilter.GaussianBlur(1.6)), .58).convert('RGBA')
    haze = Image.new('RGBA', base.size, (206, 211, 191, 0))
    strip = Image.new('L', (1, base.height))
    strip.putdata([round(30*math.exp(-((y-396)/115)**2)) for y in range(base.height)])
    haze.putalpha(strip.resize(base.size))
    base.alpha_composite(haze)
    concept.shade(base, 155, left=True)
    return base.convert('RGB')


def guid(path):
    return uuid.uuid5(uuid.NAMESPACE_URL, 'island-survival/IslandUI/Art/'+path).hex


def folder_meta(path, root):
    key = path.relative_to(root).as_posix()
    path.with_name(path.name+'.meta').write_text(
        f'fileFormatVersion: 2\nguid: {guid(key)}\nfolderAsset: yes\nDefaultImporter:\n'
        '  externalObjects: {}\n  userData:\n  assetBundleName:\n  assetBundleVariant:\n', encoding='utf-8')


def mobile_platform_settings(key, image, border, limit):
    """Compress broad artwork while keeping small glyphs, lines and lettering lossless."""
    name = Path(key).stem
    w, h = image.size
    if min(w, h) < 64 or w * h < 16384 or w % 4 or h % 4:
        return ''
    opaque = image.mode == 'RGB'
    round_face = name.startswith(('action_', 'joystick_track_', 'joystick_knob_',
                                  'stick_track_', 'stick_knob_', 'dial_'))
    if not (opaque or any(border) or round_face or name == 'island_card'):
        return ''
    # Unity TextureImporterFormat: ETC2_RGB4=45, ETC2_RGBA8=47,
    # ASTC_4x4=48, ASTC_6x6=50. Preserve alpha and the original pixel geometry.
    formats = (('Android', 45 if opaque else 47), ('iPhone', 50 if opaque else 48))
    return ''.join(f'''  - serializedVersion: 3
    buildTarget: {target}
    maxTextureSize: {limit}
    textureFormat: {fmt}
    textureCompression: 1
    compressionQuality: 100
    crunchedCompression: 0
    allowsAlphaSplitting: 0
    overridden: 1
''' for target, fmt in formats)


def texture_meta(path, root, image, border):
    key = path.relative_to(root).as_posix()
    limit = max(32, 2**math.ceil(math.log2(max(image.size))))
    alpha = int(image.mode == 'RGBA')
    left, bottom, right, top = border
    # FullRect preserves transparent gutters and slice caps; no mipmaps for screen UI.
    path.with_suffix('.png.meta').write_text(f'''fileFormatVersion: 2
 guid: {guid(key)}
 TextureImporter:
   internalIDToNameTable: []
   externalObjects: {{}}
   serializedVersion: 13
   mipmaps:
     mipMapMode: 0
     enableMipMap: 0
     sRGBTexture: 1
   isReadable: 0
   textureType: 8
   textureShape: 1
   alphaUsage: {alpha}
   alphaIsTransparency: {alpha}
   maxTextureSize: {limit}
   textureSettings:
     serializedVersion: 2
     filterMode: 1
     aniso: 1
     mipBias: 0
     wrapU: 1
     wrapV: 1
     wrapW: 1
   nPOTScale: 0
   spriteMode: 1
   spriteMeshType: 0
   spriteExtrude: 1
   spriteAlignment: 0
   spritePivot: {{x: 0.5, y: 0.5}}
   spritePixelsToUnits: 100
   spriteBorder: {{x: {left}, y: {bottom}, z: {right}, w: {top}}}
   spriteGenerateFallbackPhysicsShape: 0
   platformSettings:
   - serializedVersion: 3
     buildTarget: DefaultTexturePlatform
     maxTextureSize: {limit}
     textureFormat: -1
     textureCompression: {0 if alpha else 1}
     overridden: 0
   spriteSheet:
     serializedVersion: 2
     sprites: []
     outline: []
     physicsShape: []
     spriteID: {guid(key+'#sprite')}
     internalID: 0
     nameFileIdTable: {{}}
   userData:
   assetBundleName:
   assetBundleVariant:
'''.replace('\n ', '\n').replace('  spriteSheet:\n',
        mobile_platform_settings(key, image, border, limit) + '  spriteSheet:\n'), encoding='utf-8')


def export(root):
    root.mkdir(parents=True, exist_ok=True)
    folder_meta(root, root)
    assets = {}
    directories = set()

    def save(name, image, border=(0, 0, 0, 0)):
        path = root / (name+'.png')
        if path.parent not in directories:
            path.parent.mkdir(parents=True, exist_ok=True)
            folder_meta(path.parent, root)
            directories.add(path.parent)
        image.save(path, compress_level=3)
        texture_meta(path, root, image, border)
        assets[name] = image

    for group in GLYPHS.values():
        for name in group:
            save('Icons/'+name, glyph(name))
    for state in STATES:
        save('Controls/action_'+state, circle(state))
        save('Controls/joystick_track_'+state, joystick_track(state))
        save('Controls/joystick_knob_'+state, circle(state, knob=True))
        for family in ('primary', 'secondary', 'tab', 'field', 'slot', 'card'):
            save('Surfaces/'+family+'_'+state, plate(family, state), (24, 24, 24, 24))
    for family in ('panel', 'notice', 'error', 'success'):
        save('Surfaces/'+family, plate(family), (24, 24, 24, 24))
    save('Controls/crosshair', crosshair())
    save('Controls/cooldown_track', ring('#85928B', 120))
    save('Controls/cooldown_fill', ring(concept.AMBER, 255))
    save('Progress/track', bar(), (16, 0, 16, 0))
    for name, color in [('amber', concept.AMBER), ('health', concept.HEALTH), ('hunger', concept.HUNGER),
                        ('thirst', concept.THIRST), ('energy', concept.ENERGY), ('error', '#D78772')]:
        save('Progress/'+name, bar(color), (16, 0, 16, 0))
    # Engraved separation line and a compact ornament, both independent of text.
    divider = Image.new('RGBA', (192, 12))
    d = ImageDraw.Draw(divider)
    d.line((2, 6, 189, 6), fill=(123, 142, 131, 155), width=1)
    d.line((2, 7, 189, 7), fill=(8, 14, 14, 140), width=1)
    for x in (4, 187):
        d.polygon([(x-3, 6), (x, 3), (x+3, 6), (x, 9)], fill=concept.AMBER)
    save('Surfaces/divider', divider, (10, 0, 10, 0))
    save('Brand/emblem', emblem())
    save('Brand/logo_ru', logo())
    save('Brand/menu_coast', coastal_background())
    save('Surfaces/backdrop', concept.texture(concept.grad((512, 512), '#283432', '#101819'), 24, 39).convert('RGB'))
    return assets


def composite(im, sprite, xy, size=None):
    if size:
        sprite = sprite.resize(size, concept.RESAMPLE.LANCZOS)
    im.alpha_composite(sprite.convert('RGBA'), xy)


def sheet(title, subtitle, size):
    im = concept.texture(concept.grad(size, '#2B3836', '#121C1C'), 14, 39)
    concept.label(im, (44, 30), title, 36, concept.TEXT, True)
    concept.label(im, (46, 83), subtitle, 20, concept.MUTED)
    ImageDraw.Draw(im).line((46, 121, size[0]-46, 121), fill=concept.EDGE, width=1)
    return im


def icon_sheet(assets):
    im = sheet('Пиктограммы острова', 'Белые маски 128 × 128 · цвет задаётся в интерфейсе', (1600, 1220))
    y = 144
    names = ('Действия', 'Навигация', 'Характеристики', 'Станции и строительство')
    for title, group in zip(names, GLYPHS.values()):
        concept.label(im, (46, y), title, 25, concept.AMBER, True)
        y += 43
        for i, (name, label) in enumerate(group.items()):
            x = 46 + i % 10 * 151
            top = y + i // 10 * 111
            composite(im, tinted(assets['Icons/'+name], VITAL_COLORS.get(name, concept.TEXT)),
                      (x+44, top+2), (63, 63))
            concept.label(im, (x+75, top+81), label, 15, concept.TEXT, anchor='mm')
        y += math.ceil(len(group)/10)*111+19
    return im


def nine_slice(sprite, size, border):
    """Preview the fixed caps of the imported sprite at different aspect ratios."""
    left, bottom, right, top = border
    xs, ys = (0, left, sprite.width-right, sprite.width), (0, top, sprite.height-bottom, sprite.height)
    xd, yd = (0, left, size[0]-right, size[0]), (0, top, size[1]-bottom, size[1])
    out = Image.new('RGBA', size)
    for i in range(3):
        for j in range(3):
            w, h = xd[i+1]-xd[i], yd[j+1]-yd[j]
            if w > 0 and h > 0 and xs[i+1] > xs[i] and ys[j+1] > ys[j]:
                patch = sprite.crop((xs[i], ys[j], xs[i+1], ys[j+1]))
                out.paste(patch.resize((w, h), concept.RESAMPLE.LANCZOS), (xd[i], yd[j]))
    return out


def controls_sheet(assets):
    im = sheet('Управление и состояния', 'Раздельные спрайты фона, глифа, обода и колпачка', (1600, 1170))
    scene = ImageOps.fit(assets['Brand/menu_coast'], (1508, 740), concept.RESAMPLE.LANCZOS)
    composite(im, scene, (46, 190))
    for i, state in enumerate(STATES):
        x = 300 + 310*i
        concept.label(im, (x+78, 159), STATE_LABELS[i], 20, concept.TEXT, True, 'mm')
        fg = concept.DISABLED if state == 'disabled' else concept.AMBER if state == 'active' else concept.TEXT
        for j, (action, title) in enumerate([('attack', 'Удар'), ('jump', 'Прыжок'), ('run', 'Бег')]):
            y = 216+j*174
            diameter = (136, 112, 112)[j]
            composite(im, assets['Controls/action_'+state], (x+78-diameter//2, y), (diameter, diameter))
            glyph_size = round(diameter*.47)
            composite(im, tinted(assets['Icons/'+action], fg), (x+78-glyph_size//2, y+diameter//2-glyph_size//2), (glyph_size,)*2)
            if state == 'disabled':
                composite(im, tinted(assets['Icons/lock'], concept.DISABLED), (x+78+round(diameter*.22)-12, y+round(diameter*.73)-12), (24, 24))
            if i == 0:
                concept.label(im, (74, y+diameter//2), title, 23, concept.TEXT, True, 'lm')
        composite(im, assets['Controls/joystick_track_'+state], (x, 741), (156, 156))
        composite(im, assets['Controls/joystick_knob_'+state], (x+45, 778 if i==0 else 765), (66, 66))
    concept.label(im, (74, 813), 'Джойстик', 23, concept.TEXT, True, 'lm')
    # Show the actual separate radial sprites against a small sample action button.
    composite(im, assets['Controls/cooldown_track'], (74, 962), (80, 80))
    fill = assets['Controls/cooldown_fill'].resize((80, 80), concept.RESAMPLE.LANCZOS)
    mask = Image.new('L', fill.size)
    ImageDraw.Draw(mask).pieslice((0, 0, 79, 79), -90, 140, fill=255)
    fill.putalpha(ImageChops.multiply(fill.getchannel('A'), mask))
    composite(im, fill, (74, 962))
    concept.label(im, (176, 1002), 'Кольцо перезарядки', 22, concept.TEXT, True, 'lm')
    composite(im, assets['Controls/crosshair'], (845, 980), (44, 44))
    concept.label(im, (912, 1002), 'Прицел', 22, concept.TEXT, True, 'lm')
    concept.label(im, (46, 1128), 'Сектор кольца задаётся текущей долей перезарядки. Масштаб при касании задаётся компонентом.', 19, concept.MUTED)
    return im


def surface_sheet(assets):
    im = sheet('Фактуры и рамки', 'Составные поверхности с фиксированными краями и растягиваемой серединой', (1600, 1140))
    for i, title in enumerate(STATE_LABELS):
        concept.label(im, (405+i*300, 158), title, 20, concept.TEXT, True, 'mm')
    families = [('primary', 'Основное действие'), ('secondary', 'Второстепенное'), ('tab', 'Вкладка'),
                ('field', 'Поле ввода'), ('slot', 'Ячейка'), ('card', 'Карточка')]
    for j, (family, title) in enumerate(families):
        y = 186 + j*117
        concept.label(im, (46, y+43), title, 20, concept.TEXT, True, 'lm')
        for i, state in enumerate(STATES):
            x = 270+i*300
            size = (89, 89) if family == 'slot' else (270, 87)
            sprite = nine_slice(assets[f'Surfaces/{family}_{state}'], size, (24,)*4)
            composite(im, sprite, (x+(270-size[0])//2, y))
            color = '#1B211D' if family=='primary' and state in ('normal', 'active') else concept.DISABLED if state=='disabled' else concept.AMBER if state=='active' else concept.TEXT
            if family == 'slot':
                if state == 'disabled':
                    composite(im, tinted(assets['Icons/lock'], color), (x+117, y+25), (36, 36))
                elif state != 'normal':
                    concept.item(im, 'stone_axe', (x+135, y+44), 59)
            elif family == 'field':
                concept.label(im, (x+35, y+44), 'Имя игрока', 20, color, anchor='lm')
            else:
                concept.label(im, (x+135, y+44), 'Выбрать' if family != 'card' else 'Рецепт', 20, color, True, 'mm')
    for i, (family, title) in enumerate([('panel', 'Панель'), ('notice', 'Уведомление'), ('success', 'Готово'), ('error', 'Ошибка')]):
        x = 46+i*382
        composite(im, nine_slice(assets['Surfaces/'+family], (360, 130), (24,)*4), (x, 897))
        concept.label(im, (x+180, 960), title, 22, concept.TEXT, True, 'mm')
    composite(im, nine_slice(assets['Surfaces/divider'], (1508, 12), (10, 0, 10, 0)), (46, 1070))
    return im


def brand_sheet(assets):
    im = sheet('Фирменный знак и индикаторы', 'Самостоятельные текстуры · атмосферный фон меню и цветные полосы', (1600, 1330))
    composite(im, assets['Brand/menu_coast'], (46, 150), (1200, 675))
    composite(im, assets['Brand/logo_ru'], (76, 222), (680, 266))
    composite(im, assets['Brand/emblem'], (1280, 290), (236, 236))
    concept.label(im, (1398, 551), 'Знак', 21, concept.TEXT, True, 'mm')
    composite(im, assets['Surfaces/backdrop'], (1280, 615), (236, 164))
    concept.label(im, (1398, 800), 'Фоновая фактура', 18, concept.MUTED, anchor='mm')
    concept.label(im, (46, 870), 'Прогресс и характеристики', 25, concept.AMBER, True)
    progress_examples = [('health', 'Здоровье', 'heart', .85), ('hunger', 'Голод', 'food', .56),
                         ('thirst', 'Жажда', 'water', .68), ('energy', 'Выносливость', 'energy', .8),
                         ('amber', 'Изготовление', 'clock', .36), ('error', 'Состояние', 'warning', .2)]
    for i, (name, title, symbol, fraction) in enumerate(progress_examples):
        x, y = 46+i%2*770, 923+i//2*116
        composite(im, tinted(assets['Icons/'+symbol], VITAL_COLORS.get(symbol, concept.AMBER)), (x, y), (40, 40))
        concept.label(im, (x+55, y+20), title, 21, concept.TEXT, True, 'lm')
        concept.label(im, (x+690, y+20), f'{round(fraction*100)}%', 20, concept.TEXT, True, 'rm')
        composite(im, nine_slice(assets['Progress/track'], (690, 18), (16, 0, 16, 0)), (x, y+48))
        composite(im, nine_slice(assets['Progress/'+name], (round(690*fraction), 18), (16, 0, 16, 0)), (x, y+48))
    return im


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--assets', type=Path, default=ART)
    parser.add_argument('--previews', type=Path, default=PREVIEWS)
    args = parser.parse_args()
    assets = export(args.assets)
    args.previews.mkdir(parents=True, exist_ok=True)
    for filename, render in [('07-ui-icons.png', icon_sheet), ('08-ui-controls.png', controls_sheet),
                             ('09-ui-surfaces.png', surface_sheet), ('10-ui-brand-progress.png', brand_sheet)]:
        render(assets).convert('RGB').save(args.previews/filename, compress_level=3)
    print(f'{len(assets)} sprites; four PNG contact sheets')


if __name__ == '__main__':
    main()
