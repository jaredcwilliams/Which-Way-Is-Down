using UnityEngine;

// This component belongs only to FourSides_Depot.
public class FourSidesExit : MonoBehaviour
{
    public Transform player;
    public Transform exit;
    private bool complete;

    private void Update()
    {
        if (player != null && exit != null && Vector3.Distance(player.position, exit.position) < 2.5f)
            complete = true;
    }

    private void OnGUI()
    {
        if (complete) GUI.Box(new Rect(20, 20, 280, 40), "EXIT REACHED");
    }
}
