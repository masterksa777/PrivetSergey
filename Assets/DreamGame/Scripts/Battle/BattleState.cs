using System.Collections.Generic;
using DreamGame.Configs;
using UnityEngine;

namespace DreamGame.Battle
{
    public enum Side { Neutral, Player1, Player2 }

    public sealed class UnitTypeState
    {
        public int Level { get; set; } = 1;
        public int Reserve { get; set; }
        public float? UpgradeSecondsLeft { get; set; }
        public List<float> ProductionSecondsLeft { get; } = new List<float>();
    }

    public sealed class PlayerState
    {
        private readonly Dictionary<UnitTypeId, UnitTypeState> types = new Dictionary<UnitTypeId, UnitTypeState>();

        public Side Side { get; }
        public float Energy { get; set; }
        public IReadOnlyDictionary<UnitTypeId, UnitTypeState> Types => types;

        internal PlayerState(Side side, float energy, IEnumerable<UnitTypeId> availableTypes)
        {
            Side = side;
            Energy = energy;
            foreach (var id in availableTypes)
                types.Add(id, new UnitTypeState());
        }
    }

    public sealed class PillarState
    {
        public Vector2 Position { get; set; }
        public Side Owner { get; set; } = Side.Neutral;
        public int Level { get; set; } = 1;
        public float? UpgradeSecondsLeft { get; set; }
    }

    public sealed class UnitState
    {
        public int InstanceId { get; }
        public UnitTypeId TypeId { get; }
        public Side Owner { get; }
        public float Health { get; set; }
        public int Ammo { get; set; }
        public Vector2 Position { get; set; }
        public float HullAngle { get; set; }
        public float WeaponAngle { get; set; }

        internal UnitState(int instanceId, UnitTypeId typeId, Side owner, UnitLevel level)
        {
            InstanceId = instanceId;
            TypeId = typeId;
            Owner = owner;
            Health = level.MaxHealth;
            Ammo = level.MagazineSize;
        }
    }

    // Data only. No scene objects, timers, production or deployment rules.
    public sealed class BattleState
    {
        private readonly Dictionary<UnitTypeId, UnitConfig> catalog = new Dictionary<UnitTypeId, UnitConfig>();
        private readonly List<UnitState> units = new List<UnitState>();
        private int nextInstanceId = 1;

        public PlayerState Player1 { get; }
        public PlayerState Player2 { get; }
        public IReadOnlyList<UnitState> Units => units;
        public IReadOnlyList<PillarState> Pillars { get; }
        public float ElapsedSeconds { get; set; }

        public BattleState(GameConfig config, IEnumerable<UnitTypeId> availableTypes = null)
        {
            if (availableTypes == null)
            {
                foreach (var unit in config.Units.Entries)
                    catalog.Add(unit.Id, unit);
            }
            else
            {
                foreach (var id in availableTypes)
                    catalog.Add(id, config.Units.Get(id));
            }

            Player1 = new PlayerState(Side.Player1, config.StartingEnergy, catalog.Keys);
            Player2 = new PlayerState(Side.Player2, config.StartingEnergy, catalog.Keys);
            var pillars = new PillarState[config.Map.PillarCount];
            for (int i = 0; i < pillars.Length; i++)
                pillars[i] = new PillarState();
            Pillars = pillars;
        }

        public UnitState AddUnit(Side owner, UnitTypeId typeId)
        {
            var player = owner switch
            {
                Side.Player1 => Player1,
                Side.Player2 => Player2,
                _ => throw new System.ArgumentOutOfRangeException(nameof(owner))
            };
            var level = catalog[typeId].GetLevel(player.Types[typeId].Level);
            var unit = new UnitState(nextInstanceId++, typeId, owner, level);
            units.Add(unit);
            return unit;
        }
    }
}
