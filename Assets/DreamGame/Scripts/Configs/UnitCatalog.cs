using System;
using System.Collections.Generic;
using UnityEngine;

namespace DreamGame.Configs
{
    [CreateAssetMenu(menuName = "Dream Game/Unit Catalog")]
    public sealed class UnitCatalog : ScriptableObject
    {
        [SerializeField] private UnitConfig[] units = Array.Empty<UnitConfig>();

        public IReadOnlyList<UnitConfig> Entries => Array.AsReadOnly(units);

        public UnitConfig Get(UnitTypeId id)
        {
            foreach (var unit in units)
                if (unit != null && unit.Id == id)
                    return unit;

            throw new KeyNotFoundException($"Unit type {id} is not in this catalog.");
        }
    }
}
