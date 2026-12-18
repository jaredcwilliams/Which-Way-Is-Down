using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public sealed class GameFlowUI : MonoBehaviour
{
    private const string MenuPath = "Assets/Scenes/MainMenu.unity";
    private const string AudioPreference = "GameAudioMuted";
    public static GameFlowUI Instance { get; private set; }
    public static bool IsPaused => Instance != null && (Instance.paused || Instance.finished);

    [Header("Sound Effects")]
    [SerializeField] private AudioClip menuClickSound;
    [SerializeField] private AudioClip levelCompleteSound;
    [SerializeField, Range(0f, 1f)] private float menuClickVolume = 0.5f;
    [SerializeField, Range(0f, 1f)] private float levelCompleteVolume = 0.8f;

    private readonly Color white = new Color(0.94f, 0.97f, 0.98f);
    private readonly Color muted = new Color(0.53f, 0.61f, 0.65f, 0.7f);
    private readonly Color orange = new Color(1f, 0.73f, 0.03f);
    private readonly Color dark = new Color(0.012f, 0.018f, 0.025f);
    private readonly Color buttonColor = new Color(0.07f, 0.11f, 0.13f);
    private AudioSource soundEffects;
    private Font font;
    private Button pauseButton;
    private GameObject pausePanel;
    private GameObject completePanel;
    private Text completionTitle;
    private Text completionSubtitle;
    private Button nextLevelButton;
    private Text nextLevelButtonText;
    private string nextLevelPath;
    private RectTransform pauseGravityField;
    private RectTransform completeGravityField;
    private Text counterText;
    private Text exitText;
    private Text audioText;
    private LevelObjectiveTracker tracker;
    private ThirdPersonCamera cameraControl;
    private PlayerController playerControl;
    private bool cameraWasEnabled;
    private bool playerWasEnabled;
    private bool inLevel;
    private bool paused;
    private bool finished;
    private bool audioMuted;

    public float MenuClickDuration => audioMuted || menuClickSound == null || menuClickVolume == 0f
        ? 0f : menuClickSound.length;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Install()
    {
        if (Instance != null) return;
        var prefab = Resources.Load<GameObject>("GameFlowUI");
        var host = prefab != null ? Instantiate(prefab) : new GameObject("Game Flow UI", typeof(GameFlowUI));
        host.name = "Game Flow UI";
        DontDestroyOnLoad(host);
    }

    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        soundEffects = gameObject.AddComponent<AudioSource>();
        soundEffects.playOnAwake = false;
        font = Resources.Load<Font>("Orbitron-Medium");
        if (font == null) font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        audioMuted = PlayerPrefs.GetInt(AudioPreference, 0) != 0;
        ApplyAudio();
        EnsureEventSystem();
        Build();
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private void OnDestroy()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        if (Instance == this) { Time.timeScale = 1f; Instance = null; }
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        paused = false;
        finished = false;
        nextLevelPath = string.Empty;
        Time.timeScale = 1f;
        ApplyAudio();
        tracker = FindAnyObjectByType<LevelObjectiveTracker>();
        inLevel = tracker != null && tracker.gameObject.scene == scene;
        pauseButton.gameObject.SetActive(inLevel);
        counterText.transform.parent.gameObject.SetActive(inLevel);
        pausePanel.SetActive(false);
        completePanel.SetActive(false);
        exitText.text = string.Empty;
        RefreshCounter();
    }

    private void Update()
    {
        float angle = 18f - Time.unscaledTime * 0.75f;
        if (pauseGravityField != null) pauseGravityField.localRotation = Quaternion.Euler(0f, 0f, angle);
        if (completeGravityField != null) completeGravityField.localRotation = Quaternion.Euler(0f, 0f, angle);
        if (!inLevel || finished) return;
        if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
        {
            if (!paused)
            {
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
            }
        }
        if (!paused) RefreshCounter();
    }

    public void ShowExitLocked(int active, int total)
    {
        if (inLevel && !paused && !finished)
            exitText.text = "EXIT LOCKED  " + active + " / " + total;
    }

    public void HideExitLocked()
    {
        exitText.text = string.Empty;
    }

    public void ShowLevelComplete(string nextScenePath)
    {
        if (finished) return;
        finished = true;
        nextLevelPath = nextScenePath ?? string.Empty;
        string currentLevel = SceneManager.GetActiveScene().name.Replace("level_", "LEVEL ").ToUpperInvariant();
        completionTitle.text = string.IsNullOrEmpty(nextLevelPath)
            ? "GAME COMPLETED" : currentLevel + " COMPLETE";
        completionSubtitle.gameObject.SetActive(!string.IsNullOrEmpty(nextLevelPath));
        nextLevelButton.gameObject.SetActive(!string.IsNullOrEmpty(nextLevelPath));
        if (nextLevelButton.gameObject.activeSelf)
        {
            string nextLevel = System.IO.Path.GetFileNameWithoutExtension(nextLevelPath)
                .Replace("level_", "LEVEL ").ToUpperInvariant();
            nextLevelButtonText.text = "GO TO " + nextLevel;
        }
        pauseButton.gameObject.SetActive(false);
        pausePanel.SetActive(false);
        completePanel.SetActive(true);
        Time.timeScale = 0f;
        ReleaseControls();
        if (!audioMuted && levelCompleteSound != null)
            soundEffects.PlayOneShot(levelCompleteSound, levelCompleteVolume);
    }

    public void PlayMenuClick()
    {
        if (!audioMuted && menuClickSound != null)
            soundEffects.PlayOneShot(menuClickSound, menuClickVolume);
    }

    private void Pause()
    {
        if (paused || !inLevel || finished) return;
        paused = true;
        pausePanel.SetActive(true);
        Time.timeScale = 0f;
        ReleaseControls();
    }

    private void Resume()
    {
        if (!paused) return;
        paused = false;
        pausePanel.SetActive(false);
        Time.timeScale = 1f;
        if (playerControl != null) playerControl.enabled = playerWasEnabled;
        if (cameraControl != null) cameraControl.enabled = cameraWasEnabled;
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    private void ReleaseControls()
    {
        playerControl = FindAnyObjectByType<PlayerController>();
        cameraControl = FindAnyObjectByType<ThirdPersonCamera>();
        playerWasEnabled = playerControl != null && playerControl.enabled;
        cameraWasEnabled = cameraControl != null && cameraControl.enabled;
        if (playerControl != null) playerControl.enabled = false;
        if (cameraControl != null) cameraControl.enabled = false;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    private void ReturnToMenu()
    {
        paused = false;
        Time.timeScale = 1f;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        SceneManager.LoadScene(MenuPath);
    }

    private void GoToNextLevel()
    {
        if (string.IsNullOrEmpty(nextLevelPath)) return;
        Time.timeScale = 1f;
        SceneManager.LoadScene(nextLevelPath);
    }

    private void ToggleAudio()
    {
        audioMuted = !audioMuted;
        PlayerPrefs.SetInt(AudioPreference, audioMuted ? 1 : 0);
        PlayerPrefs.Save();
        ApplyAudio();
    }

    private void ApplyAudio()
    {
        AudioListener.volume = audioMuted ? 0f : 1f;
        if (audioText != null) audioText.text = audioMuted ? "AUDIO: OFF" : "AUDIO: ON";
    }

    private void RefreshCounter()
    {
        if (tracker != null)
            counterText.text = "OBJECTIVES  " + tracker.ActivatedCount + " / " + tracker.TotalCount;
    }

    private void EnsureEventSystem()
    {
        if (FindAnyObjectByType<EventSystem>() != null) return;
        GameObject events = new GameObject("Game UI Event System", typeof(EventSystem), typeof(InputSystemUIInputModule));
        events.transform.SetParent(transform);
        events.GetComponent<InputSystemUIInputModule>().AssignDefaultActions();
    }

    private void Build()
    {
        GameObject canvasObject = new GameObject("Game UI Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        canvasObject.transform.SetParent(transform, false);
        Canvas canvas = canvasObject.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 100;
        CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;
        Transform root = canvasObject.transform;

        Image counter = Block(root, "Objective Counter", buttonColor, new Vector2(0.025f, 0.9f), new Vector2(0.28f, 0.965f));
        Stroke(counter.transform, new Vector2(0f, 0f), new Vector2(1f, 0f), muted, 1f);
        Stroke(counter.transform, new Vector2(0f, 1f), new Vector2(1f, 1f), muted, 1f);
        Stroke(counter.transform, new Vector2(0f, 0f), new Vector2(0f, 1f), muted, 1f);
        Stroke(counter.transform, new Vector2(1f, 0f), new Vector2(1f, 1f), muted, 1f);
        Stroke(counter.transform, new Vector2(0f, 1f), new Vector2(0.17f, 1f), orange);
        Stroke(counter.transform, new Vector2(0f, 0.6f), new Vector2(0f, 1f), orange);
        Image counterMarker = Block(counter.transform, "Gravity Marker", orange,
            new Vector2(0.08f, 0.5f), new Vector2(0.08f, 0.5f));
        counterMarker.rectTransform.sizeDelta = new Vector2(10f, 10f);
        counterMarker.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 45f);
        counterMarker.raycastTarget = false;
        counterText = Label(counter.transform, "", 24, white);
        Fill(counterText.rectTransform);
        pauseButton = Button(root, "PAUSE", new Vector2(0.865f, 0.9f), new Vector2(0.975f, 0.965f), Pause);
        exitText = Label(root, "", 24, orange);
        Place(exitText.rectTransform, new Vector2(0.28f, 0.06f), new Vector2(0.72f, 0.12f));

        pausePanel = Block(root, "Pause Screen", dark, Vector2.zero, Vector2.one).gameObject;
        pauseGravityField = AddPanelTheme(pausePanel.transform);
        LabelAt(pausePanel.transform, "PAUSED", 72, white, new Vector2(0.2f, 0.65f), new Vector2(0.8f, 0.8f));
        Button(pausePanel.transform, "RESUME", new Vector2(0.36f, 0.51f), new Vector2(0.64f, 0.59f), Resume);
        Button audio = Button(pausePanel.transform, "", new Vector2(0.36f, 0.40f), new Vector2(0.64f, 0.48f), ToggleAudio);
        audioText = audio.GetComponentInChildren<Text>();
        Button(pausePanel.transform, "MAIN MENU", new Vector2(0.36f, 0.29f), new Vector2(0.64f, 0.37f), ReturnToMenu);

        completePanel = Block(root, "Game Completion Screen", dark, Vector2.zero, Vector2.one).gameObject;
        completeGravityField = AddPanelTheme(completePanel.transform);
        completionTitle = Label(completePanel.transform, "", 68, white);
        Place(completionTitle.rectTransform, new Vector2(0.1f, 0.63f), new Vector2(0.9f, 0.79f));
        completionSubtitle = Label(completePanel.transform, "ALL OBJECTIVES ACTIVATED", 26, orange);
        Place(completionSubtitle.rectTransform, new Vector2(0.1f, 0.53f), new Vector2(0.9f, 0.6f));
        nextLevelButton = Button(completePanel.transform, "", new Vector2(0.36f, 0.39f), new Vector2(0.64f, 0.47f), GoToNextLevel);
        nextLevelButtonText = nextLevelButton.GetComponentInChildren<Text>();
        Button(completePanel.transform, "MAIN MENU", new Vector2(0.36f, 0.28f), new Vector2(0.64f, 0.36f), ReturnToMenu);
        pausePanel.SetActive(false);
        completePanel.SetActive(false);
        pauseButton.gameObject.SetActive(false);
        counter.gameObject.SetActive(false);
        ApplyAudio();
    }

    private Button Button(Transform parent, string title, Vector2 min, Vector2 max, UnityEngine.Events.UnityAction action)
    {
        Image background = Block(parent, title, buttonColor, min, max);
        Button button = background.gameObject.AddComponent<Button>();
        button.onClick.AddListener(action);
        button.onClick.AddListener(PlayMenuClick);
        Text label = Label(background.transform, title, 28, white);
        Fill(label.rectTransform);
        return button;
    }

    private Image Block(Transform parent, string name, Color color, Vector2 min, Vector2 max)
    {
        Image image = new GameObject(name, typeof(RectTransform), typeof(Image)).GetComponent<Image>();
        image.transform.SetParent(parent, false);
        image.color = color;
        Place(image.rectTransform, min, max);
        return image;
    }

    private Text Label(Transform parent, string value, int size, Color color)
    {
        Text label = new GameObject("Text", typeof(RectTransform), typeof(Text)).GetComponent<Text>();
        label.transform.SetParent(parent, false);
        label.font = font;
        label.fontSize = size;
        label.color = color;
        label.alignment = TextAnchor.MiddleCenter;
        label.resizeTextForBestFit = true;
        label.resizeTextMinSize = 14;
        label.resizeTextMaxSize = size;
        label.text = value;
        label.raycastTarget = false;
        return label;
    }

    private void LabelAt(Transform parent, string value, int size, Color color, Vector2 min, Vector2 max)
    {
        Text label = Label(parent, value, size, color);
        Place(label.rectTransform, min, max);
    }

    private static void Fill(RectTransform rect) => Place(rect, Vector2.zero, Vector2.one);
    private RectTransform AddPanelTheme(Transform parent)
    {
        Stroke(parent, new Vector2(0.045f, 0.07f), new Vector2(0.955f, 0.07f), muted, 1f);
        Stroke(parent, new Vector2(0.045f, 0.93f), new Vector2(0.955f, 0.93f), muted, 1f);
        Stroke(parent, new Vector2(0.045f, 0.07f), new Vector2(0.045f, 0.93f), muted, 1f);
        Stroke(parent, new Vector2(0.955f, 0.07f), new Vector2(0.955f, 0.93f), muted, 1f);
        RectTransform field = new GameObject("Rotating Gravity Field", typeof(RectTransform)).GetComponent<RectTransform>();
        field.SetParent(parent, false);
        field.anchorMin = field.anchorMax = new Vector2(0.77f, 0.53f);
        field.sizeDelta = Vector2.zero;
        for (int i = 0; i < 3; i++)
        {
            RectTransform square = new GameObject("Gravity Orbit", typeof(RectTransform)).GetComponent<RectTransform>();
            square.SetParent(field, false);
            square.anchorMin = square.anchorMax = new Vector2(0.5f, 0.5f);
            square.sizeDelta = Vector2.one * (470f - i * 130f);
            Color color = i == 1 ? new Color(orange.r, orange.g, orange.b, 0.24f)
                : new Color(muted.r, muted.g, muted.b, 0.18f);
            Stroke(square, new Vector2(0f, 0f), new Vector2(1f, 0f), color);
            Stroke(square, new Vector2(0f, 1f), new Vector2(1f, 1f), color);
            Stroke(square, new Vector2(0f, 0f), new Vector2(0f, 1f), color);
            Stroke(square, new Vector2(1f, 0f), new Vector2(1f, 1f), color);
        }
        return field;
    }

    private static void Stroke(Transform parent, Vector2 min, Vector2 max, Color color, float thickness = 2f)
    {
        Image stroke = new GameObject("Frame Stroke", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
        stroke.transform.SetParent(parent, false);
        stroke.color = color;
        stroke.raycastTarget = false;
        Place(stroke.rectTransform, min, max);
        stroke.rectTransform.sizeDelta = Mathf.Approximately(min.x, max.x)
            ? new Vector2(thickness, 0f) : new Vector2(0f, thickness);
    }
    private static void Place(RectTransform rect, Vector2 min, Vector2 max)
    {
        rect.anchorMin = min;
        rect.anchorMax = max;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
    }
}
