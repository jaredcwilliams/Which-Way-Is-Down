using UnityEngine;
using UnityEngine.SceneManagement;

[RequireComponent(typeof(BoxCollider))]
public sealed class LevelExitTrigger : MonoBehaviour
{
    public LevelObjectiveTracker objectives;
    [Tooltip("Next level scene path. Leave empty on the final level.")]
    public string nextScenePath;

    private bool playerInside;
    private bool completed;

    private void Awake()
    {
        if (objectives == null)
            objectives = FindAnyObjectByType<LevelObjectiveTracker>();

        BoxCollider trigger = GetComponent<BoxCollider>();
        if (!trigger.isTrigger)
            Debug.LogError("Level exit collider must be a trigger.", this);

        // A kinematic body guarantees trigger callbacks with CharacterController players.
        Rigidbody body = GetComponent<Rigidbody>();
        if (body == null) body = gameObject.AddComponent<Rigidbody>();
        body.isKinematic = true;
        body.useGravity = false;
    }

    private void OnTriggerEnter(Collider other) => TryEnter(other);
    private void OnTriggerStay(Collider other) => TryEnter(other);

    private void OnTriggerExit(Collider other)
    {
        if (other.GetComponent<PlayerController>() != null) playerInside = false;
    }

    private void TryEnter(Collider other)
    {
        if (completed || other.GetComponent<PlayerController>() == null) return;
        playerInside = true;
        if (objectives == null || !objectives.AllActivated) return;

        if (!string.IsNullOrEmpty(nextScenePath) && !Application.CanStreamedLevelBeLoaded(nextScenePath))
        {
            Debug.LogError("Next level is missing from Build Settings: " + nextScenePath, this);
            return;
        }

        completed = true;
        if (!string.IsNullOrEmpty(nextScenePath))
            SceneManager.LoadScene(nextScenePath);
        else
            other.GetComponent<PlayerController>().enabled = false;
    }

    private void OnGUI()
    {
        if (!playerInside && !completed) return;

        if (completed)
        {
            GUI.Box(new Rect(Screen.width / 2f - 160, Screen.height / 2f - 60, 320, 120), "ALL LEVELS COMPLETE");
            if (GUI.Button(new Rect(Screen.width / 2f - 100, Screen.height / 2f, 200, 38), "MAIN MENU"))
                SceneManager.LoadScene("Assets/Scenes/MainMenu.unity");
        }
        else if (objectives != null)
        {
            GUI.Box(new Rect(Screen.width / 2f - 130, Screen.height - 100, 260, 42),
                $"EXIT LOCKED  {objectives.ActivatedCount}/{objectives.TotalCount}");
        }
    }
}
