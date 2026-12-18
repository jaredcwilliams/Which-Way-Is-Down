using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
#if UNITY_EDITOR
using UnityEditor;
#endif

public class MainMenu : MonoBehaviour
{
    [Serializable]
    public class MenuTheme
    {
        [Header("Colors")]
        public Color background = new Color(0.012f, 0.018f, 0.025f);
        public Color text = new Color(0.94f, 0.97f, 0.98f);
        public Color secondaryTextAndBorders = new Color(0.53f, 0.61f, 0.65f);
        public Color gravityAccent = new Color(1f, 0.73f, 0.03f);
        public Color button = new Color(0.07f, 0.11f, 0.13f);
        [Header("Artwork and typography")]
        public Sprite backgroundArtwork;
        [Range(0f, 1f)] public float artworkOpacity = 0.25f;
        public Font font;
        [Header("Motion")]
        [Min(0f)] public float rotationSpeed = 3f;
        [Min(0f)] public float floatDistance = 7f;
    }

    [Serializable]
    public class Level
    {
        public string displayName = "New Level";
#if UNITY_EDITOR
        public SceneAsset scene;
#endif
        [HideInInspector] public string scenePath;
    }

    [Tooltip("Add a display name and scene for each playable level.")]
    public List<Level> levels = new List<Level>();
    [Header("Menu Theme")]
    [Tooltip("Set these colors and optional artwork to match the final level design.")]
    public MenuTheme theme = new MenuTheme();
    private Color white => theme.text;
    private Color muted => theme.secondaryTextAndBorders;
    private Color accent => theme.gravityAccent;
    private Font font;
    private RectTransform ornament;
    private RectTransform gravityField;
    private RectTransform menuPanel;
    private RectTransform levelPanel;
    private bool quitting;

#if UNITY_EDITOR
    private void OnValidate()
    {
        foreach (Level level in levels)
            level.scenePath = level.scene != null ? AssetDatabase.GetAssetPath(level.scene) : string.Empty;
    }
#endif

    private void Awake()
    {
        if (theme == null) theme = new MenuTheme();
        font = theme.font != null ? theme.font : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        Camera menuCamera = FindAnyObjectByType<Camera>();
        if (menuCamera == null)
        {
            menuCamera = new GameObject("Menu Camera", typeof(Camera)).GetComponent<Camera>();
            menuCamera.transform.SetParent(transform);
            menuCamera.clearFlags = CameraClearFlags.SolidColor;
            menuCamera.backgroundColor = Color.black;
            menuCamera.cullingMask = 0;
        }
        if (FindAnyObjectByType<AudioListener>() == null)
            menuCamera.gameObject.AddComponent<AudioListener>();
        if (FindAnyObjectByType<EventSystem>() == null)
        {
            GameObject events = new GameObject("Event System", typeof(EventSystem), typeof(InputSystemUIInputModule));
            events.transform.SetParent(transform);
            events.GetComponent<InputSystemUIInputModule>().AssignDefaultActions();
        }
        Build();
    }

