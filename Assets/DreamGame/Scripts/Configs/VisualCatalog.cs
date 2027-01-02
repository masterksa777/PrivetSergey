using System;
using System.Collections.Generic;
using UnityEngine;

namespace DreamGame.Configs
{
    [Serializable]
    public sealed class UnitVisuals
    {
        [SerializeField] private UnitTypeId id;
        [SerializeField] private Sprite categoryIcon;
        [SerializeField] private Sprite unitIcon;
        [SerializeField] private GameObject[] modelParts = Array.Empty<GameObject>();
        [SerializeField] private GameObject prefab;

        public UnitTypeId Id => id;
        public Sprite CategoryIcon => categoryIcon;
        public Sprite UnitIcon => unitIcon;
        public IReadOnlyList<GameObject> ModelParts => Array.AsReadOnly(modelParts);
        public GameObject Prefab => prefab;
    }

    [CreateAssetMenu(menuName = "Dream Game/Visual Catalog")]
    public sealed class VisualCatalog : ScriptableObject
    {
        [SerializeField] private UnitVisuals[] units = Array.Empty<UnitVisuals>();
        [SerializeField] private Sprite energyIcon;
        [SerializeField] private Sprite addPointIcon;
        [SerializeField] private Sprite confirmIcon;
        [SerializeField] private GameObject[] pillarModels = Array.Empty<GameObject>();
        [SerializeField] private GameObject pillarPrefab;

        public Sprite EnergyIcon => energyIcon;
        public Sprite AddPointIcon => addPointIcon;
        public Sprite ConfirmIcon => confirmIcon;
        public IReadOnlyList<GameObject> PillarModels => Array.AsReadOnly(pillarModels);
        public GameObject PillarPrefab => pillarPrefab;

        public UnitVisuals Find(UnitTypeId id) => Array.Find(units, item => item.Id == id);

        public IEnumerable<UnitTypeId> GetPlayableTypes(UnitCatalog catalog)
        {
            foreach (var unit in catalog.Entries)
                if (Find(unit.Id)?.Prefab != null)
                    yield return unit.Id;
        }
    }
}
