using System.Collections.Generic;
using UnityEngine;

/// <summary>Tracks the objective cubes belonging to this scene.</summary>
public sealed class LevelObjectiveTracker : MonoBehaviour
{
    private readonly List<ObjectiveCube> objectives = new List<ObjectiveCube>();
    private int activatedCount;

    public int TotalCount => objectives.Count;
    public int ActivatedCount => activatedCount;
    // A level with no objectives must not unlock its exit by accident.
    public bool AllActivated => TotalCount > 0 && activatedCount == TotalCount;

    private void Awake()
    {
        foreach (ObjectiveCube objective in FindObjectsByType<ObjectiveCube>())
        {
            if (objective.gameObject.scene != gameObject.scene || !objective.isActiveAndEnabled)
                continue;

            objectives.Add(objective);
            if (objective.IsActivated) activatedCount++;
            objective.Activated += OnObjectiveActivated;
        }

        if (TotalCount == 0)
            Debug.LogError("This level has no active objective cubes; its exit will stay locked.", this);
    }

    private void OnDestroy()
    {
        foreach (ObjectiveCube objective in objectives)
            if (objective != null) objective.Activated -= OnObjectiveActivated;
    }

    private void OnObjectiveActivated(ObjectiveCube objective)
    {
        if (objectives.Contains(objective)) activatedCount++;
    }

    private void OnGUI()
    {
        GUI.Box(new Rect(20, 20, 190, 36), $"OBJECTIVES  {ActivatedCount}/{TotalCount}");
    }
}
