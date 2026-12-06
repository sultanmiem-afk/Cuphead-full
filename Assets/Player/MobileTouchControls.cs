using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using System.Collections.Generic;

public class MobileTouchControls : MonoBehaviour
{
    private PlayerStateManager player;
    private Canvas canvas;
    private RectTransform canvasRect;
    private RectTransform stickRoot;
    private RectTransform stickKnob;
    private bool stickHeld;
    private bool autoFire;
    private bool editMode;
    private Image fireButtonImage;
    private GameObject settingsPanel;
    private Text editButtonText;

    private readonly Dictionary<string, RectTransform> controls = new Dictionary<string, RectTransform>();
    private readonly Dictionary<string, Vector2> defaultPositions = new Dictionary<string, Vector2>();
    private readonly List<Image> controlImages = new List<Image>();
    private float controlScale = 1f;
    private float controlOpacity = 0.72f;

    private const string ScaleKey = "Cuphead.MobileControls.Scale";
    private const string OpacityKey = "Cuphead.MobileControls.Opacity";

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
        canvasRect = root.GetComponent<RectTransform>();

        var scaler = root.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(960, 540);
        scaler.matchWidthOrHeight = 0.5f;

        controlScale = PlayerPrefs.GetFloat(ScaleKey, 1f);
        controlOpacity = PlayerPrefs.GetFloat(OpacityKey, 0.72f);

        // Movement stick is grouped so its base and knob move together.
        stickRoot = CreateControlRoot("MOVE", new Vector2(0.13f, 0.22f), new Vector2(150, 150));
        var stickBase = MakeImage("Stick Base", stickRoot, Vector2.zero, new Vector2(150, 150),
            new Color(0.08f, 0.08f, 0.08f, 0.42f), true);
        stickKnob = MakeImage("Stick Knob", stickRoot, Vector2.zero, new Vector2(64, 64),
            new Color(1f, 1f, 1f, 0.65f), true).rectTransform;
        AddPointerEvents(stickBase, OnStickDown, OnStickDrag, OnStickUp);
        AddDragEvents(stickBase, "MOVE");

        MakeToggleButton("AUTO FIRE", "FIRE", new Vector2(0.88f, 0.22f), new Vector2(112, 112));
        MakeButton("JUMP / PARRY", "JUMP", new Vector2(0.76f, 0.40f), new Vector2(100, 100), player.OnJump);
        MakeButton("DASH", "DASH", new Vector2(0.91f, 0.48f), new Vector2(82, 82), player.OnDash);
        MakeButton("SUPER", "SUPER", new Vector2(0.76f, 0.16f), new Vector2(82, 82), player.OnSuper);

        // Settings button is intentionally outside the editable gameplay controls.
        var settingsRoot = new GameObject("CONTROL SETTINGS", typeof(RectTransform), typeof(Image), typeof(Button));
        settingsRoot.transform.SetParent(canvas.transform, false);
        var settingsRect = settingsRoot.GetComponent<RectTransform>();
        SetRect(settingsRect, new Vector2(0.5f, 0.94f), new Vector2(180, 42));
        var settingsImage = settingsRoot.GetComponent<Image>();
        settingsImage.color = new Color(0.08f, 0.08f, 0.08f, 0.85f);
        var settingsButton = settingsRoot.GetComponent<Button>();
        settingsButton.onClick.AddListener(ToggleSettings);
        AddLabel(settingsRoot.transform, "⚙ CONTROL SETTINGS", 16);

