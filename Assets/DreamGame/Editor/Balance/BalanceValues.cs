using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using DreamGame.Configs;

namespace DreamGame.Editor.Balance
{
    // Patch only fields supplied by the workbook. Unity references and local settings stay intact.
    [Serializable]
    internal class GeneralValues
    {
        public float startingEnergy, energyPerSecond, minZoom, maxZoom;
    }

    [Serializable]
    internal class MapValues
    {
        public int width, height, pillarCount;
        public float minPillarDistance, minSpawnDistance;
    }

    [Serializable]
    internal class PillarValues
    {
        public float captureRadius;
        public PillarLevel[] levels = new PillarLevel[5];
        public UpgradeCost[] upgrades = new UpgradeCost[4];
    }

    [Serializable]
    internal class UnitValues
    {
        public string displayName;
        public UnitLevel[] levels = new UnitLevel[5];
        public UpgradeCost[] upgrades = new UpgradeCost[4];
    }

    internal static class BalanceValues
    {
        public static (GeneralValues, MapValues, float) General(Sheet sheet)
        {
            string keyColumn = sheet.Column("Параметр");
            string valueColumn = sheet.Column("Значение");
            var keys = sheet.Index(keyColumn);
            string Cell(string key)
            {
                sheet.Require(keyColumn + "1", keys.ContainsKey(key), $"ключ «{key}» в столбце {keyColumn}");
                return valueColumn + keys[key];
            }

            var general = new GeneralValues
            {
                startingEnergy = sheet.Number(Cell("Energy_start")),
                energyPerSecond = sheet.Number(Cell("Energy_common")),
                minZoom = sheet.Number(Cell("Scale_min"), true),
                maxZoom = sheet.Number(Cell("Scale_max"), true)
            };
            sheet.Require(Cell("Scale_max"), general.maxZoom >= general.minZoom, "масштаб не меньше Scale_min");
            var map = new MapValues
            {
                width = sheet.Integer(Cell("Pole_X"), 1),
                height = sheet.Integer(Cell("Pole_Y"), 1),
                pillarCount = sheet.Integer(Cell("Pillar_kol_start"), 2),
                minPillarDistance = sheet.Number(Cell("Pillar_min_dist")),
                minSpawnDistance = sheet.Number(Cell("Pillar_min_dist_spawn"))
            };
            sheet.Require(Cell("Pillar_kol_start"), map.pillarCount % 2 == 0, "чётное число столбов");
            sheet.Integer(Cell("Pillar_max_upgrade"), 4, 4);
            var status = Cell("Pillar_status");
            sheet.Require(status, sheet.Value(status) == "-1/0/1", "статусы −1/0/1");
            return (general, map, sheet.Number(Cell("Pillar_radius_zahvat"), true));
        }

        private static void Transition(Sheet sheet, UpgradeCost[] upgrades, int level, string cost, string time)
        {
            if (level > upgrades.Length)
            {
                foreach (string address in new[] { cost, time })
                    sheet.Require(address, sheet.Value(address) == "", "пустая ячейка на последнем уровне");
                return;
            }
            upgrades[level - 1] = new UpgradeCost
            {
                Energy = sheet.Number(cost, true),
                Seconds = sheet.Number(time, true)
            };
        }

        public static PillarValues Pillars(Sheet sheet, float captureRadius)
        {
            var result = new PillarValues { captureRadius = captureRadius };
            string number = sheet.Column("№ уровня Столба");
            string cost = sheet.Column("Количество Энергии на улучшение до следующего уровня");
            string time = sheet.Column("Время улучшения до следующего уровня в секундах");
            string income = sheet.Column("Количество производимой Энергии в секунду");
            string bonus = sheet.Column("Дополнительный Урон Техники находящейся рядом со столбом в процентах");
            string vision = sheet.Column("Радиус Видимости в квадратах игрового поля");
            string radius = sheet.Column("Радиус установки Пушек в квадратах игрового поля");
            var seen = new HashSet<int>();
            foreach (int row in sheet.Rows())
            {
                int level = sheet.Integer(number + row, 1, 5);
                sheet.Require(number + row, seen.Add(level), "уникальный уровень столба");
                result.levels[level - 1] = new PillarLevel
                {
                    EnergyPerSecond = sheet.Number(income + row),
                    DamageBonusPercent = sheet.Number(bonus + row, max: 100),
                    VisionRadius = sheet.Number(vision + row, true),
                    PlacementRadius = sheet.Number(radius + row, true)
                };
                Transition(sheet, result.upgrades, level, cost + row, time + row);
            }
            for (int level = 1; level <= 5; level++)
                sheet.Require(number + "1", seen.Contains(level), $"строка уровня {level}");
            return result;
        }

        public static UnitValues Unit(Sheet sheet, string title, bool tank)
        {
            var result = new UnitValues { displayName = title };
            string keyColumn = sheet.Column("Параметр");
            string description = sheet.Column("Расшифровка");
            var keys = sheet.Index(keyColumn);
            foreach (var header in sheet.Cells.Where(p => Regex.IsMatch(p.Key, @"^[A-Z]+1$") && p.Value.StartsWith("Уровень")))
                sheet.Require(header.Key, Regex.IsMatch(header.Value, @"^Уровень[1-5] Значение$"), "уровень от 1 до 5");

            for (int level = 1; level <= result.levels.Length; level++)
            {
                string column = sheet.Column($"Уровень{level} Значение");
                string Cell(string key)
                {
                    sheet.Require(keyColumn + "1", keys.ContainsKey(key), $"параметр «{key}» в столбце {keyColumn}");
                    return column + keys[key];
                }
                float Speed(string key)
                {
                    string address = Cell(key);
                    string note = description + keys[key];
                    sheet.Require(note, Regex.IsMatch(sheet.Value(note), @"за 1 секунду\b"), "скорость за 1 секунду");
                    return sheet.Number(address, true);
                }

                result.levels[level - 1] = new UnitLevel
                {
                    MaxHealth = sheet.Number(Cell("Здоровье"), true),
                    Armor = sheet.Number(Cell("Броня")),
                    Damage = sheet.Number(Cell("Урон")),
                    SpeedCellsPerSecond = tank ? Speed("Скорость движения") : 0,
                    HullDegreesPerSecond = tank ? Speed("Скорость поворота основания") : 0,
                    WeaponDegreesPerSecond = Speed(tank ? "Скорость поворота башни" : "Скорость поворота"),
                    MagazineSize = sheet.Integer(Cell("Обойма"), 1),
                    ShotIntervalSeconds = sheet.Number(Cell("Время между выстрелами"), true),
                    ReloadSeconds = sheet.Number(Cell("Перезарядка"), true),
                    ProjectileCellsPerSecond = Speed("Скорость полета снарядов"),
                    FireRange = sheet.Number(Cell("Дальность стрельбы"), true),
                    DetectionRange = sheet.Number(Cell("Дальность обнаружения"), true),
                    SpreadDegrees = sheet.Number(Cell("Разброс по направлению"), max: 180),
                    UndershootPercent = sheet.Number(Cell("Разброс по дальности"), max: 100),
                    FragmentRadius = sheet.Number(Cell("Осколки")),
                    FragmentDamagePercent = sheet.Number(Cell("Урон Осколками"), max: 100),
                    ProductionEnergy = sheet.Number(Cell("Стоимость производства"), true),
                    ProductionSeconds = sheet.Number(Cell("Время производства"), true)
                };
                Transition(sheet, result.upgrades, level, Cell("Стоимость улучшения"), Cell("Время улучшения"));
            }
            return result;
        }
    }
}
