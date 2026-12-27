using UnityEngine;
using UnityEngine.UI;

public static class GreetingScreen
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void ShowOnStartup()
    {
        if (GameObject.Find("Canvas/Greeting") == null)
            Create();
    }

    public static GameObject Create()
    {
        var root = new GameObject("Canvas", typeof(Canvas), typeof(CanvasScaler));
        root.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;

        var scaler = root.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1080, 1920);
        scaler.matchWidthOrHeight = 0.5f;

        var greeting = new GameObject("Greeting", typeof(Text)).GetComponent<Text>();
        var rect = greeting.rectTransform;
        rect.SetParent(root.transform, false);
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;

        greeting.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        greeting.text = "Привет Сергей";
        greeting.alignment = TextAnchor.MiddleCenter;
        greeting.color = Color.white;
        greeting.fontSize = 100;
        greeting.resizeTextForBestFit = true;
        greeting.resizeTextMinSize = 12;
        greeting.resizeTextMaxSize = 100;
        greeting.raycastTarget = false;
        return root;
    }
}
