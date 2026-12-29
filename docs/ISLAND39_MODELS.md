# Остров 39 · модели, экспедиции и проверка игры

Для запуска **Meshy не нужен**. В игре есть 22 прежних модели предметов в GLB и новый набор из 44 сеток, включая отдельные руки и ноги персонажей. Всего у 28 предметов есть модель. Новые сетки рассчитаны на телефоны, используют цвет вершин и общий материал. Весь новый набор содержит 43 680 треугольников. Больше всего от детальной ручной замены выиграют лицо и одежда NPC, перчатка и оружие перед камерой. После них стоит доработать крупные объекты, которые игрок видит вблизи.

## Как поставить свою модель

1. Скопируйте описание из нужной строки ниже и добавьте к нему общий текст. Для каждого объекта делайте отдельный экспорт.

   > Original realistic coastal survival game asset for mobile. Weathered materials with salt marks, small chips and believable use, muted natural colors, physically based textures, clean silhouette, real-world proportions. One isolated object, efficient topology, single non-overlapping UV atlas, baked normal and ambient occlusion, no baked directional light, no backdrop, no plinth, no lettering or brand logos.

2. Экспортируйте GLB со встроенными текстурами. Практичный бюджет для одного персонажа — до 12 тысяч треугольников, крупного объекта — до 6 тысяч, предмета в руке — до 3 тысяч, небольшого лута — до 800. Начните с текстур 1024² для крупных объектов и 512² для предметов. Размеры задавайте в метрах. В Unity вверх смотрит +Y, вперёд +Z. Для стоящих объектов начало координат по центру у земли.
3. Откройте в Unity проект **IslandSurvival**. Создайте папку `Assets/_Game/Resources/Island39/Overrides/` и положите туда файл с именем из таблицы. Путь от корня репозитория для первого примера — `IslandSurvival/Assets/_Game/Resources/Island39/Overrides/raider.glb`. Важны регистр, нижние подчёркивания и отсутствие суффиксов вроде `(1)`. Существующие файлы и их .meta сохраните.
4. После импорта проверьте, что Unity видит в файле объект с рендерером и материалами URP. Если нужен другой масштаб, поворот, анимация или перестановка суставов, храните исходный GLB **вне Resources**, например в `Assets/_Game/Models/Artist/`. Соберите Prefab с нужной иерархией и положите в Overrides файл с тем же именем и расширением `.prefab`. Используйте ровно один файл на ключ. Для предметов нужен MeshFilter с MeshRenderer. Отключите физику, свои коллайдеры и перемещение корня анимацией.
5. Перезапустите Play Mode. Убирая замену через окно Project, вы возвращаете встроенную модель. Проверяйте и предмет на земле, и вид в руках. Для устанавливаемого стола и кузницы замена имеет приоритет над прежними уровнями детализации сцены. Иконки инвентаря, изображение в панели экипировки и вручную поставленные в редакторе статичные объекты сохраняют свои изображения и привязки. Стены, пол, дверные проёмы, двери и крыша собираются из деталей кодом HouseBuilder и не требуют GLB. Файлы `FieldModels.bytes`, `CoastGround.bytes` и сгенерированную сцену редактировать для этого не нужно.

## Персонажи и экипировка

Для анимированного NPC удобнее сделать Prefab. У моделей `raider` и `traveller` скрипт может вращать прямых потомков корня с именами `raider_armL`, `raider_armR`, `raider_legL`, `raider_legR`. Под каждой ногой находится соответственно `raider_shinL` или `raider_shinR`. Замените префикс на `traveller` для путника или `survivor` для сетевого игрока. Точки вращения находятся в плечах, бёдрах и коленях. Монолитная модель NPC без суставов будет перемещаться без шагов, если не настроить собственный Animator. Для игрока все шесть суставов обязательны, при их отсутствии используется встроенная модель. Высота 1,8 м.

