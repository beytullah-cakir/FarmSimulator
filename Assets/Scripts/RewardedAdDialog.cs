using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>Modal consent and request blocker, created once and reused.</summary>
public class RewardedAdDialog : MonoBehaviour
{
    private GameObject root;
    private TextMeshProUGUI message;
    private UnityEngine.UI.Button accept, cancel;
    private GameObject previousSelection;

    public void ShowOffer(string reward, Action confirm, Action decline)
    {
        EnsureCreated();
        previousSelection = EventSystem.current != null ? EventSystem.current.currentSelectedGameObject : null;
        root.SetActive(true);
        message.text = reward + "\n\nBu isteğe bağlı ödül için bir reklam izlemek ister misin?";
        Configure(accept, "Reklam izle", confirm);
        Configure(cancel, "Vazgeç", decline);
        if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(cancel.gameObject);
    }
    public void ShowPending()
    {
        message.text = "Reklam hazırlanıyor…";
        accept.gameObject.SetActive(false);
        cancel.gameObject.SetActive(false);
        if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
    }
    public void ShowMessage(string text, Action close)
    {
        message.text = text;
        accept.gameObject.SetActive(false);
        Configure(cancel, "Devam et", close);
        if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(cancel.gameObject);
    }
    public void Hide()
    {
        if (root != null) root.SetActive(false);
        if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(previousSelection);
    }
    private static void Configure(UnityEngine.UI.Button button, string label, Action action)
    {
        button.gameObject.SetActive(true);
        button.GetComponentInChildren<TextMeshProUGUI>().text = label;
        button.onClick.RemoveAllListeners();
        button.onClick.AddListener(() => action?.Invoke());
    }
    private void EnsureCreated()
    {
        if (root != null) return;
        root = new GameObject("RewardedAdDialog", typeof(RectTransform), typeof(Canvas),
            typeof(UnityEngine.UI.CanvasScaler), typeof(UnityEngine.UI.GraphicRaycaster));
        root.transform.SetParent(transform, false);
        var canvas = root.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 30000;
        var scaler = root.GetComponent<UnityEngine.UI.CanvasScaler>();
        scaler.uiScaleMode = UnityEngine.UI.CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(960, 720);
        scaler.matchWidthOrHeight = 0.5f;
        var backdrop = Rect("Backdrop", root.transform, Vector2.zero, Vector2.one);
        backdrop.gameObject.AddComponent<UnityEngine.UI.Image>().color = new Color(0, 0, 0, 0.7f);
        var panel = Rect("Panel", backdrop, new Vector2(0.08f, 0.25f), new Vector2(0.92f, 0.75f));
        panel.gameObject.AddComponent<UnityEngine.UI.Image>().color = new Color(0.12f, 0.2f, 0.15f);
        message = Label("Message", panel, new Vector2(0.06f, 0.35f), new Vector2(0.94f, 0.94f));
        accept = Button("WatchAd", panel, new Vector2(0.06f, 0.08f), new Vector2(0.47f, 0.3f));
        cancel = Button("Cancel", panel, new Vector2(0.53f, 0.08f), new Vector2(0.94f, 0.3f));
    }
    private static RectTransform Rect(string name, Transform parent, Vector2 min, Vector2 max)
    {
        var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.anchorMin = min;
        rect.anchorMax = max;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
        return rect;
    }
    private static TextMeshProUGUI Label(string name, Transform parent, Vector2 min, Vector2 max)
    {
        var label = Rect(name, parent, min, max).gameObject.AddComponent<TextMeshProUGUI>();
        label.font = TMP_Settings.defaultFontAsset;
        label.fontSize = 26;
        label.color = Color.white;
        label.alignment = TextAlignmentOptions.Center;
        label.raycastTarget = false;
        return label;
    }
    private static UnityEngine.UI.Button Button(string name, Transform parent, Vector2 min, Vector2 max)
    {
        var rect = Rect(name, parent, min, max);
        var background = rect.gameObject.AddComponent<UnityEngine.UI.Image>();
        background.color = new Color(0.25f, 0.4f, 0.29f);
        var button = rect.gameObject.AddComponent<UnityEngine.UI.Button>();
        button.targetGraphic = background;
        Label("Label", rect, new Vector2(0.02f, 0.05f), new Vector2(0.98f, 0.95f));
        return button;
    }
}
