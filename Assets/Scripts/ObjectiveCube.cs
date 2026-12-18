using System;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>A one-shot objective cube that changes from red to green.</summary>
public class ObjectiveCube : MonoBehaviour
{
    [Header("References")]
    public Transform player;
    public MeshRenderer cubeRenderer;
    public LineRenderer pathRenderer;
    public Material inactiveMaterial;
    public Material activeMaterial;
    public Material pathMaterial;

    [Header("Interaction")]
    [Min(0.1f)] public float interactionDistance = 2.5f;

    [Header("Sound Effects")]
    [SerializeField] private AudioClip activationSound;
    [SerializeField, Range(0f, 1f)] private float activationVolume = 0.75f;

    [Header("Cube Appearance")]
    public Color inactiveColor = new Color(0.8f, 0.08f, 0.06f);
    public Color activeColor = new Color(0.05f, 0.9f, 0.18f);
    [Min(0f)] public float inactiveEmissionIntensity = 2f;
    [Min(0f)] public float activeEmissionIntensity = 6f;

    [Header("Path Appearance")]
    public Color pathColor = new Color(0.08f, 1f, 0.25f);
    [Min(0f)] public float pathEmissionIntensity = 3f;
    [Min(0.01f)] public float lineWidth = 0.08f;
    [Tooltip("Legacy path points. Paths are currently disabled.")]
    public Vector3[] pathWaypoints = Array.Empty<Vector3>();

    public bool IsActivated => activated;
    public event Action<ObjectiveCube> Activated;

    private bool activated;
    private bool initialized;
    private bool playerInRange;
    private MaterialPropertyBlock propertyBlock;
    private GUIStyle promptStyle;
    private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
    private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");

    private void Awake()
    {
        Initialize();
    }

    private void Initialize()
    {
        if (initialized) return;
        initialized = true;
        if (player == null)
        {
            PlayerController controller = FindFirstObjectByType<PlayerController>();
            if (controller != null) player = controller.transform;
        }
        if (cubeRenderer == null)
        {
            Debug.LogError("ObjectiveCube needs a cube renderer.", this);
            enabled = false;
            return;
        }
        propertyBlock = new MaterialPropertyBlock();
        ApplyAppearance(cubeRenderer, inactiveMaterial, inactiveColor, inactiveEmissionIntensity);
        if (pathRenderer != null)
        {
            pathRenderer.enabled = false;
            pathRenderer.gameObject.SetActive(false);
        }
    }

    private void Update()
    {
        if (activated || GameFlowUI.IsPaused || Cursor.lockState != CursorLockMode.Locked) return;
        if (player == null)
        {
            PlayerController controller = FindFirstObjectByType<PlayerController>();
            if (controller != null) player = controller.transform;
        }
        playerInRange = player != null &&
            (player.position - transform.position).sqrMagnitude <= interactionDistance * interactionDistance;
        if (playerInRange && Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame)
            Activate();
    }

    private void OnGUI()
    {
        if (activated || !playerInRange || GameFlowUI.IsPaused ||
            Cursor.lockState != CursorLockMode.Locked) return;
        if (promptStyle == null)
        {
            promptStyle = new GUIStyle(GUI.skin.label);
            promptStyle.font = Resources.Load<Font>("Orbitron-Medium");
            promptStyle.fontSize = 18;
            promptStyle.alignment = TextAnchor.MiddleCenter;
            promptStyle.normal.textColor = Color.white;
        }

        Rect prompt = new Rect((Screen.width - 310f) * 0.5f, Screen.height - 98f, 310f, 48f);
        Color previousColor = GUI.color;
        GUI.color = new Color(0.07f, 0.11f, 0.13f, 0.92f);
        GUI.DrawTexture(prompt, Texture2D.whiteTexture);
        GUI.color = new Color(1f, 0.73f, 0.03f);
        GUI.DrawTexture(new Rect(prompt.x, prompt.y, prompt.width, 2f), Texture2D.whiteTexture);
        GUI.DrawTexture(new Rect(prompt.x, prompt.yMax - 2f, prompt.width, 2f), Texture2D.whiteTexture);
        GUI.DrawTexture(new Rect(prompt.x, prompt.y, 2f, prompt.height), Texture2D.whiteTexture);
        GUI.DrawTexture(new Rect(prompt.xMax - 2f, prompt.y, 2f, prompt.height), Texture2D.whiteTexture);
        GUI.color = previousColor;
        GUI.Label(prompt, "E  ACTIVATE OBJECTIVE", promptStyle);
    }

    public void Activate()
    {
        if (activated) return;
        Initialize();
        if (cubeRenderer == null) return;
        activated = true;
        playerInRange = false;
        ApplyAppearance(cubeRenderer, activeMaterial, activeColor, activeEmissionIntensity);
        if (activationSound != null)
        {
            AudioSource source = gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = 0.65f;
            source.minDistance = 7f;
            source.dopplerLevel = 0f;
            source.PlayOneShot(activationSound, activationVolume);
        }
        Activated?.Invoke(this);
    }

    private void ApplyAppearance(Renderer renderer, Material material, Color color, float emissionIntensity)
    {
        if (material != null) renderer.sharedMaterial = material;
        renderer.GetPropertyBlock(propertyBlock);
        propertyBlock.SetColor(BaseColorId, color);
        propertyBlock.SetColor(EmissionColorId, color * emissionIntensity);
        renderer.SetPropertyBlock(propertyBlock);
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, interactionDistance);
    }
}