    private void Update()
    {
        if (ornament != null)
        {
            ornament.localRotation = Quaternion.Euler(0, 0, Time.unscaledTime * theme.rotationSpeed);
            ornament.anchoredPosition = new Vector2(0, 60 + Mathf.Sin(Time.unscaledTime * 0.6f) * theme.floatDistance);
        }
        if (gravityField != null)
            gravityField.localRotation = Quaternion.Euler(0, 0, 18f - Time.unscaledTime * theme.rotationSpeed * 0.25f);
        if (levelPanel != null && levelPanel.gameObject.activeSelf && Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
            ShowLevels(false);
    }

    private void Build()
    {
        GameObject canvasObject = new GameObject("Menu Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        canvasObject.transform.SetParent(transform);
        Canvas canvas = canvasObject.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;
        RectTransform root = canvasObject.GetComponent<RectTransform>();

        Image background = Block("Theme Background", root, theme.background, Vector2.zero, Vector2.one);
        background.raycastTarget = false;
        if (theme.backgroundArtwork != null)
        {
            Image artwork = Block("Theme Artwork", root, new Color(1f, 1f, 1f, theme.artworkOpacity), Vector2.zero, Vector2.one);
            artwork.sprite = theme.backgroundArtwork;
            artwork.raycastTarget = false;
        }
        BuildGravityBackdrop(root);
        MakeLine(root, new Vector2(0.045f, 0.07f), new Vector2(0.955f, 0.07f), muted, 1);
        MakeLine(root, new Vector2(0.045f, 0.93f), new Vector2(0.955f, 0.93f), muted, 1);
        MakeLine(root, new Vector2(0.045f, 0.07f), new Vector2(0.045f, 0.93f), muted, 1);
        MakeLine(root, new Vector2(0.955f, 0.07f), new Vector2(0.955f, 0.93f), muted, 1);
        Text corner = Label(root, "01 / GRAVITY", 22, muted, TextAnchor.MiddleLeft);
        SetRect(corner.rectTransform, new Vector2(0.065f, 0.88f), new Vector2(0.3f, 0.92f));
        Text version = Label(root, "WHICH WAY IS DOWN", 18, muted, TextAnchor.MiddleRight);
        SetRect(version.rectTransform, new Vector2(0.7f, 0.08f), new Vector2(0.93f, 0.12f));

        ornament = new GameObject("Floating Gravity Mark", typeof(RectTransform)).GetComponent<RectTransform>();
        ornament.SetParent(root, false);
        ornament.anchorMin = ornament.anchorMax = new Vector2(0.5f, 0.5f);
        ornament.sizeDelta = new Vector2(115, 115);
        for (int i = 0; i < 4; i++)
        {
            Image edge = Block("Mark Edge", ornament, accent, Vector2.zero, Vector2.zero);
            RectTransform rect = edge.rectTransform;
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = new Vector2(74, 2);
            rect.anchoredPosition = Quaternion.Euler(0, 0, i * 90f) * new Vector2(0, 37);
            rect.localRotation = Quaternion.Euler(0, 0, i * 90f);
            edge.raycastTarget = false;
        }

        menuPanel = Panel(root, "Main Menu");
        Text title = Label(menuPanel, "WHICH WAY\nIS DOWN", 76, white, TextAnchor.MiddleCenter);
        SetRect(title.rectTransform, new Vector2(0.16f, 0.53f), new Vector2(0.84f, 0.83f));
        Text subtitle = Label(menuPanel, "A GRAVITY PUZZLE", 23, accent, TextAnchor.MiddleCenter);
        SetRect(subtitle.rectTransform, new Vector2(0.2f, 0.49f), new Vector2(0.8f, 0.55f));
        Button play = MenuButton(menuPanel, "PLAY", new Vector2(0.36f, 0.36f), new Vector2(0.64f, 0.43f), LoadFirstLevel);
        play.interactable = FirstAvailableLevel() != null;
        MenuButton(menuPanel, "LEVEL SELECT", new Vector2(0.36f, 0.26f), new Vector2(0.64f, 0.33f), () => ShowLevels(true));
        MenuButton(menuPanel, "QUIT", new Vector2(0.36f, 0.16f), new Vector2(0.64f, 0.23f), Quit);
        if (!play.interactable)
        {
            Text pending = Label(menuPanel, "LEVELS COMING SOON", 18, muted, TextAnchor.MiddleCenter);
            SetRect(pending.rectTransform, new Vector2(0.2f, 0.09f), new Vector2(0.8f, 0.14f));
        }

        levelPanel = Panel(root, "Level Select");
        Text heading = Label(levelPanel, "SELECT A LEVEL", 58, white, TextAnchor.MiddleCenter);
        SetRect(heading.rectTransform, new Vector2(0.1f, 0.74f), new Vector2(0.9f, 0.85f));
        List<Level> available = levels.FindAll(IsAvailable);
        if (available.Count == 0)
        {
            Text empty = Label(levelPanel, "LEVELS COMING SOON", 24, muted, TextAnchor.MiddleCenter);
            SetRect(empty.rectTransform, new Vector2(0.15f, 0.45f), new Vector2(0.85f, 0.55f));
        }
        else
        {
            RectTransform viewport = Panel(levelPanel, "Level List");
            SetRect(viewport, new Vector2(0.25f, 0.23f), new Vector2(0.75f, 0.7f));
            ScrollRect scroll = viewport.gameObject.AddComponent<ScrollRect>();
            RectTransform content = Panel(viewport, "Content");
            content.anchorMin = new Vector2(0, 1);
            content.anchorMax = new Vector2(1, 1);
            content.pivot = new Vector2(0.5f, 1);
            content.anchoredPosition = Vector2.zero;
            content.sizeDelta = new Vector2(0, available.Count * 84);
            scroll.content = content;
            scroll.horizontal = false;
            scroll.vertical = true;
            for (int i = 0; i < available.Count; i++)
            {
                Level level = available[i];
                Button button = MenuButton(content, string.Format("{0:00}   {1}", i + 1, level.displayName), Vector2.zero, Vector2.zero, () => Load(level));
                RectTransform rect = button.GetComponent<RectTransform>();
                rect.anchorMin = new Vector2(0, 1);
                rect.anchorMax = new Vector2(1, 1);
                rect.pivot = new Vector2(0.5f, 1);
                rect.anchoredPosition = new Vector2(0, -i * 84);
                rect.sizeDelta = new Vector2(0, 72);
            }
        }
        MenuButton(levelPanel, "BACK", new Vector2(0.38f, 0.11f), new Vector2(0.62f, 0.18f), () => ShowLevels(false));
        ShowLevels(false);
    }

    private Level FirstAvailableLevel() => levels.Find(IsAvailable);
    private static bool IsAvailable(Level level) => !string.IsNullOrEmpty(level.scenePath) && Application.CanStreamedLevelBeLoaded(level.scenePath);
    private void LoadFirstLevel() { Level level = FirstAvailableLevel(); if (level != null) Load(level); }
    private static void Load(Level level) => SceneManager.LoadScene(level.scenePath);
    private void ShowLevels(bool show) { menuPanel.gameObject.SetActive(!show); levelPanel.gameObject.SetActive(show); }
    private void Quit()
    {
        quitting = true;
        StartCoroutine(QuitAfterClick(GameFlowUI.Instance?.MenuClickDuration ?? 0f));
    }

    private IEnumerator QuitAfterClick(float delay)
    {
        if (delay > 0f) yield return new WaitForSecondsRealtime(delay);
        Application.Quit();
        quitting = false;
    }

    private static RectTransform Panel(Transform parent, string name)
    {
        RectTransform rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        SetRect(rect, Vector2.zero, Vector2.one);
        return rect;
    }

    private Image Block(string name, Transform parent, Color color, Vector2 min, Vector2 max)
    {
        Image image = new GameObject(name, typeof(RectTransform), typeof(Image)).GetComponent<Image>();
        image.transform.SetParent(parent, false);
        image.color = color;
        SetRect(image.rectTransform, min, max);
        return image;
    }

    private void BuildGravityBackdrop(RectTransform root)
    {
        Color faint = new Color(muted.r, muted.g, muted.b, 0.18f);
        Color faintAccent = new Color(accent.r, accent.g, accent.b, 0.24f);

        gravityField = new GameObject("Rotating Gravity Field", typeof(RectTransform)).GetComponent<RectTransform>();
        gravityField.SetParent(root, false);
        gravityField.anchorMin = gravityField.anchorMax = new Vector2(0.77f, 0.53f);
        gravityField.sizeDelta = Vector2.zero;
        gravityField.anchoredPosition = Vector2.zero;
        OutlineSquare(gravityField, 470f, faint, 2f);
        OutlineSquare(gravityField, 340f, faintAccent, 2f);
        OutlineSquare(gravityField, 210f, faint, 2f);

        MakeLine(root, new Vector2(0.18f, 0.27f), new Vector2(0.18f, 0.76f), faint, 2f);
        for (int i = 0; i < 4; i++)
        {
            Image block = Block("Falling Square", root, i == 2 ? faintAccent : faint,
                new Vector2(0.18f, 0.70f - i * 0.12f), new Vector2(0.18f, 0.70f - i * 0.12f));
            block.rectTransform.sizeDelta = Vector2.one * (16f + i * 5f);
            block.rectTransform.localRotation = Quaternion.Euler(0, 0, 45f);
            block.raycastTarget = false;
        }
        for (int i = 0; i < 2; i++)
        {
            Image arrow = Block("Gravity Direction", root, faintAccent,
                new Vector2(0.18f, 0.25f), new Vector2(0.18f, 0.25f));
            arrow.rectTransform.sizeDelta = new Vector2(26, 2);
            arrow.rectTransform.anchoredPosition = new Vector2(i == 0 ? -9 : 9, 8);
            arrow.rectTransform.localRotation = Quaternion.Euler(0, 0, i == 0 ? -45f : 45f);
            arrow.raycastTarget = false;
        }
    }

    private void OutlineSquare(Transform parent, float size, Color color, float thickness)
    {
        RectTransform square = new GameObject("Gravity Orbit", typeof(RectTransform)).GetComponent<RectTransform>();
        square.SetParent(parent, false);
        square.anchorMin = square.anchorMax = new Vector2(0.5f, 0.5f);
        square.sizeDelta = Vector2.one * size;
        square.anchoredPosition = Vector2.zero;
        MakeLine(square, new Vector2(0, 0), new Vector2(1, 0), color, thickness);
        MakeLine(square, new Vector2(1, 0), new Vector2(1, 1), color, thickness);
        MakeLine(square, new Vector2(1, 1), new Vector2(0, 1), color, thickness);
        MakeLine(square, new Vector2(0, 1), new Vector2(0, 0), color, thickness);
    }

    private void MakeLine(Transform parent, Vector2 min, Vector2 max, Color color, float thickness)
    {
        Image line = Block("Border", parent, color, min, max);
        RectTransform rect = line.rectTransform;
        if (Mathf.Approximately(min.x, max.x)) rect.sizeDelta = new Vector2(thickness, 0);
        else rect.sizeDelta = new Vector2(0, thickness);
        line.raycastTarget = false;
    }

    private Text Label(Transform parent, string value, int size, Color color, TextAnchor alignment)
    {
        Text label = new GameObject(value, typeof(RectTransform), typeof(Text)).GetComponent<Text>();
        label.transform.SetParent(parent, false);
        label.font = font;
        label.text = value;
        label.fontSize = size;
        label.color = color;
        label.alignment = alignment;
        label.resizeTextForBestFit = true;
        label.resizeTextMinSize = 12;
        label.resizeTextMaxSize = size;
        label.raycastTarget = false;
        return label;
    }

    private Button MenuButton(Transform parent, string caption, Vector2 min, Vector2 max, Action action)
    {
        Image image = Block(caption, parent, theme.button, min, max);
        Color edge = new Color(muted.r, muted.g, muted.b, 0.7f);
        MakeLine(image.transform, new Vector2(0.015f, 0.10f), new Vector2(0.985f, 0.10f), edge, 1f);
        MakeLine(image.transform, new Vector2(0.015f, 0.90f), new Vector2(0.985f, 0.90f), edge, 1f);
        MakeLine(image.transform, new Vector2(0.015f, 0.10f), new Vector2(0.015f, 0.90f), edge, 1f);
        MakeLine(image.transform, new Vector2(0.985f, 0.10f), new Vector2(0.985f, 0.90f), edge, 1f);
        MakeLine(image.transform, new Vector2(0.015f, 0.90f), new Vector2(0.12f, 0.90f), accent, 2f);
        MakeLine(image.transform, new Vector2(0.015f, 0.63f), new Vector2(0.015f, 0.90f), accent, 2f);
        MakeLine(image.transform, new Vector2(0.88f, 0.10f), new Vector2(0.985f, 0.10f), accent, 2f);
        Image marker = Block("Gravity Marker", image.transform, accent,
            new Vector2(0.08f, 0.5f), new Vector2(0.08f, 0.5f));
        marker.rectTransform.sizeDelta = new Vector2(10, 10);
        marker.rectTransform.localRotation = Quaternion.Euler(0, 0, 45f);
        marker.raycastTarget = false;
        Button button = image.gameObject.AddComponent<Button>();
        ColorBlock colors = button.colors;
        colors.normalColor = Color.white;
        colors.highlightedColor = accent;
        colors.pressedColor = accent;
        colors.disabledColor = new Color(0.3f, 0.3f, 0.3f);
        button.colors = colors;
        button.onClick.AddListener(() =>
        {
            if (quitting) return;
            GameFlowUI.Instance?.PlayMenuClick();
            action();
        });
        Text label = Label(image.transform, caption, 28, white, TextAnchor.MiddleCenter);
        SetRect(label.rectTransform, Vector2.zero, Vector2.one);
        return button;
    }

    private static void SetRect(RectTransform rect, Vector2 min, Vector2 max)
    {
        rect.anchorMin = min;
        rect.anchorMax = max;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
    }
}
