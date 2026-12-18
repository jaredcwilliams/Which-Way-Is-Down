using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

public class GravityController : MonoBehaviour
{
    [Header("Room Rotation")]
    [Tooltip("Fallback for calls to RotateRoom() without a switch. Switches use their own Rotation Degrees.")]
    public float rotationAmount = 90f;
    public float rotationDuration = 0.6f;

    [Header("Player")]
    public Transform player;

    [Header("Sound Effects")]
    [SerializeField] private AudioClip rotationSound;
    [SerializeField, Range(0f, 1f)] private float rotationVolume = 0.45f;

    private bool isRotating;
    private AudioSource rotationAudio;

    private void Awake()
    {
        if (rotationSound == null) return;

        rotationAudio = gameObject.AddComponent<AudioSource>();
        rotationAudio.playOnAwake = false;
        rotationAudio.clip = rotationSound;
        rotationAudio.volume = rotationVolume;
    }


    private void Update()
    {
        if (GameFlowUI.IsPaused || Cursor.lockState != CursorLockMode.Locked ||
            Keyboard.current == null) return;
        if (Keyboard.current.gKey.wasPressedThisFrame)
        {
            RotateRoom();
            return;
        }
        if (!Keyboard.current.eKey.wasPressedThisFrame) return;

        GravitySwitch nearest = null;
        float nearestDistance = float.PositiveInfinity;
        foreach (GravitySwitch gravitySwitch in FindObjectsByType<GravitySwitch>(FindObjectsSortMode.None))
        {
            if (!gravitySwitch.isActiveAndEnabled || gravitySwitch.roomController != this || player == null) continue;
            float distance = Vector3.Distance(gravitySwitch.transform.position, player.position);
            if (distance > gravitySwitch.interactionRange || distance >= nearestDistance) continue;
            nearest = gravitySwitch;
            nearestDistance = distance;
        }

        if (nearest != null) RotateRoom(nearest.SignedDegrees);
    }

    public void RotateRoom()
    {
        RotateRoom(rotationAmount);
    }

    public void RotateRoom(float degrees)
    {
        if (isRotating || player == null || Mathf.Approximately(degrees, 0f)) return;

        PlayerController playerController = player.GetComponent<PlayerController>();
        if (playerController != null && !playerController.CanSwitchGravity) return;

        StartCoroutine(RotateRoomSmoothly(degrees));
    }

    private IEnumerator RotateRoomSmoothly(float degrees)
    {
        isRotating = true;
        if (rotationAudio != null) rotationAudio.Play();

        CharacterController characterController =
            player.GetComponent<CharacterController>();
        PlayerController playerController =
            player.GetComponent<PlayerController>();

        if (playerController != null)
            playerController.BeginGravitySwitch();

        bool movementWasEnabled =
            playerController != null && playerController.enabled;
        bool colliderWasEnabled =
            characterController != null && characterController.enabled;

        // Pause player movement while we carry them through the rotation.
        if (playerController != null)
        {
            playerController.enabled = false;
        }

        if (characterController != null)
        {
            characterController.enabled = false;
        }

        Quaternion startingRotation = transform.rotation;
        Quaternion targetRotation =
            startingRotation * Quaternion.AngleAxis(degrees, Vector3.forward);

        Vector3 startingPlayerPosition = player.position;
        Vector3 offsetFromPivot =
            startingPlayerPosition - transform.position;

        float elapsedTime = 0f;
        float duration = Mathf.Max(0.01f, rotationDuration);

        while (elapsedTime < duration)
        {
            elapsedTime += Time.deltaTime;
            float progress = Mathf.Clamp01(elapsedTime / duration);
            progress = Mathf.SmoothStep(0f, 1f, progress);

            ApplyRotation(
                startingRotation * Quaternion.AngleAxis(degrees * progress, Vector3.forward),
                startingRotation,
                offsetFromPivot
            );

            yield return null;
        }

        ApplyRotation(
            targetRotation,
            startingRotation,
            offsetFromPivot
        );

        // Let normal movement and falling resume.
        if (characterController != null)
        {
            characterController.enabled = colliderWasEnabled;
        }

        if (playerController != null)
        {
            playerController.enabled = movementWasEnabled;
        }

        isRotating = false;
    }

    private void ApplyRotation(
        Quaternion roomRotation,
        Quaternion startingRotation,
        Vector3 startingPlayerOffset
    )
    {
        transform.rotation = roomRotation;

        Quaternion change =
            roomRotation * Quaternion.Inverse(startingRotation);

        player.position =
            transform.position + change * startingPlayerOffset;
    }
}
