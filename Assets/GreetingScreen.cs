using UnityEngine;
using UnityEngine.UI;

public static class GreetingScreen
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void ShowOnStartup()
    {
        var greeting = GameObject.Find("Canvas/Greeting");
        if (greeting == null)
            Create();
        else
            AddBackground(greeting.transform.parent);
    }

    private static void AddBackground(Transform canvas)
    {
        if (canvas.Find("GreetingBackground") != null)
            return;

        var photo = Resources.Load<Texture2D>("GreetingBackground");
        if (photo == null)
        {
            Debug.LogWarning("Не найден фон приветствия в Resources.");
            return;
        }

        var background = new GameObject("GreetingBackground", typeof(RawImage)).GetComponent<RawImage>();
        background.texture = photo;
        background.raycastTarget = false;
        var rect = background.rectTransform;
        rect.SetParent(canvas, false);
        rect.SetAsFirstSibling();
        // На широком экране обрезаем больше снизу, чтобы лицо осталось в кадре.
        rect.pivot = new Vector2(0.5f, 0.9f);
        var fitter = background.gameObject.AddComponent<AspectRatioFitter>();
        fitter.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
        fitter.aspectRatio = (float)photo.width / photo.height;
    }

    public static GameObject Create()
    {
        var root = new GameObject("Canvas", typeof(Canvas), typeof(CanvasScaler));
        root.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;

        var scaler = root.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1080, 1920);
        scaler.matchWidthOrHeight = 0.5f;
        AddBackground(root.transform);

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
        var shadow = greeting.gameObject.AddComponent<Shadow>();
        shadow.effectDistance = new Vector2(2, -3);
        return root;
    }
}
