using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

/// Small top line and the P switch between light and high picture quality.
public class Hud : MonoBehaviour
{
    public ScriptableRendererFeature paint;
    public VolumeProfile look;

    void Start()
    {
        Settings.Paint = paint;
        Settings.Look = look;
        Settings.High = false;      // always starts light; P or the settings page raises it
        Settings.ApplyQuality();
    }

    void Update()
    {
        if (!Level.Title && !Level.Paused && Input.GetKeyDown(KeyCode.P))
        {
            Settings.High = !Settings.High;
            Settings.ApplyQuality();
        }
    }

    void OnGUI()
    {
        if (Level.Title) return;
        Ui.Begin();
        string q = Settings.High ? L.T("high") : L.T("low");
        var st = Ui.Label;
        var r = new Rect(16, 8, Ui.W - 32, 28);
        Ui.Text(r, L.S("topbar", q), st, new Color(1, 1, 1, 0.65f),
            TextAnchor.MiddleLeft);
        Ui.End();
    }
}
