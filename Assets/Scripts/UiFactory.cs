using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>Crea por código los pocos elementos de UI que usan las dos escenas.</summary>
public static class UiFactory
{
    public static Canvas CreateCanvas()
    {
        if (Object.FindAnyObjectByType<EventSystem>() == null)
            new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));

        var go = new GameObject("Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        var canvas = go.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        var scaler = go.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;
        return canvas;
    }

    public static Text CreateText(Transform parent, Vector2 anchorMin, Vector2 anchorMax, int size)
    {
        var go = new GameObject("Text", typeof(Text), typeof(Shadow));
        var text = go.GetComponent<Text>();
        text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        text.fontSize = size;
        text.color = Color.white;
        text.raycastTarget = false;
        Place(go.GetComponent<RectTransform>(), parent, anchorMin, anchorMax);
        return text;
    }

    public static Button CreateButton(Transform parent, string label, Vector2 anchorMin, Vector2 anchorMax)
    {
        var go = new GameObject(label, typeof(Image), typeof(Button));
        go.GetComponent<Image>().color = new Color(0.15f, 0.35f, 0.6f, 0.9f);
        Place(go.GetComponent<RectTransform>(), parent, anchorMin, anchorMax);
        var text = CreateText(go.transform, Vector2.zero, Vector2.one, 34);
        text.alignment = TextAnchor.MiddleCenter;
        text.text = label;
        return go.GetComponent<Button>();
    }

    public static void CreateSceneButton(Transform parent, string label, string sceneName)
    {
        CreateButton(parent, label, new Vector2(0.78f, 0.88f), new Vector2(0.98f, 0.97f))
            .onClick.AddListener(() => SceneManager.LoadScene(sceneName));
    }

    static void Place(RectTransform rect, Transform parent, Vector2 anchorMin, Vector2 anchorMax)
    {
        rect.SetParent(parent, false);
        rect.anchorMin = anchorMin;
        rect.anchorMax = anchorMax;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
    }
}
