using UnityEngine;

public class WalkNode : MonoBehaviour
{
    public WalkNode[] neighbors;

    void OnDrawGizmos()
    {
        if (neighbors == null) return;
        Gizmos.color = Color.cyan;
        foreach (WalkNode next in neighbors)
        {
            if (next != null)
                Gizmos.DrawLine(transform.position, next.transform.position);
        }
    }
}