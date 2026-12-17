using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>Applies the game's font and button details to uGUI in every scene.</summary>
public class UniversalUIStyle : MonoBehaviour
{
    private static readonly Color Border = new Color(0.53f, 0.61f, 0.65f, 0.7f);
    private static readonly Color Accent = new Color(1f, 0.73f, 0.03f);
    private Font font;
    private float nextRefresh;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Install()
    {
        if (FindAnyObjectByType<UniversalUIStyle>() != null) return;
        GameObject host = new GameObject("Universal UI Style", typeof(UniversalUIStyle));
        DontDestroyOnLoad(host);
    }

    private void Awake()
    {
        font = Resources.Load<Font>("Orbitron-Medium");
        if (font == null) Debug.LogWarning("Universal UI font is missing from Resources.", this);
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private void OnDestroy()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        Refresh();
    }

    private void Update()
    {
        if (Time.unscaledTime < nextRefresh) return;
        nextRefresh = Time.unscaledTime + 0.5f;
        Refresh();
    }

    private void Refresh()
    {
        foreach (Text label in FindObjectsByType<Text>(FindObjectsInactive.Include))
            if (label.gameObject.scene.IsValid() && label.GetComponentInParent<MainMenu>(true) == null &&
                font != null && label.font != font)
                label.font = font;

        foreach (Button button in FindObjectsByType<Button>(FindObjectsInactive.Include))
            if (button.gameObject.scene.IsValid() && button.transform.Find("Gravity Marker") == null)
                StyleButton(button);
    }

    private static void StyleButton(Button button)
    {
        Image background = button.GetComponent<Image>();
        if (background == null) return;
        if (background.sprite == null)
            background.color = new Color(0.07f, 0.11f, 0.13f);

        Line(button.transform, new Vector2(0.015f, 0.10f), new Vector2(0.985f, 0.10f), Border, 1f);
        Line(button.transform, new Vector2(0.015f, 0.90f), new Vector2(0.985f, 0.90f), Border, 1f);
        Line(button.transform, new Vector2(0.015f, 0.10f), new Vector2(0.015f, 0.90f), Border, 1f);
        Line(button.transform, new Vector2(0.985f, 0.10f), new Vector2(0.985f, 0.90f), Border, 1f);
        Line(button.transform, new Vector2(0.015f, 0.90f), new Vector2(0.12f, 0.90f), Accent, 2f);
        Line(button.transform, new Vector2(0.015f, 0.63f), new Vector2(0.015f, 0.90f), Accent, 2f);
        Line(button.transform, new Vector2(0.88f, 0.10f), new Vector2(0.985f, 0.10f), Accent, 2f);

        Image marker = new GameObject("Gravity Marker", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
        marker.transform.SetParent(button.transform, false);
        marker.color = Accent;
        marker.raycastTarget = false;
        RectTransform rect = marker.rectTransform;
        rect.anchorMin = rect.anchorMax = new Vector2(0.08f, 0.5f);
        rect.sizeDelta = new Vector2(10f, 10f);
        rect.anchoredPosition = Vector2.zero;
        rect.localRotation = Quaternion.Euler(0, 0, 45f);

        ColorBlock colors = button.colors;
        colors.highlightedColor = Accent;
        colors.pressedColor = Accent;
        button.colors = colors;
    }

    private static void Line(Transform parent, Vector2 min, Vector2 max, Color color, float thickness)
    {
        Image line = new GameObject("Frame Stroke", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
        line.transform.SetParent(parent, false);
        line.color = color;
        line.raycastTarget = false;
        RectTransform rect = line.rectTransform;
        rect.anchorMin = min;
        rect.anchorMax = max;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
        rect.sizeDelta = Mathf.Approximately(min.x, max.x)
            ? new Vector2(thickness, 0f) : new Vector2(0f, thickness);
    }
}
