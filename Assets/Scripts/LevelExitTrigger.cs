using UnityEngine;
using UnityEngine.SceneManagement;

[RequireComponent(typeof(BoxCollider))]
public sealed class LevelExitTrigger : MonoBehaviour
{
    public LevelObjectiveTracker objectives;
    [Tooltip("Next level scene path. Leave empty on the final level.")]
    public string nextScenePath;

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
        if (other.GetComponent<PlayerController>() != null)
            GameFlowUI.Instance?.HideExitLocked();
    }

    private void TryEnter(Collider other)
    {
        if (completed || other.GetComponent<PlayerController>() == null) return;
        if (objectives == null) return;
        if (!objectives.AllActivated)
        {
            GameFlowUI.Instance?.ShowExitLocked(objectives.ActivatedCount, objectives.TotalCount);
            return;
        }
        GameFlowUI.Instance?.HideExitLocked();

        if (!string.IsNullOrEmpty(nextScenePath) && !Application.CanStreamedLevelBeLoaded(nextScenePath))
        {
            Debug.LogError("Next level is missing from Build Settings: " + nextScenePath, this);
            return;
        }

        completed = true;
        GameFlowUI.Instance?.ShowLevelComplete(nextScenePath);
    }
}
