#!/usr/bin/env python3
"""D14: produce a complete contact atlas from the same surface catalog as Unity."""

import argparse
import math
import re
from pathlib import Path

from PIL import Image, ImageDraw

import author_ui_concept as concept

EDITOR = concept.ROOT / 'IslandSurvival/Assets/_Game/Editor'
ART_CODE = EDITOR.parent / 'Scripts/UI/IslandArt.cs'
CATALOG = EDITOR / 'IslandDesignCatalog.cs'
SUFFIXES = ('normal', 'pressed', 'active', 'disabled')
STATE_LABELS = ('Обычное', 'Нажатое', 'Активное', 'Недоступное')
PAGES = (
    ('43-design-foundation.png', 'Основа, главное меню и профиль', (0, 1, 2)),
    ('44-design-gameplay.png', 'Игровой интерфейс, инвентарь и крафт', (3, 4, 5)),
    ('45-design-world-system.png', 'Строительство, станции и системный интерфейс', (6, 7, 8)),
)
GROUP_LABELS = ('Основа', 'Главное меню', 'Профиль и сеть', 'Игровой HUD', 'Инвентарь',
                'Крафт', 'Строительство', 'Станции', 'Системный интерфейс')
EXTRA_GROUPS = {'Art': 'Базовые иконки и фирменная графика', 'Menu': 'Главное меню',
                'Access': 'Профиль и сеть', 'Components': 'Атлас и подсветка', 'Hud': 'Игровой HUD',
                'Inventory': 'Инвентарь', 'Craft': 'Крафт', 'Construction': 'Строительство',
                'Stations': 'Станции', 'SystemUI': 'Системный интерфейс', 'Items': 'Предметы',
                'CoastItems.png': 'Атлас предметов', 'CoastGear.png': 'Атлас экипировки'}


def catalog():
    code = ART_CODE.read_text(encoding='utf-8')
    surfaces = [part.strip() for part in re.search(r'enum ArtSurface\s*\{([^}]+)\}', code)[1].split(',')]
    families = re.findall(r'"([\w/]+)"', re.search(r'Families\s*=\s*\{(.*?)\};', code, re.S)[1])
    assert len(surfaces) == len(families) == len(set(surfaces))
    paths = dict(zip(surfaces, families))
    cutoff = surfaces.index('Panel')
    entries = []
    used = set()
    for surface, group, title in re.findall(r'new Entry\(ArtSurface\.(\w+), (\d+), "([^"]+)"\)',
                                            CATALOG.read_text(encoding='utf-8')):
        family = paths[surface]
        if family.split('/')[0] in ('Surfaces', 'Controls', 'Progress'):
            family = 'Art/' + family
        states = SUFFIXES if surfaces.index(surface) < cutoff else ('',)
        files = tuple(concept.ART / (family + ('_' + state if state else '') + '.png') for state in states)
        assert all(path.is_file() for path in files), surface
        assert not used.intersection(files), surface
        used.update(files)
        entries.append((surface, int(group), title, files))
    assert len(entries) == len(surfaces) == len({row[0] for row in entries})
    return entries, used


def sheet(title, subtitle, height):
    image = concept.texture(concept.grad((1600, height), '#354441', '#162321'), 5)
    concept.label(image, (44, 29), title, 36, bold=True)
    concept.label(image, (46, 81), subtitle, 20, concept.MUTED)
    return image.convert('RGBA')


def thumb(image, path, box):
    x, y, width, height = box
    with Image.open(path) as source:
        sprite = source.convert('RGBA')
    sprite.thumbnail((width, height), concept.RESAMPLE.LANCZOS)
    image.alpha_composite(sprite, (x + (width - sprite.width) // 2, y + (height - sprite.height) // 2))


def surfaces_sheet(entries, title, groups):
    row_height = 83
    height = 146 + sum(49 + row_height * sum(row[1] == group for row in entries) for group in groups) + 32
    image = sheet(title, 'Исходные PNG • четыре состояния действий • единые поверхности панелей и шкал', height)
    draw = ImageDraw.Draw(image)
    for i, label in enumerate(STATE_LABELS):
        concept.label(image, (390 + i * 290 + 137, 130), label, 22, concept.MUTED, True, 'mm')
    y = 147
    for group in groups:
        concept.label(image, (45, y + 15), GROUP_LABELS[group], 26, concept.AMBER, True)
        draw.line((45, y + 45, 1555, y + 45), fill='#75817A', width=1)
        y += 49
        for surface, _, label, files in (row for row in entries if row[1] == group):
            draw.rounded_rectangle((45, y + 2, 1555, y + row_height - 4), radius=9, fill='#1B2929', outline='#515F59')
            concept.label(image, (60, y + 14), label, 20, concept.TEXT, True)
            concept.label(image, (60, y + 45), surface, 15, concept.MUTED)
            for i, path in enumerate(files):
                x = 390 + i * 290
                draw.rounded_rectangle((x, y + 7, x + 274, y + row_height - 10), radius=7, fill='#46534D')
                thumb(image, path, (x + 5, y + 8, 264, row_height - 20))
            if len(files) == 1:
                concept.label(image, (704, y + row_height // 2), 'Единая поверхность', 19, concept.MUTED, anchor='lm')
            y += row_height
    return image.convert('RGB')


def extras_sheet(paths):
    columns, cell_w, cell_h = 8, 188, 132
    grouped = {folder: sorted(path for path in paths if path.relative_to(concept.ART).parts[0] == folder)
               for folder in EXTRA_GROUPS}
    assert sum(map(len, grouped.values())) == len(paths), 'Неизвестный раздел графики'
    height = 132 + sum(42 + math.ceil(len(items) / columns) * cell_h for items in grouped.values() if items) + 32
    image = sheet('Иконки, иллюстрации и предметы', 'Дополнительная графика из игровых ресурсов • исходные PNG', height)
    draw = ImageDraw.Draw(image)
    y = 132
    for folder, items in grouped.items():
        if not items:
            continue
        concept.label(image, (45, y + 4), EXTRA_GROUPS[folder], 25, concept.AMBER, True)
        y += 42
        for i, path in enumerate(items):
            x, top = 45 + i % columns * cell_w, y + i // columns * cell_h
            draw.rounded_rectangle((x, top, x + cell_w - 8, top + 101), radius=8, fill='#293837', outline='#515F59')
            thumb(image, path, (x + 4, top + 5, cell_w - 16, 92))
            name = path.stem
            size = 15
            while concept.font(size).getlength(name) > cell_w - 12 and size > 9:
                size -= 1
            concept.label(image, (x + (cell_w - 8) // 2, top + 113), name, size, concept.TEXT, anchor='mm')
        y += math.ceil(len(items) / columns) * cell_h
    return image.convert('RGB')


def generate(output):
    entries, used = catalog()
    output.mkdir(parents=True, exist_ok=True)
    for name, title, groups in PAGES:
        surfaces_sheet(entries, title, groups).save(output / name, optimize=True)
    extras = set(concept.ART.rglob('*.png')) - used
    extras_sheet(extras).save(output / '46-design-graphics.png', optimize=True)
    return len(entries), len(used), len(extras)


if __name__ == '__main__':
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--output', type=Path, default=concept.OUTPUT)
    args = parser.parse_args()
    families, states, extras = generate(args.output)
    print(f'Семейств: {families}; текстур поверхностей: {states}; дополнительных ресурсов: {extras}')
