#!/usr/bin/env python3
"""D04: render the transient amber light and a contact sheet of motion samples."""
import argparse
import math
from pathlib import Path

from PIL import Image, ImageOps

import author_ui_components as components
import author_ui_concept as concept
import author_ui_resources as resources

PRESS, RELEASE, ENTER, EXIT, FEEDBACK = .08, .15, .19, .14, .75
PRESS_SCALE = .92


def ease(value):
    t = max(0., min(1., value))
    return t * t * (3 - 2 * t)


def pulse(elapsed):
    return 1 - ease(elapsed / FEEDBACK)


def sheen():
    # Narrow warm highlight: broad transparent shoulders, a soft central
    # reflection, and a fine upper glint. Straight-alpha texture, no mipmaps.
    w, h = 192, 32
    im = Image.new("RGBA", (w, h))
    pixels = []
    for y in range(h):
        v = y / (h - 1)
        for x in range(w):
            u = x / (w - 1)
            envelope = math.sin(math.pi * u) ** 1.65 * math.sin(math.pi * v)
            broad = .40 * math.exp(-((v - .32) / .31) ** 2)
            glint = .58 * math.exp(-((v - .23) / .085) ** 2)
            alpha = round(220 * envelope * (broad + glint))
            pixels.append((255, 202, 132, alpha))
    im.putdata(pixels)
    return im


def faded(im, alpha):
    result = im.copy()
    result.putalpha(im.getchannel("A").point(lambda v: round(v * alpha)))
    return result


def highlight(im, texture, x, y, w, h, strength):
    inset = round(h * .12)
    if strength > 0 and w > 2 * inset:
        resources.composite(im, faded(texture, strength), (x + inset, y + inset),
                            (w - 2 * inset, max(1, round(h * .17))))


def render(output, texture):
    im = resources.sheet("Пластика интерфейса", "Кадры расчётных анимаций · графика игры · не скриншоты Unity", (1600, 1150))
    left, top, col, gap = 45, 154, 285, 20
    scene = components.load("Brand/menu_coast")
    times = (0, .04, .08, .12, .23)
    for i, t in enumerate(times):
        x = left + i * (col + gap)
        concept.label(im, (x + col // 2, top), f"{round(t * 1000)} мс", 20, concept.MUTED, True, 'mm')
        sample = ImageOps.fit(scene, (col, 170), concept.RESAMPLE.LANCZOS)
        resources.composite(im, sample, (x, top + 23))
        press = ease(t / PRESS) * (1 - ease((t - PRESS) / RELEASE))
        diameter = round(118 * (1 - (1 - PRESS_SCALE) * press))
        state = "pressed" if 0 < t <= PRESS else "normal"
        components.action(im, state, (x + (col - diameter) // 2, top + 23 + (170 - diameter) // 2), diameter)
        width, height = round(250 * diameter / 118), round(58 * diameter / 118)
        components.button(im, "primary", state, (x + (col - width) // 2, top + 211 + (58 - height) // 2),
                          (width, height), "Играть", "play")

    top = 453
    concept.label(im, (left, top), "Появление и закрытие экрана Canvas", 25, concept.TEXT, True)
    window_samples = [(0, "0 мс"), (ENTER / 2, "95 мс"), (ENTER, "190 мс"), (.50 + EXIT / 2, "70 мс закрытия"), (.50 + EXIT, "140 мс закрытия")]
    for i, (t, heading) in enumerate(window_samples):
        x = left + i * (col + gap)
        concept.label(im, (x + col // 2, top + 46), heading, 18, concept.MUTED, anchor='mm')
        resources.composite(im, ImageOps.fit(scene, (col, 156), concept.RESAMPLE.LANCZOS), (x, top + 64))
        alpha = ease(t / ENTER) * (1 - ease((t - .50) / EXIT))
        layer = Image.new('RGBA', (col, 156))
        components.plate(layer, "panel", None, (21, 12), (col - 42, 132))
        concept.label(layer, (col // 2, 34), "Профиль", 22, concept.AMBER, True, 'mm')
        components.button(layer, "secondary", "normal", (32, 54), (col - 64, 36), "Войти")
        components.button(layer, "secondary", "normal", (32, 94), (col - 64, 36), "Назад")
        im.alpha_composite(faded(layer, alpha), (x, top + 64))

    top = 710
    concept.label(im, (left, top), "Выбор, прогресс и обратная связь", 25, concept.TEXT, True)
    for i, fraction in enumerate((0., .25, .5, .75, 1.)):
        x = left + i * (col + gap)
        concept.label(im, (x + col // 2, top + 46), f"{round(fraction * 750)} мс", 18, concept.MUTED, anchor='mm')
        components.plate(im, "slot", "active", (x + 14, top + 65), (84, 84))
        components.icon(im, "bag", (x + 34, top + 84), 44, concept.TEXT)
        highlight(im, texture, x+14, top+65, 84, 84, pulse(fraction * FEEDBACK))
        components.button(im, "tab", "active", (x + 110, top + 83), (161, 52), "Крафт")
        highlight(im, texture, x+110, top+83, 161, 52, pulse(fraction * FEEDBACK))
        components.progress(im, (x + 8, top + 170), (col - 16, 15), .8 - .45 * ease(fraction), "health")
        components.progress(im, (x + 8, top + 199), (col - 16, 15), ease(fraction), "amber")
        components.plate(im, "success", None, (x+8, top+230), (col-16, 65))
        concept.label(im, (x + col // 2, top + 262), "+5  Дерево", 20, concept.TEXT, True, 'mm')
        highlight(im, texture, x+8, top+230, col-16, 65, pulse(fraction * FEEDBACK))
        components.plate(im, "error", None, (x+8, top+306), (col-16, 65))
        concept.label(im, (x + col // 2, top + 338), "Нет места", 20, concept.TEXT, True, 'mm')
        highlight(im, texture, x+8, top+306, col-16, 65, pulse(fraction * FEEDBACK))
    im.convert("RGB").save(output / "13-ui-motion.png", compress_level=6)


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--assets", type=Path, default=components.COMPONENTS)
    parser.add_argument("--previews", type=Path, default=concept.OUTPUT)
    args = parser.parse_args()
    args.assets.mkdir(parents=True, exist_ok=True)
    args.previews.mkdir(parents=True, exist_ok=True)
    texture = sheen()
    path = args.assets / "feedback_sheen.png"
    texture.save(path, compress_level=6)
    resources.texture_meta(path, args.assets.parent, texture, (0, 0, 0, 0))
    render(args.previews, texture)


if __name__ == "__main__":
    main()
