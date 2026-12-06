using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using System.Collections.Generic;

// Adds a landscape-friendly touch HUD at runtime. No scene/prefab editing is required.
public class MobileTouchControls : MonoBehaviour
{
    private PlayerStateManager player;
    private Canvas canvas;
    private RectTransform stickKnob;
    private Vector2 stickStart;
    private bool stickHeld;
    private bool autoFire;
    private Image fireButtonImage;

    private void Awake()
    {
        player = GetComponent<PlayerStateManager>();
        if (Application.isMobilePlatform) BuildHud();
    }

    private void OnDisable()
    {
        if (player != null && autoFire)
        {
            autoFire = false;
            player.SetShooting(false);
        }
        if (canvas != null) Destroy(canvas.gameObject);
    }

    private void BuildHud()
    {
        if (FindObjectOfType<EventSystem>() == null)
        {
            var eventSystem = new GameObject("Mobile EventSystem");
            eventSystem.AddComponent<EventSystem>();
            eventSystem.AddComponent<InputSystemUIInputModule>();
        }

        var root = new GameObject("Mobile Touch HUD", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        canvas = root.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 100;
        var scaler = root.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(960, 540);
        scaler.matchWidthOrHeight = 0.5f;

        // Left virtual stick.
        var baseImage = MakeImage("Move Stick", new Vector2(0.13f, 0.22f), new Vector2(150, 150), new Color(0.08f,0.08f,0.08f,0.42f));
        stickKnob = MakeImage("Stick Knob", new Vector2(0.13f, 0.22f), new Vector2(64,64), new Color(1,1,1,0.65f)).rectTransform;
        stickStart = Vector2.zero;
        AddPointerEvents(baseImage, OnStickDown, OnStickDrag, OnStickUp);

        // Tap once to toggle continuous automatic fire on or off.
        MakeToggleButton("AUTO FIRE", new Vector2(0.88f,0.22f), new Vector2(112,112));
        MakeButton("JUMP / PARRY", new Vector2(0.76f,0.40f), new Vector2(100,100), player.OnJump);
        MakeButton("DASH", new Vector2(0.91f,0.48f), new Vector2(82,82), player.OnDash);
        MakeButton("SUPER", new Vector2(0.76f,0.16f), new Vector2(82,82), player.OnSuper);
    }

    Image MakeImage(string objectName, Vector2 anchor, Vector2 size, Color color)
    {
        var go = new GameObject(objectName, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(canvas.transform, false);
        var rect = go.GetComponent<RectTransform>();
        rect.anchorMin = anchor; rect.anchorMax = anchor; rect.pivot = new Vector2(0.5f,0.5f);
        rect.anchoredPosition = Vector2.zero; rect.sizeDelta = size;
        var image = go.GetComponent<Image>(); image.color = color;
        return image;
    }

    void MakeButton(string label, Vector2 anchor, Vector2 size, UnityEngine.Events.UnityAction action)
    {
        var image = MakeImage(label, anchor, size, new Color(0.12f,0.12f,0.12f,0.62f));
        AddPointerEvents(image, null, null, null);
        var button = image.gameObject.AddComponent<Button>();
        button.onClick.AddListener(action);
        AddLabel(image.transform, label);
    }

    void MakeToggleButton(string label, Vector2 anchor, Vector2 size)
    {
        fireButtonImage = MakeImage(label, anchor, size, new Color(0.12f,0.12f,0.12f,0.72f));
        var button = fireButtonImage.gameObject.AddComponent<Button>();
        button.onClick.AddListener(ToggleAutoFire);
        AddLabel(fireButtonImage.transform, label);
    }

    void ToggleAutoFire()
    {
        autoFire = !autoFire;
        player.SetShooting(autoFire);
        if (fireButtonImage != null)
        {
            fireButtonImage.color = autoFire
                ? new Color(0.12f, 0.55f, 0.18f, 0.88f)
                : new Color(0.12f, 0.12f, 0.12f, 0.72f);
        }
    }

    void AddLabel(Transform parent, string value)
    {
        var go = new GameObject("Label", typeof(RectTransform), typeof(Text));
        go.transform.SetParent(parent, false);
        var rect = go.GetComponent<RectTransform>();
        rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one; rect.offsetMin = Vector2.zero; rect.offsetMax = Vector2.zero;
        var text = go.GetComponent<Text>();
        text.text = value; text.alignment = TextAnchor.MiddleCenter; text.color = Color.white;
        text.font = Resources.GetBuiltinResource<Font>("Arial.ttf");
        text.resizeTextForBestFit = true; text.fontSize = 20;
        text.raycastTarget = false;
    }

    void AddPointerEvents(Image image, System.Action<PointerEventData> down, System.Action<PointerEventData> drag, System.Action<PointerEventData> up)
    {
        var trigger = image.gameObject.AddComponent<EventTrigger>();
        if (down != null) AddEntry(trigger, EventTriggerType.PointerDown, down);
        if (drag != null) AddEntry(trigger, EventTriggerType.Drag, drag);
        if (up != null) AddEntry(trigger, EventTriggerType.PointerUp, up);
    }

    void AddEntry(EventTrigger trigger, EventTriggerType type, System.Action<PointerEventData> callback)
    {
        var entry = new EventTrigger.Entry { eventID = type };
        entry.callback.AddListener(data => callback((PointerEventData)data));
        trigger.triggers.Add(entry);
    }

    void OnStickDown(PointerEventData data) { stickHeld = true; UpdateStick(data); }
    void OnStickDrag(PointerEventData data) { UpdateStick(data); }
    void OnStickUp(PointerEventData data)
    {
        stickHeld = false;
        stickKnob.anchoredPosition = Vector2.zero;
        player.ApplyMove(Vector2.zero);
    }

    void UpdateStick(PointerEventData data)
    {
        RectTransformUtility.ScreenPointToLocalPointInRectangle(
            (RectTransform)stickKnob.parent, data.position, data.pressEventCamera, out var local);
        var canvasRect = (RectTransform)canvas.transform;
        // Convert the 13% / 22% anchor position to canvas-local coordinates (pivot is centered).
        var center = new Vector2(canvasRect.rect.width * (0.13f - 0.5f), canvasRect.rect.height * (0.22f - 0.5f));
        var delta = local - center;
        var radius = 48f;
        delta = Vector2.ClampMagnitude(delta, radius);
        stickKnob.anchoredPosition = delta;
        player.ApplyMove(new Vector2(delta.x / radius, delta.y / radius));
    }
}
