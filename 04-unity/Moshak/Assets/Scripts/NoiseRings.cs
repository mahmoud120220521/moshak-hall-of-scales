using System.Collections.Generic;
using UnityEngine;

/// Test view: draws how far each noise reaches. N switches it off.
public class NoiseRings : MonoBehaviour
{
    public Material material;
    bool show = true;
    float lastRadius;
    GUIStyle style;
    class Ring { public LineRenderer line; public float age, radius; }
    readonly List<Ring> rings = new List<Ring>();

    void OnEnable() => Noise.Heard += Add;
    void OnDisable() => Noise.Heard -= Add;

    void Add(Vector3 position, float radius)
    {
        lastRadius = radius;
        if (!show) return;
        float y = Physics.Raycast(position + Vector3.up * 0.3f, Vector3.down, out RaycastHit hit, 6f) ? hit.point.y : position.y;
        var line = new GameObject("noise ring").AddComponent<LineRenderer>();
        line.sharedMaterial = material;
        line.loop = true;
        line.positionCount = 64;
        line.widthMultiplier = 0.04f;
        line.useWorldSpace = false;
        line.transform.position = new Vector3(position.x, y + 0.03f, position.z);
        rings.Add(new Ring { line = line, radius = radius });
    }

    void Update()
    {
        if (!Level.Title && Input.GetKeyDown(KeyCode.N)) show = !show;
        for (int i = rings.Count - 1; i >= 0; i--)
        {
            Ring r = rings[i];
            r.age += Time.deltaTime / 0.6f;
            if (r.age >= 1f) { Destroy(r.line.gameObject); rings.RemoveAt(i); continue; }
            float radius = r.radius * Mathf.Sqrt(r.age);
            for (int k = 0; k < 64; k++)
            {
                float a = k / 64f * Mathf.PI * 2f;
                r.line.SetPosition(k, new Vector3(Mathf.Cos(a) * radius, 0, Mathf.Sin(a) * radius));
            }
            r.line.widthMultiplier = 0.06f * (1f - r.age);
        }
    }

    void OnGUI()
    {
        if (!show || Level.Title) return;
        Ui.Begin();
        Ui.Text(new Rect(16, 36, Ui.W - 32, 26), L.S("noise", lastRadius.ToString("F1")), Ui.Label, new Color(1f, 0.88f, 0.6f, 0.7f), TextAnchor.MiddleLeft);
        Ui.End();
    }
}
