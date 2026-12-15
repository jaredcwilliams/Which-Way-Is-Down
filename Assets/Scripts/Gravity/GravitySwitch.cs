using UnityEngine;

public class GravitySwitch : MonoBehaviour
{
    public enum RotationDirection { Counterclockwise, Clockwise }

    [Header("References")]
    public GravityController roomController;

    [Header("Interaction")]
    public float interactionRange = 2.5f;

    [Header("Rotation")]
    [Min(1f)] public float rotationDegrees = 90f;
    [Tooltip("Direction viewed from the room's negative local Z side.")]
    public RotationDirection direction = RotationDirection.Counterclockwise;

    public float SignedDegrees => direction == RotationDirection.Clockwise
        ? -rotationDegrees : rotationDegrees;

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, interactionRange);
    }
}
