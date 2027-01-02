# PrivetSergey

Проект на Unity 2022.3.62f2 и C#. Разработка ведётся на macOS, целевые устройства — мобильные, с поворотом экрана в обе альбомные ориентации.

## Этап A · Шаг 01. Каркас боевой сцены

[Battle](Assets/Scenes/Battle.unity) стоит первой в Build Settings. В редакторе Play запускает открытую сцену. Если открыта [SampleScene](Assets/Scenes/SampleScene.unity), сначала открой Battle двойным щелчком в окне Project. Исходная SampleScene сохранена второй в списке сборки.

- `GameRoot` и `Battlefield` — пустые объекты для будущих систем и поля.
- `CameraRoot` содержит ортографическую камеру с AudioListener. В `Lighting` находится направленный источник света.
- `BattleCanvas` масштабируется от 1920 × 1080. [SafeAreaFitter](Assets/DreamGame/Scripts/UI/SafeAreaFitter.cs) подстраивает область интерфейса под экран. За ввод отвечает `EventSystem`.

На однотонном фоне сверху слева видны значок энергии и `0`, по центру — `00:00`. Это статические подписи. Игровое поле, таймер, начисление энергии и импорт настроек в шаг 01 не входят.

## Этап A · Шаг 02. Настройки и состояние боя

В [Configs](Assets/DreamGame/Configs) находятся локальные ScriptableObject с начальными значениями из спецификации 1.2. Изменения в Google Sheets пока не переносятся в Unity. Импорт запланирован на шаг 03.

| Файл | Что смотреть в Inspector |
| --- | --- |
| [GameConfig](Assets/DreamGame/Configs/General/GameConfig.asset) | Стартовая энергия, доход, масштаб камеры и ссылки на карту, столбы и каталог |
| [BattleMap](Assets/DreamGame/Configs/Maps/BattleMap.asset) | Поле 40 × 30, шесть столбов, минимум 10 клеток между столбами и 5 до точек появления |
| [Pillars](Assets/DreamGame/Configs/Pillars/Pillars.asset) | Радиус захвата, процент возврата, пять уровней и четыре перехода |
| [UnitCatalog](Assets/DreamGame/Configs/Units/UnitCatalog.asset) | Профили LightCannon (0, ЛСП), LightTank (1, ЛТ) и HeavyTank (2, ТТ) |
| [VisualCatalog](Assets/DreamGame/Configs/General/VisualCatalog.asset) | Значки, части моделей, варианты столба и места для будущих префабов |

В профиле техники `Sheet Key` хранит ключ листа отдельно от названия. Скорости заданы за секунду, проценты — от 0 до 100. В Inspector элемент 0 списка Levels соответствует первому уровню, элемент 0 списка Upgrades — переходу 1 → 2. Для пятого уровня следующего перехода нет.

[BattleState](Assets/DreamGame/Scripts/Battle/BattleState.cs) создаёт независимые данные двух сторон, столбов и машин. Уровень вида и резерв принадлежат стороне. У каждой машины собственные ID экземпляра, здоровье и боезапас. Позиции столбов пока не рассчитываются.

Для тестов данных `new BattleState(config)` берёт все виды без графики. Вариант `new BattleState(config, visuals.GetPlayableTypes(config.Units))` берёт только виды с назначенным игровым префабом. Сейчас таких префабов нет, поэтому этот набор пуст. Информационные сообщения в Inspector каталога графики ожидаемы. Battle пока не создаёт матч, её внешний вид не изменился.

## Ресурсы «Игра мечты»

В [Assets/DreamGame](Assets/DreamGame) собраны изображения и распакованные модели. Battle использует спрайт `energy.png`. Модели пока не добавлены на сцену.

| Папка | Содержимое |
| --- | --- |
| [Images](Assets/DreamGame/Images) | Восемь отдельных спрайтов PNG и JPEG |
| [Models/T34](Assets/DreamGame/Models/T34) и [Models/Tiger](Assets/DreamGame/Models/Tiger) | Корпус, башня и пушка каждого танка в отдельных FBX |
| [Models/Cannon](Assets/DreamGame/Models/Cannon) | Пушка и две текстуры. Расширения копий текстур изменены с `.jpeg` на `.jpg` в соответствии со ссылками в FBX |
| [Models/Pole](Assets/DreamGame/Models/Pole) | Два варианта столба в формате OBJ с файлами MTL |

## Проверка

1. Открой Battle и нажми Play. Проверь верхнюю панель в Game при 16:9, 19.5:9 и 4:3. Обе подписи должны оставаться видимыми. Останови и повторно запусти сцену.
2. Открой SampleScene. При запуске должен отображаться только фон камеры.
3. В Unity открой **Window → General → Test Runner**. Запусти **Run All** отдельно для [EditMode](Assets/DreamGame/Tests/EditMode) и [PlayMode](Assets/DreamGame/Tests/PlayMode). EditMode проверяет стартовую сцену, ориентации, настройки, ссылки на графику, выбор одного вида на временной копии каталога и независимость матчей. PlayMode загружает обе сцены и проверяет компоненты и геометрию интерфейса.
4. Для проверки реальных вырезов экрана поверни мобильное устройство в обе альбомные ориентации. Автотест имитирует боковые отступы.
