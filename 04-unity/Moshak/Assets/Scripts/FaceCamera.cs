using UnityEngine;

/// Flickering halo around a flame.
public class FaceCamera : MonoBehaviour
{
    public float flicker;
    Vector3 size;
    void Start() => size = transform.localScale;

    void LateUpdate()
    {
        var cam = Camera.main;
        if (cam) transform.rotation = cam.transform.rotation;
        if (flicker > 0)
            transform.localScale = size * (1f + (Mathf.PerlinNoise(size.x * 7f + transform.position.x, Time.time * 6f) - 0.5f) * flicker);
    }
}
