using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using DreamGame.Configs;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace DreamGame.Editor.Balance
{
    public static class BalanceImporter
    {
        public const string Root = "Assets/DreamGame/Configs";
        private const string Assets = "Assets/DreamGame/";

        [MenuItem("DreamGame/Настройки/Проверить XLSX")]
        private static void Check() => SelectFile(false);

        [MenuItem("DreamGame/Настройки/Импортировать XLSX")]
        private static void Import() => SelectFile(true);

        [MenuItem("DreamGame/Настройки/Импортировать XLSX", true)]
        private static bool CanImport() => !EditorApplication.isPlayingOrWillChangePlaymode;

        private static void SelectFile(bool save)
        {
            string path = EditorUtility.OpenFilePanel("Настройки игры из Google Sheets", "", "xlsx");
            if (string.IsNullOrEmpty(path)) return;
            try
            {
                int count = Run(new XlsxBook(path), save);
                string report = save ? $"Обновлено ресурсов: {count}." : $"Изменится ресурсов: {count}. Файлы не записаны.";
                EditorUtility.DisplayDialog("Проверены 7 листов", report, "ОК");
            }
            catch (Exception error)
            {
                Debug.LogException(error);
                EditorUtility.DisplayDialog("Ошибка настроек", error.Message, "ОК");
            }
        }

        // All changes are staged on in-memory copies, including the visual references.
        public static int Run(XlsxBook book, bool save, string root = Root)
        {
            var staged = new Dictionary<ScriptableObject, ScriptableObject>();
            T Stage<T>(string relative) where T : ScriptableObject
            {
                string path = $"{root}/{relative}.asset";
                var original = AssetDatabase.LoadAssetAtPath<T>(path);
                if (!original) throw new InvalidDataException($"Не найден ресурс {path} типа {typeof(T).Name}.");
                var copy = Object.Instantiate(original);
                copy.name = original.name;
                staged.Add(original, copy);
                return copy;
            }

            try
            {
                var (general, map, radius) = BalanceValues.General(book["Общие настройки"]);
                var game = Stage<GameConfig>("General/GameConfig");
                var field = Stage<MapConfig>("Maps/BattleMap");
                var pillars = Stage<PillarConfig>("Pillars/Pillars");
                var catalog = Stage<UnitCatalog>("Units/UnitCatalog");
                var visuals = Stage<VisualCatalog>("General/VisualCatalog");
                JsonUtility.FromJsonOverwrite(JsonUtility.ToJson(general), game);
                JsonUtility.FromJsonOverwrite(JsonUtility.ToJson(map), field);
                JsonUtility.FromJsonOverwrite(JsonUtility.ToJson(BalanceValues.Pillars(book["Столбы"], radius)), pillars);

                // References must point to persistent originals, never the temporary copies.
                ScriptableObject Original(ScriptableObject copy) => staged.Single(pair => pair.Value == copy).Key;
                using var settings = new SerializedObject(game);
                settings.FindProperty("map").objectReferenceValue = Original(field);
                settings.FindProperty("pillars").objectReferenceValue = Original(pillars);
                settings.FindProperty("units").objectReferenceValue = Original(catalog);
                settings.ApplyModifiedPropertiesWithoutUndo();

                var profiles = new UnitConfig[3];
                for (int i = 0; i < profiles.Length; i++)
                    profiles[i] = Stage<UnitConfig>("Units/" + (UnitTypeId)i);
                using var entries = new SerializedObject(catalog);
                SetReferences(entries.FindProperty("units"), profiles.Select(p => Original(p)).ToArray());
                entries.ApplyModifiedPropertiesWithoutUndo();

                using var graphics = new SerializedObject(visuals);
                ReadUnits(book, profiles, graphics.FindProperty("units"));
                ReadInterface(book["Интерфейсы"], graphics);
                graphics.ApplyModifiedPropertiesWithoutUndo();

                var changes = staged.Where(pair => JsonUtility.ToJson(pair.Key) != JsonUtility.ToJson(pair.Value)).ToArray();
                if (save && changes.Length > 0) Commit(changes);
                return changes.Length;
            }
            finally
            {
                foreach (var copy in staged.Values) Object.DestroyImmediate(copy);
            }
        }

        private static void ReadUnits(XlsxBook book, UnitConfig[] profiles, SerializedProperty views)
        {
            var sheet = book["Техника"];
            string idColumn = sheet.Column("ID");
            string category = sheet.Column("Тип Техники");
            string title = sheet.Column("Вид Техники");
            string link = sheet.Column("Ссылка на настройки");
            string categoryIcon = sheet.Column("Картинка иконки типа Техники");
            string icon = sheet.Column("Картинка иконки Вида Техники");
            string model = sheet.Column("3D модель");
            var seen = new HashSet<int>();
            string[] keys = { "ЛСП", "ЛТ", "ТТ" };
            string[] archives = { "pushka.zip", "t34.zip", "tiger.zip" };

            foreach (int row in sheet.Rows())
            {
                int id = sheet.Integer(idColumn + row, 0, profiles.Length - 1);
                sheet.Require(idColumn + row, seen.Add(id), "уникальный ID техники");
                bool tank = id != 0;
                string type = tank ? "Танк" : "Пушка";
                sheet.Require(category + row, sheet.Value(category + row) == type, type);
                string name = sheet.Value(title + row);
                sheet.Require(title + row, name != "", "название вида");
                string key = keys[id];
                string address = link + row;
                bool validLink = sheet.Links.TryGetValue(address, out var location)
                    ? location.StartsWith($"'{key}'!", StringComparison.Ordinal) || location.StartsWith(key + "!", StringComparison.Ordinal)
                    : sheet.Value(address) == key;
                sheet.Require(address, validLink, $"ссылка на лист «{key}» или его ключ");
                var profile = profiles[id];
                if ((int)profile.Id != id || profile.SheetKey != key ||
                    profile.Category != (tank ? UnitCategory.Tank : UnitCategory.Cannon))
                    throw new InvalidDataException($"Техника!{idColumn}{row} — ID {id} требует профиль {key} ({type}).");

                var values = BalanceValues.Unit(book[key], name, tank);
                JsonUtility.FromJsonOverwrite(JsonUtility.ToJson(values), profile);
                var view = Enumerable.Range(0, views.arraySize).Select(i => views.GetArrayElementAtIndex(i))
                    .SingleOrDefault(item => item.FindPropertyRelative("id").intValue == id);
                if (view == null) throw new InvalidDataException($"Техника!{idColumn}{row} — для ID {id} нужна запись VisualCatalog.");
                view.FindPropertyRelative("categoryIcon").objectReferenceValue = Icon(sheet, categoryIcon + row);
                view.FindPropertyRelative("unitIcon").objectReferenceValue = Icon(sheet, icon + row);
                SetReferences(view.FindPropertyRelative("modelParts"), Models(sheet, model + row, archives[id]));
            }
            for (int id = 0; id < profiles.Length; id++)
                sheet.Require(idColumn + "1", seen.Contains(id), $"строка для ID {id}");
        }

        private static void ReadInterface(Sheet sheet, SerializedObject graphics)
        {
            var keys = sheet.Index("A", 1);
            string Cell(string key)
            {
                sheet.Require("A1", keys.ContainsKey(key), $"строка «{key}»");
                return "B" + keys[key];
            }
            graphics.FindProperty("energyIcon").objectReferenceValue = Icon(sheet, Cell("Иконка валюты - Энергия"));
            graphics.FindProperty("addPointIcon").objectReferenceValue = Icon(sheet, Cell("Кнопка добавления точки"));
            graphics.FindProperty("confirmIcon").objectReferenceValue = Icon(sheet, Cell("Кнопка выполнения приказа"));
            SetReferences(graphics.FindProperty("pillarModels"), Models(sheet, Cell("Модель Столба"), "Столб.zip"));
        }

        private static Sprite Icon(Sheet sheet, string address)
        {
            string file = sheet.Value(address);
            sheet.Require(address, file != "" && file.IndexOfAny(new[] {'/', '\\'}) < 0, "имя файла спрайта");
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(Assets + "Images/" + file);
            sheet.Require(address, sprite != null, "существующий Sprite в DreamGame/Images");
            return sprite;
        }

        private static GameObject[] Models(Sheet sheet, string address, string archive)
        {
            sheet.Require(address, string.Equals(sheet.Value(address), archive, StringComparison.OrdinalIgnoreCase), archive);
            string[] files = archive switch
            {
                "pushka.zip" => new[] { "Cannon/Pushka.fbx" },
                "t34.zip" => new[] { "T34/T - 34_Body.fbx", "T34/T - 34_Head.fbx", "T34/T - 34_Pushka.fbx" },
                "tiger.zip" => new[] { "Tiger/Tiger_Body.fbx", "Tiger/Tiger_Head.fbx", "Tiger/Tiger_Pushka.fbx" },
                "Столб.zip" => new[] { "Pole/Loypoly.obj", "Pole/фн.obj" },
                _ => throw new InvalidDataException(archive)
            };
            return files.Select(file =>
            {
                var model = AssetDatabase.LoadAssetAtPath<GameObject>(Assets + "Models/" + file);
                sheet.Require(address, model != null, $"распакованная модель {file}");
                return model;
            }).ToArray();
        }

        private static void SetReferences(SerializedProperty list, Object[] objects)
        {
            list.arraySize = objects.Length;
            for (int i = 0; i < objects.Length; i++)
                list.GetArrayElementAtIndex(i).objectReferenceValue = objects[i];
        }

        private static void Commit(KeyValuePair<ScriptableObject, ScriptableObject>[] changes)
        {
            var backups = new Dictionary<string, byte[]>();
            foreach (var pair in changes)
            {
                string path = AssetDatabase.GetAssetPath(pair.Key);
                if (EditorUtility.IsDirty(pair.Key) || File.GetAttributes(path).HasFlag(FileAttributes.ReadOnly))
                    throw new IOException($"Проверьте доступ на запись и сохраните изменения в {path} перед импортом.");
                backups.Add(path, File.ReadAllBytes(path));
            }
            try
            {
                foreach (var pair in changes)
                {
                    EditorUtility.CopySerialized(pair.Value, pair.Key);
                    EditorUtility.SetDirty(pair.Key);
                    AssetDatabase.SaveAssetIfDirty(pair.Key);
                    if (EditorUtility.IsDirty(pair.Key)) throw new IOException($"Не удалось сохранить {pair.Key.name}.");
                }
            }
            catch
            {
                foreach (var backup in backups)
                {
                    File.WriteAllBytes(backup.Key, backup.Value);
                    AssetDatabase.ImportAsset(backup.Key, ImportAssetOptions.ForceUpdate);
                }
                throw;
            }
        }
    }
}
