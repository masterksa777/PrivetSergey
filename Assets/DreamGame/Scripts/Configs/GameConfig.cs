using UnityEngine;

namespace DreamGame.Configs
{
    [CreateAssetMenu(menuName = "Dream Game/Game Config")]
    public sealed class GameConfig : ScriptableObject
    {
        [SerializeField] private MapConfig map;
        [SerializeField] private PillarConfig pillars;
        [SerializeField] private UnitCatalog units;
        [SerializeField, Min(0)] private float startingEnergy;
        [SerializeField, Min(0)] private float energyPerSecond;
        [SerializeField] private float minZoom;
        [SerializeField] private float maxZoom;
        [SerializeField] private float focusZoom;

        public MapConfig Map => map;
        public PillarConfig Pillars => pillars;
        public UnitCatalog Units => units;
        public float StartingEnergy => startingEnergy;
        public float EnergyPerSecond => energyPerSecond;
        public float MinZoom => minZoom;
        public float MaxZoom => maxZoom;
        public float FocusZoom => focusZoom;
    }
}
