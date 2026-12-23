#!/usr/bin/env python3
"""D13: reproduce mobile importer overrides and safe-area artwork contact sheets."""

import argparse
import math
import re
from pathlib import Path

from PIL import Image, ImageDraw

import author_ui_concept as concept
import author_ui_resources as resources
import author_gameplay_hud as hud
import author_main_menu as menu

ROOT = concept.ART
# These are illustrative pixel dimensions, with insets in top-left coordinates.
DEVICES = (
    ('Компактный экран · 16:9', (568, 320), (0, 0, 568, 320), False, 1.0),
    ('Вырез слева · 19.5:9', (1170, 540), (62, 8, 1092, 504), True, 1.4),
    ('Вырез справа · 20:9', (1200, 540), (12, 8, 1114, 504), False, .8),
    ('Планшет · 4:3', (1024, 768), (12, 12, 1000, 734), True, 1.0),
)
MOBILE_BLOCK = re.compile(r'^  - serializedVersion: 3\n    buildTarget: (Android|iPhone)\n(?:    [^\n]*\n)+', re.M)


def texture_info(path):
    text = path.with_suffix('.png.meta').read_text(encoding='utf-8')
    border = re.search(r'spriteBorder: \{x: (\d+), y: (\d+), z: (\d+), w: (\d+)\}', text)
    border = tuple(map(int, border.groups())) if border else (0,) * 4
    limit = int(re.search(r'^  maxTextureSize: (\d+)$', text, re.M)[1])
    with Image.open(path) as image:
        settings = resources.mobile_platform_settings(path.name, image, border, limit)
        size, mode = image.size, image.mode
    return text, settings, size, mode


def optimize_imports(root):
    updated = 0
    for path in sorted(root.rglob('*.png')):
        text, settings, _, _ = texture_info(path)
        if not settings:
            continue
        original = MOBILE_BLOCK.sub('', text)
        revised = original.replace('  spriteSheet:\n', settings + '  spriteSheet:\n')
        if revised == original:
            raise ValueError(f'Нет spriteSheet в {path}')
        if revised != text:
            path.with_suffix('.png.meta').write_text(revised, encoding='utf-8')
            updated += 1
    return updated


def budget(root):
    totals = dict(count=0, compressed=0, rgba=0, android=0, ios=0, alpha_saved=0)
    for path in sorted(root.rglob('*.png')):
        _, settings, (w, h), mode = texture_info(path)
        raw = w * h * 4
        totals['count'] += 1
        totals['rgba'] += raw
        if settings:
            totals['compressed'] += 1
            rgb = mode == 'RGB'
            android = math.ceil(w / 4) * math.ceil(h / 4) * (8 if rgb else 16)
            block = 6 if rgb else 4
            ios = math.ceil(w / block) * math.ceil(h / block) * 16
            if not rgb:
                totals['alpha_saved'] += raw - android
        else:
            android = ios = raw
        totals['android'] += android
        totals['ios'] += ios
    return totals


def load_art(folder):
    art = {}
    for path in (ROOT / folder).glob('*.png'):
        with Image.open(path) as image:
            art[path.stem] = image.convert('RGBA')
    return art


