using UnityEngine;

/// The look of every menu: dark panels with a brass edge, drawn from small generated pictures.
public static class Ui
{
    public static float W = 1280, H = 720;
    public static GUIStyle Label, Title, Sub, Btn, BtnOn, Field, Panel, Badge;
    public static Texture2D GradL, GradR, Dark;
    static GUIStyle sliderBar, sliderThumb;
    static Matrix4x4 saved;
    static bool ready;

    static Texture2D Make(int w, int h, System.Func<int, int, Color> f)
    {
        var t = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
        var px = new Color[w * h];
        for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) px[y * w + x] = f(x, y);
        t.SetPixels(px);
        t.Apply();
        return t;
    }

    static Texture2D Box(Color top, Color bottom, Color edge, int edgeWidth = 2)
    {
        const int n = 24;
        return Make(n, n, (x, y) =>
        {
            int d = Mathf.Min(Mathf.Min(x, n - 1 - x), Mathf.Min(y, n - 1 - y));
            if (d == 0 && (x < 2 || x > n - 3) && (y < 2 || y > n - 3)) return Color.clear;
            if (d < edgeWidth) return edge;
            return Color.Lerp(bottom, top, y / (float)n);
        });
    }

    static GUIStyle Style(Texture2D normal, Texture2D hover, Texture2D active, int size, Color text, Color hoverText)
    {
        var s = new GUIStyle
        {
            font = FontFor(),
            fontSize = size,
            alignment = TextAnchor.MiddleCenter,
            border = new RectOffset(8, 8, 8, 8),
            padding = new RectOffset(10, 10, 6, 6),
        };
        s.normal.background = normal; s.normal.textColor = text;
        s.hover.background = hover; s.hover.textColor = hoverText;
        s.active.background = active; s.active.textColor = Color.white;
        s.focused.background = hover; s.focused.textColor = hoverText;
        return s;
    }

    static Font latin, arabic;
    static Font FontFor() => latin ? latin : latin = Font.CreateDynamicFontFromOSFont(new[] { "Segoe UI", "Tahoma", "Arial" }, 24);
    // Arial carries the joined Arabic letter shapes that the shaper produces.
    static Font ArabicFont() => arabic ? arabic : arabic = Font.CreateDynamicFontFromOSFont(new[] { "Arial", "Tahoma" }, 24);
    static void Pick(GUIStyle s) { s.font = Settings.Arabic ? ArabicFont() : FontFor(); }

    static void Init()
    {
        if (ready) return;
        ready = true;
        var gold = new Color(0.78f, 0.6f, 0.3f);
        var font = FontFor();
        Panel = new GUIStyle { border = new RectOffset(8, 8, 8, 8) };
        Panel.normal.background = Box(new Color(0.09f, 0.1f, 0.16f, 0.94f), new Color(0.05f, 0.05f, 0.09f, 0.96f), gold, 2);
        Btn = Style(Box(new Color(0.2f, 0.18f, 0.24f, 0.96f), new Color(0.11f, 0.1f, 0.15f, 0.96f), new Color(0.48f, 0.38f, 0.22f), 2),
                    Box(new Color(0.42f, 0.3f, 0.18f, 1f), new Color(0.24f, 0.17f, 0.11f, 1f), new Color(0.95f, 0.76f, 0.4f), 2),
                    Box(new Color(0.1f, 0.08f, 0.1f, 1f), new Color(0.15f, 0.11f, 0.1f, 1f), new Color(1f, 0.92f, 0.6f), 2),
                    24, new Color(0.94f, 0.85f, 0.66f), Color.white);
        BtnOn = Style(Btn.hover.background, Btn.hover.background, Btn.active.background, 24, Color.white, Color.white);
        Field = Style(Box(new Color(0.04f, 0.04f, 0.07f, 1f), new Color(0.07f, 0.07f, 0.11f, 1f), new Color(0.55f, 0.43f, 0.24f), 2),
                      Box(new Color(0.04f, 0.04f, 0.07f, 1f), new Color(0.07f, 0.07f, 0.11f, 1f), new Color(0.95f, 0.76f, 0.4f), 2),
                      Box(new Color(0.04f, 0.04f, 0.07f, 1f), new Color(0.07f, 0.07f, 0.11f, 1f), new Color(0.95f, 0.76f, 0.4f), 2),
                      26, Color.white, Color.white);
        Field.clipping = TextClipping.Clip;
        Badge = Style(Box(new Color(0.3f, 0.23f, 0.14f, 1f), new Color(0.17f, 0.13f, 0.09f, 1f), new Color(0.75f, 0.58f, 0.3f), 2),
                      null, null, 19, new Color(1f, 0.92f, 0.72f), Color.white);
        Label = new GUIStyle { font = font, fontSize = 21, alignment = TextAnchor.MiddleCenter, wordWrap = true };
        Label.normal.textColor = new Color(0.86f, 0.89f, 1f);
        Title = new GUIStyle(Label) { fontSize = 78 };
        Title.normal.textColor = new Color(1f, 0.82f, 0.5f);
        Sub = new GUIStyle(Label) { fontSize = 26 };
        Sub.normal.textColor = new Color(0.78f, 0.84f, 1f);
        sliderBar = new GUIStyle { border = new RectOffset(4, 4, 4, 4), fixedHeight = 12 };
        sliderBar.normal.background = Box(new Color(0.06f, 0.06f, 0.1f), new Color(0.1f, 0.1f, 0.15f), new Color(0.5f, 0.4f, 0.22f), 2);
        sliderThumb = new GUIStyle { fixedWidth = 22, fixedHeight = 28, border = new RectOffset(6, 6, 6, 6) };
        sliderThumb.normal.background = Box(new Color(1f, 0.86f, 0.5f), new Color(0.75f, 0.52f, 0.22f), new Color(1f, 0.95f, 0.75f), 2);
        sliderThumb.hover.background = sliderThumb.active.background = Box(new Color(1f, 0.95f, 0.7f), new Color(0.9f, 0.65f, 0.3f), Color.white, 2);
        GradL = Make(256, 1, (x, y) => new Color(0.02f, 0.02f, 0.05f, 0.94f * Mathf.Pow(1f - x / 255f, 0.8f)));
        GradR = Make(256, 1, (x, y) => new Color(0.02f, 0.02f, 0.05f, 0.94f * Mathf.Pow(x / 255f, 0.8f)));
        Dark = Make(2, 2, (x, y) => new Color(0.02f, 0.02f, 0.05f, 1f));
    }

    public static void Begin()
    {
        Init();
        float s = Screen.height / 720f;
        saved = GUI.matrix;
        GUI.matrix = Matrix4x4.Scale(new Vector3(s, s, 1));
        W = Screen.width / s;
        H = 720;
    }

    public static void End() => GUI.matrix = saved;

    static TextAnchor Flip(TextAnchor a)
    {
        if (!Settings.Arabic) return a;
        switch (a)
        {
            case TextAnchor.MiddleLeft: return TextAnchor.MiddleRight;
            case TextAnchor.MiddleRight: return TextAnchor.MiddleLeft;
            case TextAnchor.UpperLeft: return TextAnchor.UpperRight;
            case TextAnchor.UpperRight: return TextAnchor.UpperLeft;
            default: return a;
        }
    }

    /// Text with a soft shadow. `already` means the string was shaped by the caller.
    public static void Text(Rect r, string s, GUIStyle style, Color? color = null, TextAnchor? align = null)
    {
        Init();
        Pick(style);
        style.wordWrap = !Settings.Arabic;
        var old = style.alignment;
        var oldColor = style.normal.textColor;
        style.alignment = Flip(align ?? old);
        var shadow = new Rect(r.x + 1.5f, r.y + 2f, r.width, r.height);
        style.normal.textColor = new Color(0, 0, 0, 0.7f);
        GUI.Label(shadow, s, style);
        style.normal.textColor = color ?? oldColor;
        GUI.Label(r, s, style);
        style.alignment = old;
        style.normal.textColor = oldColor;
    }

    public static void Dim(float alpha)
    {
        Init();
        GUI.color = new Color(1, 1, 1, alpha);
        GUI.DrawTexture(new Rect(0, 0, W, H), Dark);
        GUI.color = Color.white;
    }

    public static void Side(bool right)
    {
        Init();
        GUI.DrawTexture(new Rect(right ? W * 0.3f : 0, 0, W * 0.7f, H), right ? GradR : GradL);
    }

    public static void Panel_(Rect r) { Init(); GUI.Box(r, GUIContent.none, Panel); }

    public static bool Button(Rect r, string label, bool on = false, int size = 24)
    {
        Init();
        var st = on ? BtnOn : Btn;
        Pick(st);
        st.fontSize = size;
        return GUI.Button(r, label, st);
    }

    public static float Slider(Rect r, float v)
    {
        Init();
        return GUI.HorizontalSlider(new Rect(r.x, r.y + r.height / 2 - 6, r.width, 12), v, 0f, 1f, sliderBar, sliderThumb);
    }
}
