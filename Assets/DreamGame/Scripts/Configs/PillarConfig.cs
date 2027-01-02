using System;
using UnityEngine;

namespace DreamGame.Configs
{
    [Serializable]
    public struct PillarLevel
    {
        public float EnergyPerSecond;
        public float DamageBonusPercent;
        public float VisionRadius;
        // The same radius controls gun placement, damage bonuses and capture blocking.
        public float PlacementRadius;
    }

    [Serializable]
    public struct UpgradeCost
    {
        public float Energy;
        public float Seconds;
    }

    [CreateAssetMenu(menuName = "Dream Game/Pillars")]
    public sealed class PillarConfig : ScriptableObject
    {
        [SerializeField] private float captureRadius;
        [SerializeField, Range(0, 100)] private float cancelRefundPercent;
        [SerializeField] private PillarLevel[] levels = Array.Empty<PillarLevel>();
        [SerializeField] private UpgradeCost[] upgrades = Array.Empty<UpgradeCost>();

        public float CaptureRadius => captureRadius;
        public float CancelRefundPercent => cancelRefundPercent;
        public int MaxLevel => levels.Length;
        public PillarLevel GetLevel(int level) => levels[level - 1];
        public UpgradeCost? GetUpgrade(int level) => level == MaxLevel ? (UpgradeCost?)null : upgrades[level - 1];
    }
}
