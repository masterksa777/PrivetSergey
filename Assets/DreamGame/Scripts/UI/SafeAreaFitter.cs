using UnityEngine;

namespace DreamGame.UI
{
    // Attach to a stretch panel directly below the full-screen overlay Canvas.
    [RequireComponent(typeof(RectTransform))]
    public sealed class SafeAreaFitter : MonoBehaviour
    {
        private RectTransform panel;

        private void OnEnable()
        {
            panel = (RectTransform)transform;
            ApplySafeArea();
        }

        private void Update()
        {
            ApplySafeArea();
        }

        private void ApplySafeArea()
        {
            var size = new Vector2(Screen.width, Screen.height);
            var area = Screen.safeArea;
            if (size.x <= 0 || size.y <= 0 || area.width <= 0 || area.height <= 0)
                return;

            var min = area.min / size;
            var max = area.max / size;
            if (panel.anchorMin == min && panel.anchorMax == max)
                return;

            panel.anchorMin = min;
            panel.anchorMax = max;
            panel.offsetMin = panel.offsetMax = Vector2.zero;
        }
    }
}