| Имя в Overrides | Для чего | Текст для Meshy |
|---|---|---|
| raider.glb | Враждебный мародёр | Adult coastal scavenger, tense athletic silhouette, weather-beaten face, rust-red hooded canvas jacket, patched chest harness, faded charcoal work trousers, leather boots, empty hands, relaxed A-pose, full body |
| traveller.glb | Мирный путник | Adult island forager with a calm face and short beard, olive waxed jacket, tan canvas trousers, knit beanie, scuffed brown hiking shoes, empty hands, relaxed A-pose, full body |
| survivor.glb | Игрок в сети | Adult castaway, lean natural proportions, plain close-fitting slate jersey and rugged dark work pants, simple shoes, no accessories, relaxed A-pose, full figure ready for separate gear |
| gloved_hand.glb | Кисть от первого лица | Single right hand in a worn brown fingerless leather glove, natural curled fingers gripping an empty cylindrical space, stitched knuckles, short wrist cuff, no object in palm |
| cloth_cap.glb | Голова | Single dark olive ribbed wool watch cap, rolled brim, worn knit |
| cloth_jacket.glb | Торс | Fitted sleeveless brown waxed canvas outer vest, folded collar, reinforced shoulders and stitched pockets, hollow arm holes |
| cloth_pants.glb | Одна штанина | One khaki cargo trouser leg segment from hip to knee, large pocket, faded canvas, no body |
| cloth_boots.glb | Один ботинок с голенью | One dark leather field boot and gaiter below knee, deep tread, worn laces, toe forward |
| small_pack.glb | Малый рюкзак | Small faded canvas daypack, single leather flap and simple shoulder straps |
| medium_pack.glb | Средний рюкзак | Olive field rucksack, two side pockets and reinforced bottom |
| large_pack.glb | Большой рюкзак | Large canvas expedition rucksack, external dull aluminium frame and paired pouches |
| hiking_pack.glb | Походный рюкзак | Tall technical hiking pack with compression straps, muted ochre rain flap, rolled sleeping mat |

У перчатки точка привязки у запястья. Штанина крепится у бедра, ботинок с голенью у колена. Каждый из этих двух файлов используется дважды. Для шапки, жилета и рюкзака привязка по центру модели.

## Локации, обыск и новые предметы

| Имя в Overrides | Объект | Текст для Meshy |
|---|---|---|
| supply_crate.glb | Ящик | Closed one metre wide ship cargo crate, sun-bleached rough pine slats, two rusted iron straps, metal latches, chipped edges |
| scrap_heap.glb | Мусор | Compact waist high single heap of weathered sheet metal, rusty dented drum, coils of old cable and a broken timber pallet, open silhouette |
| field_pack.glb | Рюкзак с добычей | Heavy abandoned ochre canvas backpack slumped on the ground, folded top, dark webbing, dirty seams, visible side pocket |
| coastal_wreck.glb | Обломки лодки | Broken wooden fishing skiff hull, 4.5 m long, collapsed bow, exposed oak ribs, chipped teal paint, no water |
| forest_camp.glb | Охотничий лагерь | Three metre canvas A-frame hunting tent, timber ridge pole, loose khaki tarp, open entrance facing forward, empty walkable centre |
| mountain_lookout.glb | Смотровая вышка | Four-post old timber lookout tower with braced 2.6 m square base, rough plank observation deck at 4 m and broken railing |
| dry_ruins.glb | Руины | Single 4.2 m wide fragment of abandoned coastal masonry wall, exposed bricks, cracked plaster and missing courses |
| marsh_shack.glb | Болотная хижина | Compact 3.4 by 2.7 m weathered plank fishing shack on short stilts, patched corrugated iron roof and shuttered window |
| scrap.glb | Лом | Short pile of bent rusty steel offcuts, pitted faces, layered sharp silhouette |
| webbing.glb | Стропа | Coiled olive textile luggage strap with a dull metal buckle, thick woven edges |
| ferrule.glb | Втулка | Short hollow tarnished bronze machine sleeve, visible inner bore and scuffed rim |
| cudgel.glb | Дубинка | Worn driftwood club game prop, knotted pale oak grain and olive cloth grip, upright |
| cleaver.glb | Тесак | Old heavy coastal butcher cleaver game prop, broad dark mottled blade, scratched wooden handle and worn leather loop, upright |
| harpoon.glb | Гарпун | Long antique hand-held fishing harpoon game prop, weathered ash shaft, salt-stained iron head, bound grip, upright |

## Предметы с готовыми GLB

Оригиналы находятся в `IslandSurvival/Assets/_Game/Resources/IslandItems/Models/`. Эти файлы можно оставить. Для улучшенной версии используйте тот же каталог Overrides, что и выше.

