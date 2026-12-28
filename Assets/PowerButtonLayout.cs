using UnityEngine;

[ExecuteAlways]
public sealed class PowerButtonLayout : MonoBehaviour
{
    private const float SizePixels = 64f;
    private Canvas canvas;
    private RectTransform rect;

    private void OnEnable()
    {
        canvas = GetComponentInParent<Canvas>();
        rect = (RectTransform)transform;
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0f);
        ApplySize();
        Canvas.preWillRenderCanvases += ApplySize;
    }

    private void OnDisable()
    {
        Canvas.preWillRenderCanvases -= ApplySize;
    }

    private void ApplySize()
    {
        if (canvas == null || canvas.scaleFactor <= 0f)
            return;

        // CanvasScaler меняет масштаб приветствия, а кнопка сохраняет размер в пикселях.
        float size = SizePixels / canvas.scaleFactor;
        if (rect.sizeDelta != Vector2.one * size)
            rect.sizeDelta = Vector2.one * size;
        if (rect.anchoredPosition != Vector2.up * size)
            rect.anchoredPosition = Vector2.up * size;
    }
}
