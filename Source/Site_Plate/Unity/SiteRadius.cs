using UnityEngine;

public sealed class SiteRadius : MonoBehaviour
{
    public const float Radius = 1.65f;
    public bool ContainsXZ(Vector3 position)
    {
        Vector3 offset = position - transform.position;
        return offset.x * offset.x + offset.z * offset.z <= Radius * Radius;
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(1f, 0.714f, 0.302f);
        Vector3 c = transform.position + Vector3.up * 0.012f;
        Vector3 prev = c + Vector3.right * Radius;
        for(int i = 1; i <= 96; i++)
        {
            float a = i * (2f * Mathf.PI / 96f);
            Vector3 next = c + new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * Radius;
            Gizmos.DrawLine(prev, next);
            prev = next;
        }
    }
}
