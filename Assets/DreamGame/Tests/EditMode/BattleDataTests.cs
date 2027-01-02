using System.Collections.Generic;
using DreamGame.Battle;
using DreamGame.Configs;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace DreamGame.Tests
{
    public class BattleDataTests
    {
        private const string General = "Assets/DreamGame/Configs/General/";
        private GameConfig config;

        [SetUp]
        public void LoadConfig()
        {
            config = AssetDatabase.LoadAssetAtPath<GameConfig>(General + "GameConfig.asset");
            Assert.IsNotNull(config);
        }

        [Test]
        public void MapAndPillarsUseSeparateLevelsAndTransitions()
        {
            Assert.AreEqual(40, config.Map.Width);
            Assert.AreEqual(30, config.Map.Height);
            Assert.AreEqual(6, config.Map.PillarCount);
            Assert.AreEqual(10, config.Map.MinPillarDistance);
            Assert.AreEqual(5, config.Map.MinSpawnDistance);
            Assert.AreEqual(5, config.Pillars.MaxLevel);
            for (int level = 1; level < config.Pillars.MaxLevel; level++)
                Assert.IsTrue(config.Pillars.GetUpgrade(level).HasValue);
            Assert.IsNull(config.Pillars.GetUpgrade(5));
            Assert.AreEqual(6, config.Pillars.GetLevel(5).PlacementRadius);
        }

        [TestCase(0, "ЛСП", 0f, 10, 1)]
        [TestCase(1, "ЛТ", 1.5f, 20, 2)]
        [TestCase(2, "ТТ", 1f, 40, 4)]
        public void UnitProfilesMatchSpec(int id, string sheetKey, float speed, int price, int seconds)
        {
            var profile = config.Units.Get((UnitTypeId)id);
            Assert.AreEqual(sheetKey, profile.SheetKey);
            Assert.AreNotEqual(sheetKey, profile.DisplayName);
            Assert.AreEqual(5, profile.MaxLevel);
            for (int level = 1; level <= profile.MaxLevel; level++)
            {
                var stats = profile.GetLevel(level);
                Assert.AreEqual(speed, stats.SpeedCellsPerSecond);
                Assert.AreEqual(4, stats.ProjectileCellsPerSecond);
                Assert.AreEqual(180, stats.WeaponDegreesPerSecond);
                Assert.AreEqual(price, stats.ProductionEnergy);
                Assert.AreEqual(seconds, stats.ProductionSeconds);
                Assert.AreEqual(level < profile.MaxLevel, profile.GetUpgrade(level).HasValue);
            }
        }

        [Test]
        public void PlayerAndMatchDataStayIndependent()
        {
            const UnitTypeId tank = UnitTypeId.HeavyTank;
            var first = new BattleState(config);
            var own = first.Player1.Types[tank];
            first.Player1.Energy = 7.5f;
            own.Level = 4;
            own.Reserve = 2;
            own.ProductionSecondsLeft.Add(3);
            first.Pillars[0].Owner = Side.Player1;
            first.Pillars[0].Level = 3;

            var damaged = first.AddUnit(Side.Player1, tank);
            Assert.AreEqual(1100, damaged.Health);
            damaged.Health = 550;
            var other = first.AddUnit(Side.Player1, tank);
            Assert.AreNotEqual(damaged.InstanceId, other.InstanceId);
            Assert.AreEqual(1100, other.Health);
            Assert.AreEqual(500, first.AddUnit(Side.Player2, tank).Health);
            Assert.AreEqual(1, first.Player1.Types[UnitTypeId.LightTank].Level);

            var second = new BattleState(config);
            foreach (var player in new[] { first.Player2, second.Player1, second.Player2 })
            {
                Assert.AreEqual(0, player.Energy);
                Assert.AreEqual(1, player.Types[tank].Level);
                Assert.AreEqual(0, player.Types[tank].Reserve);
                Assert.IsEmpty(player.Types[tank].ProductionSecondsLeft);
            }
            Assert.IsEmpty(second.Units);
            Assert.AreEqual(Side.Neutral, second.Pillars[0].Owner);
            Assert.AreEqual(1, second.Pillars[0].Level);
            Assert.AreEqual(500, second.AddUnit(Side.Player1, tank).Health);
            Assert.AreEqual(0, config.StartingEnergy);
            Assert.AreEqual(1100, config.Units.Get(tank).GetLevel(4).MaxHealth);
        }

        [Test]
        public void PartialVisualCatalogCanSelectOneTypeWithoutChangingBalance()
        {
            var source = AssetDatabase.LoadAssetAtPath<VisualCatalog>(General + "VisualCatalog.asset");
            Assert.IsNotNull(source.EnergyIcon);
            Assert.IsNotNull(source.AddPointIcon);
            Assert.IsNotNull(source.ConfirmIcon);
            Assert.AreEqual(2, source.PillarModels.Count);
            CollectionAssert.DoesNotContain(source.PillarModels, null);
            foreach (var unit in config.Units.Entries)
            {
                var view = source.Find(unit.Id);
                Assert.IsNotNull(view.UnitIcon);
                Assert.IsNotNull(view.CategoryIcon);
                Assert.IsNotEmpty(view.ModelParts);
                CollectionAssert.DoesNotContain(view.ModelParts, null);
            }

            // Simulate a single assigned prefab on a disposable copy.
            var copy = Object.Instantiate(source);
            var placeholder = new GameObject();
            try
            {
                var serialized = new SerializedObject(copy);
                var items = serialized.FindProperty("units");
                for (int i = 0; i < items.arraySize; i++)
                {
                    var item = items.GetArrayElementAtIndex(i);
                    var id = (UnitTypeId)item.FindPropertyRelative("id").intValue;
                    item.FindPropertyRelative("prefab").objectReferenceValue =
                        id == UnitTypeId.LightTank ? placeholder : null;
                }
                serialized.ApplyModifiedPropertiesWithoutUndo();
                var battle = new BattleState(config, copy.GetPlayableTypes(config.Units));
                Assert.AreEqual(1, battle.Player1.Types.Count);
                Assert.AreEqual(250, battle.AddUnit(Side.Player1, UnitTypeId.LightTank).Health);
                Assert.Throws<KeyNotFoundException>(() => battle.AddUnit(Side.Player2, UnitTypeId.HeavyTank));
                Assert.AreEqual(3, config.Units.Entries.Count);
            }
            finally
            {
                Object.DestroyImmediate(copy);
                Object.DestroyImmediate(placeholder);
            }
        }
    }
}
