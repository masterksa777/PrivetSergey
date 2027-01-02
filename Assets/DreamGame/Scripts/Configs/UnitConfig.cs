using System;
using UnityEngine;

namespace DreamGame.Configs
{
    // Stable IDs from the equipment catalog. These are not IDs of units on the field.
    public enum UnitTypeId { LightCannon = 0, LightTank = 1, HeavyTank = 2 }
    public enum UnitCategory { Cannon, Tank }

    [Serializable]
    public struct UnitLevel
    {
        public float MaxHealth;
        public float Armor;
        public float Damage;
        public float SpeedCellsPerSecond;
        public float HullDegreesPerSecond;
        public float WeaponDegreesPerSecond;
        public int MagazineSize;
        public float ShotIntervalSeconds;
        public float ReloadSeconds;
        public float ProjectileCellsPerSecond;
        public float FireRange;
        public float DetectionRange;
        public float SpreadDegrees;
        public float UndershootPercent;
        public float FragmentRadius;
        public float FragmentDamagePercent;
        public float ProductionEnergy;
        public float ProductionSeconds;
    }

    [CreateAssetMenu(menuName = "Dream Game/Unit")]
    public sealed class UnitConfig : ScriptableObject
    {
        [SerializeField] private UnitTypeId id;
        [SerializeField] private string sheetKey;
        [SerializeField] private string displayName;
        [SerializeField] private UnitCategory category;
        [SerializeField] private UnitLevel[] levels = Array.Empty<UnitLevel>();
        [SerializeField] private UpgradeCost[] upgrades = Array.Empty<UpgradeCost>();

        public UnitTypeId Id => id;
        public string SheetKey => sheetKey;
        public string DisplayName => displayName;
        public UnitCategory Category => category;
        public int MaxLevel => levels.Length;

        // Return value copies so a battle cannot mutate the asset through a level.
        public UnitLevel GetLevel(int level) => levels[level - 1];
        public UpgradeCost? GetUpgrade(int level) => level == MaxLevel ? (UpgradeCost?)null : upgrades[level - 1];
    }
}
