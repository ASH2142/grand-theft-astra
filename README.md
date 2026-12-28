# Grand Theft Astra

Игра в духе GTA эпохи PS2 про Менделеевск: ходьба, угон машин, город по реальной карте. Работает в браузере на компьютере и на телефоне.

Играть: https://ash2142.github.io/astra-theft-auto/

## Как открыть

1. Откройте папку `asstra` в Unity 6000.5.1f1 с модулем WebGL.
2. Откройте сцену `Assets/Scenes/SampleScene.unity`.
3. Запустите `Tools → Mendeleevsk → Build Entrance`. Команда построит город: его сетка весит около 290 МБ и в репозиторий не входит. До этого города в сцене не видно.
4. Веб-сборка: `Tools → Mendeleevsk → Build Web`, результат появится в `asstra/WebRelease`.

## Радио

Песни в репозитории нет, поэтому радио всегда выключено. Чтобы оно заиграло, положите свой файл в `asstra/Assets/MendeleevHero/Resources/Radio.mp3`.

## Что где лежит

- `asstra/Assets/MendeleevHero` — герой, управление, вождение, радио и звуки.
- `asstra/Assets/Highway/Editor` — генератор города.
- `asstra/Assets/WebGLTemplates/Street` — веб-страница и сенсорные кнопки.
- `Street/town.py` — переводит карту в координаты игры, `Street/street.py` — модели для Blender.
- `V2` — модель героя.

## Карта

Данные карты © участники OpenStreetMap, лицензия ODbL: https://www.openstreetmap.org/copyright. Они лежат в `Street/osm.json` и `asstra/Assets/Highway/Editor/Town.txt`.

Шрифт Inter © The Inter Project Authors, лицензия в `licenses/Inter-LICENSE.txt`.