def show_safe(image, safe):
    image = image.convert('RGBA')
    w, h = image.size
    x, y, sw, sh = safe
    overlay = Image.new('RGBA', image.size)
    draw = ImageDraw.Draw(overlay)
    # Amber contour and darkened insets are annotations on the contact sheet.
    for r in ((0, 0, x, h), (x + sw, 0, w, h), (x, 0, x + sw, y), (x, y + sh, x + sw, h)):
        if r[2] > r[0] and r[3] > r[1]:
            draw.rectangle((r[0], r[1], r[2] - 1, r[3] - 1), fill=(15, 23, 24, 165))
    draw.rectangle((x, y, x + sw - 1, y + sh - 1), outline=(229, 181, 116, 210), width=max(1, h // 300))
    image.alpha_composite(overlay)
    return image.convert('RGB')


def contact_sheet(output):
    # Reuse the D05 and D07 original artwork with asymmetric insets and both hands.
    menu_art, hud_art = load_art('Menu'), load_art('Hud')
    sheet = concept.texture(concept.grad((1600, 2170), '#344541', '#172322'), 8)
    concept.label(sheet, (40, 30), 'Мобильный интерфейс • безопасная область', 36, bold=True)
    concept.label(sheet, (40, 80), 'Исходная графика · янтарный контур обозначает Safe Area', 22, concept.MUTED)
    concept.label(sheet, (40, 122), 'Главное меню', 24, concept.AMBER, True)
    concept.label(sheet, (815, 122), 'Игровой интерфейс', 24, concept.AMBER, True)
    row_y = 165
    for title, size, safe, mirror, scale in DEVICES:
        concept.label(sheet, (40, row_y), title, 23, bold=True)
        concept.label(sheet, (815, row_y), f'{safe[2]}×{safe[3]} · ' + ('джойстик справа' if mirror else 'джойстик слева'), 21, concept.MUTED)
        menu_scale = min(safe[2] / 1280, safe[3] / 720)
        screens = (menu.preview(menu_art, size, safe, mobile_scale=menu_scale), hud.preview(hud_art, size, mirror, scale, safe))
        for column, screen in enumerate(screens):
            screen = show_safe(screen, safe)
            screen.thumbnail((745, 402), concept.RESAMPLE.LANCZOS)
            x = 40 + column * 775 + (745 - screen.width) // 2
            sheet.paste(screen, (x, row_y + 38))
        row_y += 470
    totals = budget(ROOT)
    mib = 1024 ** 2
    concept.label(sheet, (40, 2060), f'Расчёт всех {totals["count"]} текстур, без накладных расходов и без учёта загрузки сцен', 20, concept.MUTED)
    concept.label(sheet, (40, 2100), f'RGBA32  {totals["rgba"]/mib:.1f} МиБ     Android  {totals["android"]/mib:.1f} МиБ     iOS  {totals["ios"]/mib:.1f} МиБ', 27, concept.AMBER, True)
    output.mkdir(parents=True, exist_ok=True)
    sheet.convert('RGB').save(output / '41-mobile-safe-area.png', optimize=True)


def component_sheet(output):
    samples = (
        ('Hud', 'action_normal', 'Круглая кнопка'),
        ('Hud', 'action_pressed', 'Нажатие'),
        ('Hud', 'action_active', 'Активное'),
        ('Hud', 'action_disabled', 'Недоступное'),
        ('Inventory', 'panel', 'Панель'),
        ('Access', 'island_card', 'Карточка острова'),
        ('Menu', 'wordmark', 'Логотип'),
        ('Hud', 'hud_reticle', 'Прицел'),
        ('Items', 'stone_axe', 'Предмет'),
        ('Components', 'cooldown_atlas', 'Кольцо перезарядки'),
        ('Menu', 'panorama', 'Панорама'),
        ('SystemUI', 'track', 'Тонкая шкала'),
    )
    sheet = concept.texture(concept.grad((1600, 1110), '#344541', '#172322'), 8)
    concept.label(sheet, (40, 30), 'Мобильные профили импорта', 36, bold=True)
    concept.label(sheet, (40, 80), 'PNG-оригиналы · сжатие применяется при импорте платформы в Unity', 22, concept.MUTED)
    for i, (folder, name, label) in enumerate(samples):
        x = 40 + i % 4 * 385
        y = 132 + i // 4 * 310
        path = ROOT / folder / (name + '.png')
        _, settings, _, mode = texture_info(path)
        fmt = ('ETC2 RGB4 / ASTC 6×6' if mode == 'RGB' else 'ETC2 RGBA8 / ASTC 4×4') if settings else 'Без сжатия'
        concept.label(sheet, (x, y), label, 23, bold=True)
        draw = ImageDraw.Draw(sheet)
        draw.rounded_rectangle((x, y + 38, x + 352, y + 250), radius=13, fill='#192825', outline='#63736A', width=1)
        with Image.open(path) as image:
            image = image.convert('RGBA')
            image.thumbnail((326, 190), concept.RESAMPLE.LANCZOS)
            sheet.alpha_composite(image, (x + (352 - image.width) // 2, y + 38 + (212 - image.height) // 2))
        concept.label(sheet, (x, y + 260), fmt, 19, concept.AMBER if settings else concept.MUTED)
    sheet.convert('RGB').save(output / '42-mobile-textures.png', optimize=True)


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--previews', type=Path, default=concept.OUTPUT)
    args = parser.parse_args()
    print(f'Обновлено метаданных: {optimize_imports(ROOT)}')
    print(budget(ROOT))
    contact_sheet(args.previews)
    component_sheet(args.previews)


if __name__ == '__main__':
    main()
