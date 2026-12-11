using UnityEngine;

/// Side view that follows the player smoothly. The player never controls it.
public class SideCamera : MonoBehaviour
{
    public Transform target;
    public Vector3 offset = new Vector3(0.6f, 2.6f, -8.6f);
    public float smooth = 0.55f;   // slow, lazy follow, like a stage camera
    public float minX = -4f, maxX = 14f;
    Vector3 speed;

    Vector3 Wanted()
    {
        Vector3 t = target.position;
        return new Vector3(Mathf.Clamp(t.x + offset.x, minX, maxX), Mathf.Max(0, t.y) * 0.35f + offset.y, offset.z);
    }

    void Start() { if (target) transform.position = Wanted(); }

    void LateUpdate()
    {
        if (target) transform.position = Vector3.SmoothDamp(transform.position, Wanted(), ref speed, smooth);
    }
}
