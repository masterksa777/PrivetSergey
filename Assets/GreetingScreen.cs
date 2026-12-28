using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public static class GreetingScreen
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void ShowOnStartup()
    {
        if (SceneManager.GetActiveScene().name != "SampleScene")
            return;

        var greeting = GameObject.Find("Canvas/Greeting");
        if (greeting == null)
            Create();
        else
        {
            AddBackground(greeting.transform.parent);
            AddPowerButton(greeting.transform.parent);
        }

        if (Object.FindObjectOfType<EventSystem>() == null)
            new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));

        var powerButton = GameObject.Find("Canvas/PowerButton");
        if (powerButton != null)
            powerButton.GetComponent<Button>().onClick.AddListener(OpenMainScene);
    }

    private static void OpenMainScene()
    {
        SceneManager.LoadScene("MainScene");
    }

    private static void AddPowerButton(Transform canvas)
    {
        if (!canvas.TryGetComponent<GraphicRaycaster>(out _))
            canvas.gameObject.AddComponent<GraphicRaycaster>();
        if (canvas.Find("PowerButton") != null)
            return;

        var texture = Resources.Load<Texture2D>("Button_power");
        if (texture == null)
        {
            Debug.LogWarning("Не найдена кнопка Button_power в Resources.");
            return;
        }

        var icon = new GameObject("PowerButton", typeof(RawImage)).GetComponent<RawImage>();
        icon.transform.SetParent(canvas, false);
        icon.texture = texture;
        // Квадрат вокруг круглой кнопки в исходном PNG размером 2500 × 3125.
        icon.uvRect = new Rect(125f / 2500f, 580f / 3125f, 2264f / 2500f, 2264f / 3125f);
        icon.gameObject.AddComponent<Button>().targetGraphic = icon;
        icon.gameObject.AddComponent<PowerButtonLayout>();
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
        AddPowerButton(root.transform);
        return root;
    }
}