| Имя в Overrides | Текст для Meshy |
|---|---|
| wood.glb | Short bundle of cut fir logs with rings, rough bark and two pieces of rope |
| stone.glb | Cluster of chipped grey granite rocks with fine quartz veins |
| iron_ore.glb | Angular iron ore chunk, reddish earthy crust, exposed dark metallic inclusions |
| metal.glb | Stack of dull rough cast iron ingots, cold hammer marks |
| charcoal.glb | Cluster of black charcoal with fractured wood fibres and ash |
| berries.glb | Small bunch of fresh dark red wild berries with two green leaves |
| cooked_berries.glb | Small unglazed clay cup of dark red stewed berries |
| drinking_water.glb | Reused scratched steel field canteen with a blue enamel stripe |
| bandage.glb | Compact roll of off-white clean cotton gauze with a loose folded end |
| stone_axe.glb | Primitive stone axe game prop, dark flaked rock, bent wood haft, fibre binding, upright |
| stone_pickaxe.glb | Rustic stone mining pick game prop, chipped slate head and worn oak handle, upright |
| building_hammer.glb | Chunky carpenter mallet with battered square wood head and leather grip, upright |
| wooden_spear.glb | Long wooden fishing spear game prop, tapered grain, wrapped hand grip, upright |
| wooden_storage.glb | Low lockable timber storage chest with steel corner guards and hinged lid |
| claim_core.glb | Compact heavy weathered settlement strongbox with a brass shield emblem |
| lockpick.glb | Tiny worn steel locksmith tool game token with a dark leather pouch |
| research_table.glb | Old carpenter research desk with rolled maps, brass lens, small drawers and a weathered plank worktop |
| weapon_forge.glb | Coastal village blacksmith workstation, squat brick hearth, old anvil and worn stone plinth |
| furnace.glb | Rough round stone smelting oven with a soot-black arch and terracotta lining |
| sleeping_bag.glb | Unrolled olive quilted sleeping bag, flattened hood, folded edge and zipper |
| raid_grenade.glb | Inert fictional dark olive metal game collectible with contrasting worn paint, sealed shell, no markings or interior |
| raid_charge.glb | Inert fictional sealed rectangular canvas game prop with orange identification stripe, exterior only |

## Как играть и проверять

- Откройте главное меню. «Новый матч» открывает существующий общий сервер «Остров 39» и переход в локальную сеть. Для общего сервера нужен вход. Адрес и статус берутся из действующей конфигурации.
- Для быстрого просмотра выберите «Песочница» без подключения к сети. В крафте открыт «Каталог». Выдайте предмет, выбросьте его, подойдите и нажмите на название справа. Установите стол и кузницу, попробуйте строить без материалов. Выйдите в меню и откройте песочницу повторно. Проверьте отдельно, что обычная одиночная игра сохранила свой инвентарь. Данные песочницы хранятся в `Application.persistentDataPath/island39-workshop`. Удаление данных приложения может удалить этот мир.
- На большой карте коснитесь точки для метки. Повторное касание убирает её. Шестая метка заменяет самую старую. Открытые места появляются при приближении. У лодки, вышки и руин есть враждебные мародёры. В лагере и у хижины путники убегают при ударе. После гибели NPC остаётся рюкзак.
- В одиночной игре ящик даёт две втулки и две стропы, куча мусора — четыре лома и шесть металла. Время пополнения составляет 20 и 15 минут соответственно. Рюкзак мародёра содержит две стропы и втулку, путника — две стропы и два бинта. В сети каждый контейнер выдаёт одну общую стопку под контролем ведущего. На враждебных точках встречаются втулки, на мирных — стропы, в мусоре — лом.
- В обычной игре каждое исследование у стола стоит 50 дерева и 25 камня. Сделайте дубинку, отмените заказ и сверьте остаток. У кузницы проверьте два других рецепта. Гарпун работает в ближнем бою.
- Разложите спальник, погибните и выберите возрождение на нём. Повторное использование открывается через 5 минут. Случайная точка выбирается на сухой пологой поверхности, при неудаче используется стартовая площадка.

| Оружие | Где изготовить | Дерево | Камень | Металл | Компоненты | Время | Базовый урон |
|---|---|---:|---:|---:|---|---:|---:|
| Дубинка | Вручную | 55 | 10 | 0 | 2 стропы | 12 с | 22 |
| Тесак | Кузница | 15 | 0 | 12 | 4 лома | 24 с | 34 |
| Гарпун | Кузница | 65 | 0 | 20 | 3 втулки | 35 с | 42 |

## Проверки перед сетевой игрой

В редакторе вне Play Mode запустите **Island Survival → Проверить экспедиции**. Команда создаёт временный инвентарь и проверяет модели, исследование, откат при отказе записи и бесплатный крафт. Проверка не требует изменения сцены. Далее нужны Play Mode и тест на телефонах. Проверьте отражения на среднем или высоком качестве с включёнными отражениями в реальном времени. На низком качестве вода использует приближённое отражение неба.

Обновите клиент, Unity-хост и Python-сервис сохранений согласованно. Новые идентификаторы предметов занимают номера 22–27. Перед обновлением сделайте резервную копию мира. На двух клиентах проверьте одновременный подбор одного рюкзака, перезапуск сервера до пополнения ящика и смерть игрока рядом с лагерем. Выдача одного и того же предмета обоим клиентам недопустима.

Исходники сеток и покрытий лежат в `tools/author_field_models.py` и `tools/author_ground.py`. Для пересборки нужен NumPy, для запуска игры он не нужен. Проверки формата ресурсов запускаются из корня репозитория командой `python3 -m unittest discover -s tests -p test_field_content.py`.
