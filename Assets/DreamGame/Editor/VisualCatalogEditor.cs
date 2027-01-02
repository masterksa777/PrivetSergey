using DreamGame.Configs;
using UnityEditor;
using UnityEngine;

namespace DreamGame.Editor
{
    [CustomEditor(typeof(VisualCatalog))]
    public sealed class VisualCatalogEditor : UnityEditor.Editor
    {
        public override void OnInspectorGUI()
        {
            DrawDefaultInspector();
            var visuals = (VisualCatalog)target;
            if (!visuals.PillarPrefab)
                EditorGUILayout.HelpBox("Столб — игровой префаб пока не назначен.", MessageType.Info);

            foreach (UnitTypeId id in System.Enum.GetValues(typeof(UnitTypeId)))
            {
                var item = visuals.Find(id);
                if (item == null || !item.Prefab)
                    EditorGUILayout.HelpBox($"{id} — нет игрового префаба. Вид исключён из визуального запуска.", MessageType.Info);
                if (item == null || !item.UnitIcon || !item.CategoryIcon)
                    EditorGUILayout.HelpBox($"{id} — отсутствует привязка иконки.", MessageType.Warning);
            }
        }
    }
}
