using System.Collections.Generic;
using System.IO;
using System.Linq;
using DreamGame.Configs;
using DreamGame.Editor.Balance;
using NUnit.Framework;
using UnityEditor;

namespace DreamGame.Tests
{
    public class BalanceImportTests
    {
        private const string Fixture = "Tests/Fixtures/Balance-1.2.xlsx";
        private string root;

        [OneTimeSetUp]
        public void CreateSandbox()
        {
            root = AssetDatabase.GenerateUniqueAssetPath("Assets/BalanceImportTest");
            Assert.IsTrue(AssetDatabase.CopyAsset(BalanceImporter.Root, root));
        }

        [OneTimeTearDown]
        public void DeleteSandbox()
        {
            if (!string.IsNullOrEmpty(root)) AssetDatabase.DeleteAsset(root);
        }

        private Dictionary<string, byte[]> Snapshot() =>
            Directory.GetFiles(root, "*", SearchOption.AllDirectories).ToDictionary(path => path, File.ReadAllBytes);

        private void AssertUnchanged(Dictionary<string, byte[]> before)
        {
            var after = Snapshot();
            CollectionAssert.AreEquivalent(before.Keys, after.Keys);
            foreach (var file in before)
                CollectionAssert.AreEqual(file.Value, after[file.Key], file.Key);
        }

        [TestCase("Общие настройки", "C11", "5")]
        [TestCase("Общие настройки", "A13", "unknown")]
        [TestCase("Общие настройки", "C5", "40.5")]
        [TestCase("Техника", "A4", "1")]
        [TestCase("Техника", "G3", "missing.zip")]
        [TestCase("Столбы", "B4", "")]
        [TestCase("Столбы", "C6", "5")]
        [TestCase("ЛСП", "F16", "")]
        [TestCase("ЛТ", "F1", "Уровень2 Значение")]
        [TestCase("ТТ", "F19", "")]
        [TestCase("ТТ", "C5", "за 1/60 секунды")]
        [TestCase("Интерфейсы", "B3", "absent.png")]
        public void InvalidBookPreservesFiles(string sheet, string cell, string bad)
        {
            var before = Snapshot();
            var book = new XlsxBook(Fixture);
            book["Общие настройки"].Cells["C2"] = "33";
            book[sheet].Cells[cell] = bad;
            var error = Assert.Throws<InvalidDataException>(() => BalanceImporter.Run(book, true, root));
            StringAssert.Contains(sheet + "!", error.Message);
            StringAssert.Contains("Ожидается", error.Message);
            AssertUnchanged(before);
        }

        [Test]
        public void LevelColumnsFollowHeaders()
        {
            var book = new XlsxBook(Fixture);
            var cells = book["ТТ"].Cells;
            for (int row = 1; row <= 21; row++)
                (cells["D" + row], cells["G" + row]) = (cells["G" + row], cells["D" + row]);

            BalanceImporter.Run(book, true, root);
            var tank = AssetDatabase.LoadAssetAtPath<UnitConfig>(root + "/Units/HeavyTank.asset");
            Assert.AreEqual(500, tank.GetLevel(1).MaxHealth);
            Assert.AreEqual(1100, tank.GetLevel(4).MaxHealth);
            Assert.AreEqual(100, tank.GetUpgrade(4).Value.Energy);
        }

        [Test]
        public void WrongSheetLinkIsRejected()
        {
            var book = new XlsxBook(Fixture);
            book["Техника"].Links["D4"] = "'ЛТ'!A1";
            var error = Assert.Throws<InvalidDataException>(() => BalanceImporter.Run(book, false, root));
            StringAssert.Contains("Техника!D4", error.Message);
        }

        [Test, SetCulture("ru-RU")]
        public void ImportIsIndependentOfLocaleAndRowOrderAndKeepsReferences()
        {
            var book = new XlsxBook(Fixture);
            var cells = book["ЛТ"].Cells;
            foreach (char col in "ABCDEFGH")
                (cells[col + "2"], cells[col + "3"]) = (cells[col + "3"], cells[col + "2"]);
            cells["D5"] = "1,75";
            book["Общие настройки"].Cells["C2"] = "6.5";
            book["Интерфейсы"].Cells["B1"] = "prikaz.png";

            var before = Snapshot();
            Assert.Greater(BalanceImporter.Run(book, false, root), 0);
            AssertUnchanged(before);
            string path = root + "/General/GameConfig.asset";
            string guid = AssetDatabase.AssetPathToGUID(path);
            BalanceImporter.Run(book, true, root);
            var game = AssetDatabase.LoadAssetAtPath<GameConfig>(path);
            var visuals = AssetDatabase.LoadAssetAtPath<VisualCatalog>(root + "/General/VisualCatalog.asset");
            Assert.AreEqual(visuals.ConfirmIcon, visuals.EnergyIcon);
            Assert.AreEqual(6.5f, game.EnergyPerSecond);
            Assert.AreEqual(250, game.Units.Get(UnitTypeId.LightTank).GetLevel(1).MaxHealth);
            Assert.AreEqual(1.75f, game.Units.Get(UnitTypeId.LightTank).GetLevel(1).SpeedCellsPerSecond);
            Assert.AreEqual(1100, game.Units.Get(UnitTypeId.HeavyTank).GetLevel(4).MaxHealth);
            Assert.AreEqual(guid, AssetDatabase.AssetPathToGUID(path));
            Assert.AreEqual(root + "/Units/LightTank.asset", AssetDatabase.GetAssetPath(game.Units.Get(UnitTypeId.LightTank)));
            Assert.AreEqual(5, game.Map.MinSpawnDistance);
            Assert.AreEqual(50, game.Pillars.CancelRefundPercent);
            Assert.IsNull(game.Pillars.GetUpgrade(5));

            var saved = Snapshot();
            Assert.AreEqual(0, BalanceImporter.Run(book, true, root));
            AssertUnchanged(saved);
        }
    }
}
