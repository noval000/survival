#!/usr/bin/env python3
"""Static D04 asset and curve validation; Unity checks are in IslandMotionPreview."""
import math
import re
from pathlib import Path

from PIL import Image

import author_ui_motion as motion
import author_ui_components as components
import author_ui_concept as concept
from validate_ui_resources import verify_project_guids


def validate_curves():
    source = (concept.ROOT / 'IslandSurvival/Assets/_Game/Scripts/UI/IslandMotion.cs').read_text()
    for name, value in (
        ('PressDuration', motion.PRESS), ('ReleaseDuration', motion.RELEASE),
        ('EnterDuration', motion.ENTER), ('ExitDuration', motion.EXIT),
        ('FeedbackDuration', motion.FEEDBACK), ('PressScale', motion.PRESS_SCALE),
    ):
        match = re.search(rf'const float {name} = ([.0-9]+)f;', source)
        assert match and math.isclose(float(match[1]), value), name
    samples = [motion.ease(i / 1000) for i in range(1001)]
    assert samples[0] == 0 and samples[-1] == 1
    assert all(0 <= a <= b <= 1 for a, b in zip(samples, samples[1:]))
    assert motion.ease(-1) == 0 and motion.ease(2) == 1
    assert motion.pulse(0) == 1 and motion.pulse(motion.FEEDBACK) == 0
    assert all(motion.pulse(i / 1000) >= motion.pulse((i + 1) / 1000) for i in range(750))
    # A release at any point in the press must start at the current scale.
    for i in range(81):
        held = i / 1000
        pressed = 1 - (1 - motion.PRESS_SCALE) * motion.ease(held / motion.PRESS)
        release = [pressed + (1 - pressed) * motion.ease(t / 1000 / motion.RELEASE)
                   for t in range(151)]
        assert release[0] == pressed and math.isclose(release[-1], 1)
        assert all(motion.PRESS_SCALE <= a <= b <= 1 for a, b in zip(release, release[1:]))
    # A meter filter must converge identically for equal elapsed time at
    # supported frame rates, and never overshoot the actual target.
    values = []
    for fps in (30, 60, 120):
        value, target = .25, .75
        for _ in range(fps // 2):
            value += (target - value) * (1 - math.exp(-1 / fps / .065))
            assert .25 <= value <= target
        values.append(value)
    assert max(values) - min(values) < 1e-10
    return len(samples), 81, len(values)


def validate_texture():
    path = components.COMPONENTS / 'feedback_sheen.png'
    with Image.open(path) as image:
        image.verify()
    with Image.open(path) as image:
        assert image.mode == 'RGBA' and image.size == (192, 32)
        assert image.tobytes() == motion.sheen().tobytes()
        alpha = image.getchannel('A')
        w, h = image.size
        assert all(alpha.getpixel((x, y)) == 0 for x in range(w) for y in (0, h-1))
        assert all(alpha.getpixel((x, y)) == 0 for y in range(h) for x in (0, w-1))
        assert alpha.getextrema()[1] > 100
    meta = path.with_suffix('.png.meta').read_text()
    for key, value in [('textureType', 8), ('spriteMode', 1), ('spriteMeshType', 0),
                       ('enableMipMap', 0), ('isReadable', 0), ('alphaIsTransparency', 1),
                       ('textureCompression', 0), ('wrapU', 1), ('wrapV', 1)]:
        assert re.search(rf'^\s+{key}: {value}$', meta, re.M), key
    with Image.open(concept.OUTPUT / '13-ui-motion.png') as image:
        assert image.size == (1600, 1150) and image.mode == 'RGB'
        image.verify()
    return path.stat().st_size


def main():
    samples, reversals, rates = validate_curves()
    size = validate_texture()
    guids = verify_project_guids()
    print(f'{samples} отсчётов кривой, {reversals} прерываний нажатия, {rates} частоты кадров; '
          f'текстура {size} байт, контактный лист, {guids} уникальных GUID Unity.')


if __name__ == '__main__':
    main()
