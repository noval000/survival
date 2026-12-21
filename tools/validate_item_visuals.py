"""Проверка ресурсов V08 без Unity. Запуск: python3 tools/validate_item_visuals.py."""
from hashlib import sha256
from io import BytesIO
from pathlib import Path
import re

from PIL import Image

from validate_game_models import (
    read_glb, validate_document_references, validate_embedded_image_signatures,
    triangle_count, validate_meta_guids,
)

ROOT = Path(__file__).resolve().parents[1]
GAME = ROOT / 'IslandSurvival/Assets/_Game'
MODELS = GAME / 'Resources/IslandItems/Models'
ICONS = GAME / 'Resources/IslandUI/Items'


def require(condition, message):
    if not condition:
        raise ValueError(message)


def main():
    catalog = (GAME / 'Scripts/Player/ItemCatalog.cs').read_text()
    ids = re.findall(r'new ItemDefinition\("([a-z0-9_]+)"', catalog)
    enum = (GAME / 'Scripts/Player/ResourceNode.cs').read_text()
    kinds = re.search(r'enum ResourceKind\s*\{([^}]+)\}', enum).group(1).split(',')
    require(len(ids) == len(set(ids)) == len(kinds), 'Каталог и перечисление расходятся')
    require(set(ids) == {p.stem for p in MODELS.glob('*.glb')}, 'Неполный комплект моделей')
    require(set(ids) == {p.stem for p in ICONS.glob('*.png')}, 'Неполный комплект иконок')
    digests = set()
    total_triangles = 0
    max_triangles = 0
    for item in ids:
        icon = ICONS / (item + '.png')
        with Image.open(icon) as image:
            require(image.mode == 'RGBA' and image.size == (128, 128), f'Размер/альфа иконки: {item}')
            alpha = image.getchannel('A')
            box = alpha.getbbox()
            require(box and box[0] > 0 and box[1] > 0 and box[2] < 128 and box[3] < 128,
                    f'Нет видимого предмета или полей: {item}')
            require(max(box[2]-box[0], box[3]-box[1]) >= 100, f'Мелкое изображение: {item}')
            require(sum(alpha.histogram()[128:]) >= 350, f'Неполный силуэт: {item}')
        digests.add(sha256(icon.read_bytes()).digest())
        path = MODELS / (item + '.glb')
        doc, binary = read_glb(path)
        validate_document_references(path, doc)
        validate_embedded_image_signatures(path, doc, binary)
        count = triangle_count(path, doc, binary)
        total_triangles += count
        max_triangles = max(max_triangles, count)
        require(count <= 4000, f'Превышен бюджет меша: {item}')
        require(len(doc['meshes']) == 1 and len(doc['meshes'][0]['primitives']) == 1 and len(doc['materials']) == 1,
                f'Лишние вызовы отрисовки: {item}')
        pbr = doc['materials'][0]['pbrMetallicRoughness']
        require('baseColorTexture' in pbr and 'metallicRoughnessTexture' in pbr, f'Нет PBR-карт: {item}')
        bounds = doc['accessors'][doc['meshes'][0]['primitives'][0]['attributes']['POSITION']]
        require(all(hi-lo > .0001 for lo,hi in zip(bounds['min'], bounds['max'])), f'Плоский меш: {item}')
        for entry in doc['images']:
            view = doc['bufferViews'][entry['bufferView']]
            offset = view.get('byteOffset', 0)
            with Image.open(BytesIO(binary[offset:offset+view['byteLength']])) as image:
                require(max(image.size) <= 512, f'Крупная текстура: {item}')
        for asset in (icon, path):
            require(Path(str(asset)+'.meta').is_file(), f'Нет метаданных: {asset.name}')
        print(f'{item}: {count} треугольников, {path.stat().st_size} байт, иконка 128×128')
    require(len(digests) == len(ids), 'Повторяющиеся иконки')
    for folder in (MODELS.parent, MODELS, ICONS):
        require(Path(str(folder)+'.meta').is_file(), f'Нет метаданных: {folder}')
    guids = validate_meta_guids(list((ROOT/'IslandSurvival/Assets').rglob('*.meta')))
    print(f'Проверено предметов: {len(ids)}, треугольников: {total_triangles}, максимум: {max_triangles}, GUID: {len(guids)}')


if __name__ == '__main__':
    main()
