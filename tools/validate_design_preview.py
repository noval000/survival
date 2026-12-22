#!/usr/bin/env python3
"""D14: verify surface coverage, menu routes, asset atlas and acceptance checklist."""

import re
import tempfile
from pathlib import Path

from PIL import Image

import author_design_preview as preview
from validate_ui_resources import verify_project_guids


def coverage():
    entries, used = preview.catalog()
    root = preview.concept.ART
    all_assets = set(root.rglob('*.png'))
    assert used <= all_assets
    groups = {group for _, group, _, _ in entries}
    assert groups == set(range(len(preview.GROUP_LABELS)))
    interactive = sum(len(files) == 4 for _, _, _, files in entries)
    assert interactive == 31 and len(entries) == 86
    assert len(used) == 179 and len(all_assets) == 379
    for surface, _, _, files in entries:
        assert len(files) in (1, 4), surface
        for path in files:
            assert path.with_suffix('.png.meta').is_file(), path
            with Image.open(path) as image:
                image.verify()
    for path in all_assets - used:
        assert path.with_suffix('.png.meta').is_file(), path
        with Image.open(path) as image:
            image.verify()
    return len(entries), interactive, len(all_assets)


def editor_routes():
    code = (preview.EDITOR / 'IslandDesignPreview.cs').read_text(encoding='utf-8')
    registered = set()
    for file in preview.EDITOR.glob('*.cs'):
        registered.update(re.findall(r'\[MenuItem\("Island Survival/([^"\n]+)"', file.read_text(encoding='utf-8')))
    table = re.search(r'Sections\s*=\s*\{(.*?)\};', code, re.S)[1]
    routes = re.findall(r'"((?:Предпросмотр|Проверить) [^"]+)"', table)
    assert len(routes) == len(set(routes)) == 22
    assert set(routes) <= registered, set(routes) - registered
    assert sum(route.startswith('Предпросмотр ') for route in routes) == 7
    assert 'EditorApplication.ExecuteMenuItem("Island Survival/" + name)' in code
    assert 'IslandDesignCatalog.CheckCoverage();' in code and 'IslandThemeChecks.CheckTheme();' in code
    assert 'IslandArt.DrawStill(sample, entry.Surface, state)' in code
    assert 'EditorApplication.isPlayingOrWillChangePlaymode' in code
    assert 'Directory.GetFiles(Root, "*.png", SearchOption.AllDirectories)' in code
    assert 'AssetDatabase.LoadAssetAtPath<Texture2D>' in code
    assert 'OnProjectChange() => RefreshAssets()' in code
    page_size = int(re.search(r'PageSize = (\d+);', code)[1])
    paths = sorted(preview.concept.ART.rglob('*.png'))
    groups = {path.relative_to(preview.concept.ART).parts[0] for path in paths}
    cases = 0
    for group in ('', *sorted(groups)):
        for query in ('', 'action', 'normal', 'stone', 'нет-ресурса'):
            filtered = [path for path in paths if (not group or path.relative_to(preview.concept.ART).parts[0] == group)
                        and query in str(path.relative_to(preview.concept.ART)).lower()]
            pages = max(1, (len(filtered) + page_size - 1) // page_size)
            drawn = []
            for page in range(pages):
                end = min((page + 1) * page_size, len(filtered))
                for i in range(page * page_size, end, 4):
                    drawn.extend(filtered[i:min(i + 4, end)])
            assert drawn == filtered, (group, query)
            cases += 1
    return len(routes), cases


def acceptance():
    path = preview.concept.ROOT / 'docs/design/UI_ACCEPTANCE.md'
    text = path.read_text(encoding='utf-8')
    ids = re.findall(r'^- \[ \] ([A-H]\d\d) ', text, re.M)
    assert len(ids) == len(set(ids)) and set(item[0] for item in ids) == set('ABCDEFGH')
    assert len(ids) >= 30
    for link in re.findall(r'\]\(([^)]+)\)', text):
        assert (path.parent / link).is_file(), link
    assert '379 игровых PNG' in text and '179 — поверхности и 200' in text
    assert '31 интерактивного семейства' in text and '55 остальных' in text
    return len(ids)


def reproducible():
    names = [name for name, _, _ in preview.PAGES] + ['46-design-graphics.png']
    with tempfile.TemporaryDirectory() as temp:
        output = Path(temp)
        preview.generate(output)
        for name in names:
            actual = preview.concept.OUTPUT / name
            with Image.open(actual) as image:
                assert image.mode == 'RGB' and image.width == 1600 and image.height > 1000, name
                image.verify()
            assert actual.read_bytes() == (output / name).read_bytes(), name
    return len(names)


if __name__ == '__main__':
    print('Семейства, интерактивные, PNG:', coverage(), flush=True)
    print('Команды, варианты фильтрации и страниц:', editor_routes(), flush=True)
    print('Пункты приёмки:', acceptance(), flush=True)
    print('GUID:', verify_project_guids(), flush=True)
    print('Воспроизведённые контактные листы:', reproducible(), flush=True)