        ApplyControlAppearance();
        BuildSettingsPanel();
    }

    private RectTransform CreateControlRoot(string key, Vector2 anchor, Vector2 size)
    {
        var go = new GameObject(key + " Control", typeof(RectTransform));
        go.transform.SetParent(canvas.transform, false);
        var rect = go.GetComponent<RectTransform>();
        rect.anchorMin = anchor;
        rect.anchorMax = anchor;
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.sizeDelta = size;

        string xKey = "Cuphead.MobileControls." + key + ".X";
        string yKey = "Cuphead.MobileControls." + key + ".Y";
        rect.anchoredPosition = new Vector2(
            PlayerPrefs.GetFloat(xKey, 0f),
            PlayerPrefs.GetFloat(yKey, 0f));

        controls[key] = rect;
        defaultPositions[key] = Vector2.zero;
        return rect;
    }

    private void SetRect(RectTransform rect, Vector2 anchor, Vector2 size)
    {
        rect.anchorMin = anchor;
        rect.anchorMax = anchor;
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = Vector2.zero;
        rect.sizeDelta = size;
    }

    private Image MakeImage(string objectName, Transform parent, Vector2 position, Vector2 size, Color color, bool editable)
    {
        var go = new GameObject(objectName, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(parent, false);
        var rect = go.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
        var image = go.GetComponent<Image>();
        image.color = color;
        if (editable) controlImages.Add(image);
        return image;
    }

    private void MakeButton(string label, string key, Vector2 anchor, Vector2 size, UnityEngine.Events.UnityAction action)
    {
        var controlRoot = CreateControlRoot(key, anchor, size);
        var image = MakeImage(label, controlRoot, Vector2.zero, size,
            new Color(0.12f, 0.12f, 0.12f, controlOpacity), true);
        var button = image.gameObject.AddComponent<Button>();
        button.onClick.AddListener(() => { if (!editMode) action(); });
        AddLabel(image.transform, label, 16);
        AddDragEvents(image, key);
    }

    private void MakeToggleButton(string label, string key, Vector2 anchor, Vector2 size)
    {
        var controlRoot = CreateControlRoot(key, anchor, size);
        fireButtonImage = MakeImage(label, controlRoot, Vector2.zero, size,
            new Color(0.12f, 0.12f, 0.12f, controlOpacity), true);
        var button = fireButtonImage.gameObject.AddComponent<Button>();
        button.onClick.AddListener(ToggleAutoFire);
        AddLabel(fireButtonImage.transform, label, 16);
        AddDragEvents(fireButtonImage, key);
    }

    private void AddLabel(Transform parent, string value, int fontSize)
    {
        var go = new GameObject("Label", typeof(RectTransform), typeof(Text));
        go.transform.SetParent(parent, false);
        var rect = go.GetComponent<RectTransform>();
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
        var text = go.GetComponent<Text>();
        text.text = value;
        text.alignment = TextAnchor.MiddleCenter;
        text.color = Color.white;
        text.font = Resources.GetBuiltinResource<Font>("Arial.ttf");
        text.resizeTextForBestFit = true;
        text.fontSize = fontSize;
        text.raycastTarget = false;
    }

    private void ToggleAutoFire()
    {
        if (editMode) return;
        autoFire = !autoFire;
        player.SetShooting(autoFire);
        if (fireButtonImage != null)
        {
            fireButtonImage.color = autoFire
                ? new Color(0.12f, 0.55f, 0.18f, Mathf.Max(0.25f, controlOpacity))
                : new Color(0.12f, 0.12f, 0.12f, controlOpacity);
        }
    }

    private void AddPointerEvents(Image image, System.Action<PointerEventData> down,
        System.Action<PointerEventData> drag, System.Action<PointerEventData> up)
    {
        var trigger = image.gameObject.AddComponent<EventTrigger>();
        if (down != null) AddEntry(trigger, EventTriggerType.PointerDown, data => down((PointerEventData)data));
        if (drag != null) AddEntry(trigger, EventTriggerType.Drag, data => drag((PointerEventData)data));
        if (up != null) AddEntry(trigger, EventTriggerType.PointerUp, data => up((PointerEventData)data));
    }

    private void AddDragEvents(Image image, string key)
    {
        var trigger = image.gameObject.GetComponent<EventTrigger>();
        if (trigger == null) trigger = image.gameObject.AddComponent<EventTrigger>();
        AddEntry(trigger, EventTriggerType.Drag, data => DragControl(key, (PointerEventData)data));
        AddEntry(trigger, EventTriggerType.EndDrag, data => SaveControlPosition(key));
    }

    private void AddEntry(EventTrigger trigger, EventTriggerType type, System.Action<BaseEventData> callback)
    {
        var entry = new EventTrigger.Entry { eventID = type };
        entry.callback.AddListener(data => callback(data));
        trigger.triggers.Add(entry);
    }

    private void DragControl(string key, PointerEventData data)
    {
        if (!editMode || !controls.ContainsKey(key)) return;
        RectTransformUtility.ScreenPointToLocalPointInRectangle(
            canvasRect, data.position, data.pressEventCamera, out var local);
        var anchorOffset = new Vector2((controls[key].anchorMin.x - 0.5f) * canvasRect.rect.width,\n            (controls[key].anchorMin.y - 0.5f) * canvasRect.rect.height);\n        controls[key].anchoredPosition = local - anchorOffset;
    }

    private void SaveControlPosition(string key)
    {
        if (!controls.ContainsKey(key)) return;
        var position = controls[key].anchoredPosition;
        PlayerPrefs.SetFloat("Cuphead.MobileControls." + key + ".X", position.x);
        PlayerPrefs.SetFloat("Cuphead.MobileControls." + key + ".Y", position.y);
        PlayerPrefs.Save();
    }

    private void OnStickDown(PointerEventData data)
    {
        if (editMode) return;
        stickHeld = true;
        UpdateStick(data);
    }

    private void OnStickDrag(PointerEventData data)
    {
        if (editMode) return;
        UpdateStick(data);
    }

    private void OnStickUp(PointerEventData data)
    {
        stickHeld = false;
        stickKnob.anchoredPosition = Vector2.zero;
        if (player != null) player.ApplyMove(Vector2.zero);
    }

    private void UpdateStick(PointerEventData data)
    {
        RectTransformUtility.ScreenPointToLocalPointInRectangle(
            stickRoot, data.position, data.pressEventCamera, out var local);
        const float radius = 48f;
        var delta = Vector2.ClampMagnitude(local, radius);
        stickKnob.anchoredPosition = delta;
        player.ApplyMove(new Vector2(delta.x / radius, delta.y / radius));
    }

    private void ToggleSettings()
    {
        if (settingsPanel != null) settingsPanel.SetActive(!settingsPanel.activeSelf);
    }

    private void BuildSettingsPanel()
    {
        settingsPanel = new GameObject("Control Settings Panel", typeof(RectTransform), typeof(Image));
        settingsPanel.transform.SetParent(canvas.transform, false);
        var panelRect = settingsPanel.GetComponent<RectTransform>();
        SetRect(panelRect, new Vector2(0.5f, 0.5f), new Vector2(420, 300));
        settingsPanel.GetComponent<Image>().color = new Color(0.04f, 0.04f, 0.04f, 0.96f);

        var title = CreatePanelText("TITLE", "TOUCH CONTROL SETTINGS", new Vector2(0, 112), new Vector2(380, 38), 22);
        CreatePanelText("SIZE LABEL", "BUTTON SIZE", new Vector2(-130, 65), new Vector2(150, 28), 16);
        var sizeSlider = CreateSlider(new Vector2(55, 65), controlScale, 0.65f, 1.6f);
        sizeSlider.onValueChanged.AddListener(value => { controlScale = value; ApplyControlAppearance(); SaveAppearance(); });

        CreatePanelText("OPACITY LABEL", "TRANSPARENCY", new Vector2(-130, 5), new Vector2(150, 28), 16);
        var opacitySlider = CreateSlider(new Vector2(55, 5), controlOpacity, 0.15f, 1f);
        opacitySlider.onValueChanged.AddListener(value => { controlOpacity = value; ApplyControlAppearance(); SaveAppearance(); });

        var editObject = new GameObject("EDIT LAYOUT", typeof(RectTransform), typeof(Image), typeof(Button));
        editObject.transform.SetParent(settingsPanel.transform, false);
        SetRect(editObject.GetComponent<RectTransform>(), new Vector2(0.5f, 0.5f), new Vector2(170, 42));
        editObject.GetComponent<Image>().color = new Color(0.18f, 0.38f, 0.65f, 1f);
        editButtonText = AddTextLabel(editObject.transform, "EDIT LAYOUT", 16);
        editObject.GetComponent<Button>().onClick.AddListener(ToggleEditMode);

        var resetObject = new GameObject("RESET", typeof(RectTransform), typeof(Image), typeof(Button));
        resetObject.transform.SetParent(settingsPanel.transform, false);
        SetRect(resetObject.GetComponent<RectTransform>(), new Vector2(0.28f, 0.19f), new Vector2(130, 38));
        resetObject.GetComponent<Image>().color = new Color(0.55f, 0.16f, 0.12f, 1f);
        AddLabel(resetObject.transform, "RESET", 16);
        resetObject.GetComponent<Button>().onClick.AddListener(ResetControls);

        var closeObject = new GameObject("CLOSE", typeof(RectTransform), typeof(Image), typeof(Button));
        closeObject.transform.SetParent(settingsPanel.transform, false);
        SetRect(closeObject.GetComponent<RectTransform>(), new Vector2(0.72f, 0.19f), new Vector2(130, 38));
        closeObject.GetComponent<Image>().color = new Color(0.25f, 0.25f, 0.25f, 1f);
        AddLabel(closeObject.transform, "CLOSE", 16);
        closeObject.GetComponent<Button>().onClick.AddListener(() => settingsPanel.SetActive(false));

        settingsPanel.SetActive(false);
    }

    private Text AddTextLabel(Transform parent, string value, int fontSize)
    {
        var go = new GameObject("Label", typeof(RectTransform), typeof(Text));
        go.transform.SetParent(parent, false);
        var rect = go.GetComponent<RectTransform>();
        rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero; rect.offsetMax = Vector2.zero;
        var text = go.GetComponent<Text>();
        text.text = value; text.alignment = TextAnchor.MiddleCenter;
        text.color = Color.white;
        text.font = Resources.GetBuiltinResource<Font>("Arial.ttf");
        text.resizeTextForBestFit = true; text.fontSize = fontSize;
        text.raycastTarget = false;
        return text;
    }

    private Text CreatePanelText(string objectName, string value, Vector2 position, Vector2 size, int fontSize)
    {
        var go = new GameObject(objectName, typeof(RectTransform), typeof(Text));
        go.transform.SetParent(settingsPanel.transform, false);
        var rect = go.GetComponent<RectTransform>();
        SetRect(rect, new Vector2(0.5f, 0.5f), size);
        rect.anchoredPosition = position;
        var text = go.GetComponent<Text>();
        text.text = value; text.alignment = TextAnchor.MiddleCenter;
        text.color = Color.white;
        text.font = Resources.GetBuiltinResource<Font>("Arial.ttf");
        text.fontSize = fontSize; text.resizeTextForBestFit = true;
        return text;
    }

    private Slider CreateSlider(Vector2 position, float value, float min, float max)
    {
        var go = new GameObject("Slider", typeof(RectTransform), typeof(Slider));
        go.transform.SetParent(settingsPanel.transform, false);
        var rect = go.GetComponent<RectTransform>();
        SetRect(rect, new Vector2(0.5f, 0.5f), new Vector2(190, 24));
        rect.anchoredPosition = position;

        var background = MakeChildImage(go.transform, "Background", new Color(0.3f, 0.3f, 0.3f, 1f));
        Stretch(background.rectTransform);
        var fillArea = new GameObject("Fill Area", typeof(RectTransform));
        fillArea.transform.SetParent(go.transform, false);
        var fillRect = fillArea.GetComponent<RectTransform>();
        fillRect.anchorMin = Vector2.zero; fillRect.anchorMax = Vector2.one;
        fillRect.offsetMin = new Vector2(5, 5); fillRect.offsetMax = new Vector2(-5, -5);
        var fill = MakeChildImage(fillArea.transform, "Fill", new Color(0.25f, 0.65f, 0.9f, 1f));
        fill.rectTransform.anchorMin = new Vector2(0, 0); fill.rectTransform.anchorMax = new Vector2(0, 1);
        fill.rectTransform.pivot = new Vector2(0, 0.5f); fill.rectTransform.sizeDelta = Vector2.zero;
        var handleArea = new GameObject("Handle Slide Area", typeof(RectTransform));
        handleArea.transform.SetParent(go.transform, false);
        var handleAreaRect = handleArea.GetComponent<RectTransform>();
        handleAreaRect.anchorMin = Vector2.zero; handleAreaRect.anchorMax = Vector2.one;
        handleAreaRect.offsetMin = new Vector2(10, 0); handleAreaRect.offsetMax = new Vector2(-10, 0);
        var handle = MakeChildImage(handleArea.transform, "Handle", Color.white);
        handle.rectTransform.anchorMin = Vector2.zero; handle.rectTransform.anchorMax = Vector2.one;
        handle.rectTransform.sizeDelta = new Vector2(20, 28);

        var slider = go.GetComponent<Slider>();
        slider.fillRect = fill.rectTransform;
        slider.handleRect = handle.rectTransform;
        slider.targetGraphic = handle;
        slider.minValue = min; slider.maxValue = max;
        slider.value = value;
        return slider;
    }

    private void Stretch(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero; rect.offsetMax = Vector2.zero;
    }

    private Image MakeChildImage(Transform parent, string objectName, Color color)
    {
        var go = new GameObject(objectName, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(parent, false);
        var image = go.GetComponent<Image>();
        image.color = color;
        return image;
    }

    private void ApplyControlAppearance()
    {
        foreach (var pair in controls)
        {
            pair.Value.localScale = Vector3.one * controlScale;
        }
        foreach (var image in controlImages)
        {
            if (image == null) continue;
            var color = image.color;
            color.a = image.gameObject.name == "Stick Base" ? 0.42f * controlOpacity / 0.72f : controlOpacity;
            image.color = color;
        }
        if (fireButtonImage != null && !autoFire)
            fireButtonImage.color = new Color(0.12f, 0.12f, 0.12f, controlOpacity);
    }

    private void SaveAppearance()
    {
        PlayerPrefs.SetFloat(ScaleKey, controlScale);
        PlayerPrefs.SetFloat(OpacityKey, controlOpacity);
        PlayerPrefs.Save();
    }

    private void ToggleEditMode()
    {
        editMode = !editMode;
        editButtonText.text = editMode ? "DONE - PLAY" : "EDIT LAYOUT";
        if (editMode && autoFire)
        {
            autoFire = false;
            player.SetShooting(false);
            ApplyControlAppearance();
        }
    }

    private void ResetControls()
    {
        foreach (var pair in controls)
        {
            pair.Value.anchoredPosition = defaultPositions[pair.Key];
            PlayerPrefs.DeleteKey("Cuphead.MobileControls." + pair.Key + ".X");
            PlayerPrefs.DeleteKey("Cuphead.MobileControls." + pair.Key + ".Y");
        }
        controlScale = 1f;
        controlOpacity = 0.72f;
        PlayerPrefs.DeleteKey(ScaleKey);
        PlayerPrefs.DeleteKey(OpacityKey);
        PlayerPrefs.Save();
        ApplyControlAppearance();
        if (settingsPanel != null)
        {
            var sliders = settingsPanel.GetComponentsInChildren<Slider>(true);
            if (sliders.Length > 0) sliders[0].SetValueWithoutNotify(controlScale);
            if (sliders.Length > 1) sliders[1].SetValueWithoutNotify(controlOpacity);
        }
        editMode = false;
        if (editButtonText != null) editButtonText.text = "EDIT LAYOUT";
    }
}
