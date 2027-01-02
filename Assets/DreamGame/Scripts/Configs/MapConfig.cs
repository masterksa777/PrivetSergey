using UnityEngine;

namespace DreamGame.Configs
{
    [CreateAssetMenu(menuName = "Dream Game/Map")]
    public sealed class MapConfig : ScriptableObject
    {
        [SerializeField, Min(1)] private int width;
        [SerializeField, Min(1)] private int height;
        [SerializeField, Min(2)] private int pillarCount;
        [SerializeField, Min(0)] private float minPillarDistance;
        [SerializeField, Min(0)] private float minSpawnDistance;

        public int Width => width;
        public int Height => height;
        public int PillarCount => pillarCount;
        public float MinPillarDistance => minPillarDistance;
        public float MinSpawnDistance => minSpawnDistance;
    }
}
