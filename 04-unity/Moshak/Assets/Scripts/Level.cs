using UnityEngine;
using UnityEngine.SceneManagement;

/// The four beats, plus every menu: name and language, how to play, settings, pause, saved progress.
public class Level : MonoBehaviour
{
    public enum Page { None, Main, Controls, Settings, Pause }

    public PlayerMotor player;
    public Spider spider;
    public Hider hider;
    public float doorX = 20.2f, chaseX = 17.2f;
    public static bool Won, Title, Chasing, Paused;
    public static string PlayerName = "Moshak";
    public Page page = Page.None;

    Page back;
    float clock, wonAt = -1f, intro, saveAt, hitNote;
    string typed = "";
    bool hasSave;

    void Start()
    {
        Won = Chasing = Paused = false;
        Time.timeScale = 1f;
        Settings.Load();
        typed = PlayerPrefs.GetString("name", "");
        hasSave = PlayerPrefs.GetInt("save", 0) == 1;
        if (System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-autotest") >= 0) { Title = false; return; }
        OpenMenu(Page.Main);
        intro = 1f;
        player.scripted = true;
        spider.enabled = false;
    }

    public void SetTyped(string s) { typed = s; }

    public void OpenMenu(Page p) { Title = true; page = p; }
    public void CloseMenu() { Title = false; page = Page.None; }

    void Begin(bool resume)
    {
        PlayerName = typed.Trim().Length > 0 ? typed.Trim() : "Moshak";
        PlayerPrefs.SetString("name", PlayerName);
        float spiderOnWall = 1f;
        clock = 0f;
        if (resume && hasSave)
        {
            var body = player.GetComponent<CharacterController>();
            body.enabled = false;
            player.transform.position = new Vector3(PlayerPrefs.GetFloat("save_x"), 0.05f, PlayerPrefs.GetFloat("save_z"));
            body.enabled = true;
            player.Spawn = new Vector3(PlayerPrefs.GetFloat("save_cp"), 0.05f, -1.2f);
            if (PlayerPrefs.GetFloat("save_cp") < 1f) player.Spawn = new Vector3(-3, 0.1f, 0);
            clock = PlayerPrefs.GetFloat("save_clock");
            spider.SetCatches(PlayerPrefs.GetInt("save_caught"));
            if (player.transform.position.x > 8.6f) spiderOnWall = 0f;
        }
        else
        {
            PlayerPrefs.SetInt("save", 0);
            hasSave = false;
        }
        if (spiderOnWall > 0f) spider.Perch(); else spider.ResetHunt();
        CloseMenu();
        intro = 0f;
        player.scripted = false;
        spider.enabled = true;
    }

    public void SaveNow()
    {
        if (Title || Won) return;
        var p = player.transform.position;
        PlayerPrefs.SetInt("save", 1);
        PlayerPrefs.SetFloat("save_x", p.x);
        PlayerPrefs.SetFloat("save_z", Mathf.Clamp(p.z, -1.5f, 1.5f));
        PlayerPrefs.SetFloat("save_cp", player.Spawn.x > 1f ? player.Spawn.x : 0f);
        PlayerPrefs.SetFloat("save_clock", clock);
        PlayerPrefs.SetInt("save_caught", spider.Catches);
        PlayerPrefs.Save();
    }

    void Pause(bool on)
    {
        Paused = on;
        Time.timeScale = on ? 0f : 1f;
        player.scripted = on || player.autoplay;
        page = on ? Page.Pause : Page.None;
        if (on) SaveNow();
    }

    string Hint()
    {
        float x = player.transform.position.x;
        if (Hider.Hidden) return "h_hidden";
        if (Chasing) return "h_chase";
        if (hitNote > 0) return "h_hit";
        if (spider.enabled && spider.mood == Spider.Mood.Descend) return "h_descend";
        if (spider.enabled && (spider.mood == Spider.Mood.Listen || spider.mood == Spider.Mood.Hunt || spider.mood == Spider.Mood.Search))
            return "h_alert";
        if (x < -2.6f) return "h_walk";
        if (x < 0.4f) return "h_jar";
        if (x < 6.5f) return "h_climb";
        if (x < 9.2f) return "h_gap";
        if (hider.Near()) return "h_barrel";
        return "h_sneak";
    }

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            if (Title) { if (page == Page.Main) Application.Quit(); else page = back; }
            else if (Paused) { if (page == Page.Pause) Pause(false); else page = Page.Pause; }
            else if (!Won) Pause(true);
        }
        if (hitNote > 0) hitNote -= Time.deltaTime;
        if (spider.mood == Spider.Mood.Stunned && spider.StunAge < 0.1f) hitNote = 2.2f;
        if (Title || Paused) return;
        clock += Time.deltaTime;
        intro = Mathf.Min(1f, intro + Time.deltaTime * 0.5f);
        if (Won)
        {
            if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.R)) SceneManager.LoadScene(0);
            return;
        }
        saveAt += Time.deltaTime;
        if (saveAt > 4f) { saveAt = 0; if (!Chasing && !Hider.Hidden) SaveNow(); }
        float x = player.transform.position.x;
        if (spider.mood == Spider.Mood.Perched && x > 8.6f) spider.Descend();
        if (!Chasing && x > chaseX && spider.enabled)
        {
            Chasing = true;
            if (Hider.Hidden) hider.Toggle();
            spider.Chase();
        }
        if (x < chaseX - 1f) Chasing = false;
        if (x > doorX && player.transform.position.y > -1f)
        {
            Won = true;
            wonAt = Time.time;
            player.scripted = true;
            player.move = Vector2.zero;
            PlayerPrefs.SetInt("save", 0);
            float best = PlayerPrefs.GetFloat("best", 99999f);
            if (clock < best) PlayerPrefs.SetFloat("best", clock);
            PlayerPrefs.Save();
        }
    }

    void OnApplicationQuit() { SaveNow(); }

    static string Clock(float s) => $"{Mathf.FloorToInt(s / 60)}:{Mathf.FloorToInt(s % 60):00}";

    // ------------------------------------------------------------------ drawing
    void OnGUI()
    {
        Ui.Begin();
        float W = Ui.W, H = Ui.H;
        bool rtl = Settings.Arabic;
        if (Title && page == Page.Main) DrawMain(W, H, rtl);
        else if (Title || Paused)
        {
            Ui.Dim(0.78f);
            if (page == Page.Pause) DrawPause(W, H);
            else if (page == Page.Controls) DrawControls(W, H, rtl);
            else if (page == Page.Settings) DrawSettings(W, H, rtl);
        }
        else DrawPlay(W, H);
        Ui.End();
    }

    void DrawMain(float W, float H, bool rtl)
    {
        Ui.Side(rtl);
        float pw = 440, x = rtl ? W - pw - 50 : 50;
        var panel = new Rect(x, 34, pw, H - 68);
        Ui.Panel_(panel);
        float cx = x + 30, cw = pw - 60, y = 50;
        Ui.Text(new Rect(x, y, pw, 92), L.S("title"), Ui.Title);
        Ui.Text(new Rect(x, y + 84, pw, 34), L.S("sub"), Ui.Sub);
        Ui.Text(new Rect(x, y + 114, pw, 26), L.S("by"), Ui.Label, new Color(1f, 0.82f, 0.5f, 0.9f));
        y += 158;
        Ui.Text(new Rect(cx, y, cw, 26), L.S("name"), Ui.Label, null, TextAnchor.MiddleLeft);
        var fr = new Rect(cx, y + 30, cw, 46);
        GUI.Box(fr, GUIContent.none, Ui.Field);
        var ev = Event.current;
        if (ev.type == EventType.KeyDown)
        {
            if (ev.keyCode == KeyCode.Backspace) { if (typed.Length > 0) typed = typed.Substring(0, typed.Length - 1); ev.Use(); }
            else if (ev.character != 0 && !char.IsControl(ev.character) && !ev.control && typed.Length < 14) { typed += ev.character; ev.Use(); }
        }
        string shown = Settings.Arabic || Ar.Has(typed) ? Ar.Fix(typed + (Time.unscaledTime % 1f < 0.5f ? "|" : " ")) : typed + (Time.unscaledTime % 1f < 0.5f ? "|" : " ");
        Ui.Text(fr, shown, Ui.Field, Color.white, TextAnchor.MiddleCenter);
        bool enter = Event.current.type == EventType.KeyDown && (Event.current.keyCode == KeyCode.Return || Event.current.keyCode == KeyCode.KeypadEnter);
        y += 92;
        Ui.Text(new Rect(cx, y, 150, 40), L.S("lang"), Ui.Label, null, TextAnchor.MiddleLeft);
        float lx = rtl ? cx : cx + cw - 190;
        if (Ui.Button(new Rect(lx, y, 90, 40), "EN", Settings.Lang == 0, 20)) { Settings.Lang = 0; Settings.Save(); }
        if (Ui.Button(new Rect(lx + 100, y, 90, 40), "AR", Settings.Lang == 1, 20)) { Settings.Lang = 1; Settings.Save(); }
        y += 58;
        float bh = 50, gap = 10;
        if (hasSave)
        {
            if (Ui.Button(new Rect(cx, y, cw, bh), L.S("continue"))) Begin(true);
            y += bh + gap;
        }
        if (Ui.Button(new Rect(cx, y, cw, bh), L.S(hasSave ? "new" : "start")) || enter) { Begin(false); Event.current.Use(); }
        y += bh + gap;
        if (Ui.Button(new Rect(cx, y, cw, bh), L.S("controls"))) { back = Page.Main; page = Page.Controls; }
        y += bh + gap;
        if (Ui.Button(new Rect(cx, y, cw, bh), L.S("settings"))) { back = Page.Main; page = Page.Settings; }
        y += bh + gap;
        if (Ui.Button(new Rect(cx, y, cw, bh), L.S("quit"))) Application.Quit();
        if (!hasSave) Ui.Text(new Rect(x + 20, panel.yMax - 60, pw - 40, 50), L.S("saved"), Ui.Label, new Color(0.7f, 0.76f, 0.95f, 0.8f));
        // the story, on the open side
        float tx = rtl ? 60 : x + pw + 40;
        Ui.Text(new Rect(tx, H * 0.7f, W - pw - 190, 110), L.S("tagline"), Ui.Sub, new Color(1, 1, 1, 0.9f),
            rtl ? TextAnchor.MiddleLeft : TextAnchor.MiddleLeft);
    }

    void DrawPause(float W, float H)
    {
        var r = new Rect(W / 2 - 230, H / 2 - 220, 460, 440);
        Ui.Panel_(r);
        Ui.Text(new Rect(r.x, r.y + 20, r.width, 60), L.S("title"), Ui.Sub, new Color(1f, 0.82f, 0.5f));
        float y = r.y + 90, bh = 52;
        if (Ui.Button(new Rect(r.x + 40, y, r.width - 80, bh), L.S("resume"))) Pause(false);
        y += bh + 12;
        if (Ui.Button(new Rect(r.x + 40, y, r.width - 80, bh), L.S("controls"))) { back = Page.Pause; page = Page.Controls; }
        y += bh + 12;
        if (Ui.Button(new Rect(r.x + 40, y, r.width - 80, bh), L.S("settings"))) { back = Page.Pause; page = Page.Settings; }
        y += bh + 12;
        if (Ui.Button(new Rect(r.x + 40, y, r.width - 80, bh), L.S("menu")))
        {
            SaveNow();
            Time.timeScale = 1f;
            Paused = false;
            SceneManager.LoadScene(0);
        }
    }

    void DrawControls(float W, float H, bool rtl)
    {
        var r = new Rect(W / 2 - 480, 24, 960, H - 48);
        Ui.Panel_(r);
        Ui.Text(new Rect(r.x, r.y + 14, r.width, 44), L.S("controls"), Ui.Sub, new Color(1f, 0.82f, 0.5f));
        string[,] rows =
        {
            {"A / D", "k_ad"}, {"W / S", "k_ws"}, {"Space", "k_space"}, {"Shift", "k_shift"}, {"Ctrl / C", "k_ctrl"},
            {"E", "k_e"}, {"Q", "k_q"}, {"F", "k_f"}, {"N", "k_n"}, {"P", "k_p"}, {"R", "k_r"}, {"Esc", "k_esc"},
        };
        float y = r.y + 66, rowH = 37;
        for (int i = 0; i < rows.GetLength(0); i++)
        {
            float bx = rtl ? r.xMax - 40 - 130 : r.x + 40;
            GUI.Box(new Rect(bx, y + 2, 130, rowH - 6), rows[i, 0], Ui.Badge);
            float dx = rtl ? r.x + 40 : r.x + 40 + 150;
            Ui.Text(new Rect(dx, y, r.width - 80 - 150, rowH), L.S(rows[i, 1]), Ui.Label, null, TextAnchor.MiddleLeft);
            y += rowH;
        }
        Ui.Text(new Rect(r.x + 40, y + 6, r.width - 80, 40), L.S("tip"), Ui.Label, new Color(1f, 0.82f, 0.5f));
        if (Ui.Button(new Rect(r.x + r.width / 2 - 100, r.yMax - 62, 200, 46), L.S("back"))) page = back;
    }

    void DrawSettings(float W, float H, bool rtl)
    {
        var r = new Rect(W / 2 - 330, H / 2 - 250, 660, 500);
        Ui.Panel_(r);
        Ui.Text(new Rect(r.x, r.y + 16, r.width, 44), L.S("settings"), Ui.Sub, new Color(1f, 0.82f, 0.5f));
        float y = r.y + 84, lw = 230, cx = r.x + 40;
        float ControlX() => rtl ? r.x + 40 : cx + lw + 10;
        float controlW = r.width - 80 - lw - 10;
        // language
        Ui.Text(new Rect(rtl ? r.xMax - 40 - lw : cx, y, lw, 42), L.S("lang"), Ui.Label, null, TextAnchor.MiddleLeft);
        if (Ui.Button(new Rect(ControlX(), y, 100, 42), "EN", Settings.Lang == 0, 20)) { Settings.Lang = 0; Settings.Save(); }
        if (Ui.Button(new Rect(ControlX() + 112, y, 100, 42), "AR", Settings.Lang == 1, 20)) { Settings.Lang = 1; Settings.Save(); }
        y += 68;
        Ui.Text(new Rect(rtl ? r.xMax - 40 - lw : cx, y, lw, 42), L.S("music"), Ui.Label, null, TextAnchor.MiddleLeft);
        float m = Ui.Slider(new Rect(ControlX(), y, controlW, 42), Settings.Music);
        y += 62;
        Ui.Text(new Rect(rtl ? r.xMax - 40 - lw : cx, y, lw, 42), L.S("sfx"), Ui.Label, null, TextAnchor.MiddleLeft);
        float s = Ui.Slider(new Rect(ControlX(), y, controlW, 42), Settings.Sfx);
        if (m != Settings.Music || s != Settings.Sfx) { Settings.Music = m; Settings.Sfx = s; Settings.Save(); }
        y += 68;
        Ui.Text(new Rect(rtl ? r.xMax - 40 - lw : cx, y, lw, 42), L.S("quality"), Ui.Label, null, TextAnchor.MiddleLeft);
        if (Ui.Button(new Rect(ControlX(), y, 130, 42), L.S("low"), !Settings.High, 20)) { Settings.High = false; Settings.ApplyQuality(); }
        if (Ui.Button(new Rect(ControlX() + 142, y, 130, 42), L.S("high"), Settings.High, 20)) { Settings.High = true; Settings.ApplyQuality(); }
        y += 54;
        Ui.Text(new Rect(r.x + 40, y, r.width - 80, 50), L.S("qnote"), Ui.Label, new Color(0.7f, 0.76f, 0.95f, 0.85f));
        if (Ui.Button(new Rect(r.x + r.width / 2 - 100, r.yMax - 66, 200, 46), L.S("back"))) page = back;
    }

    void DrawPlay(float W, float H)
    {
        if (intro < 1f) Ui.Dim(1f - intro);
        if (!Won)
        {
            var cam = Camera.main;
            if (cam && player.model.gameObject.activeSelf)
            {
                Vector3 s = cam.WorldToScreenPoint(player.transform.position + Vector3.up * 1.25f);
                float k = Ui.H / Screen.height;
                if (s.z > 0)
                {
                    string n = Settings.Arabic ? Ar.Fix(PlayerName) : PlayerName;
                    Ui.Text(new Rect(s.x * k - 100, (Screen.height - s.y) * k - 14, 200, 28), n, Ui.Label, new Color(1f, 0.9f, 0.7f, 0.9f));
                }
            }
            Ui.Text(new Rect(60, H - 100, W - 120, 44), L.S(Hint()), Ui.Label, new Color(0.92f, 0.94f, 1f, 0.95f));
            return;
        }
        float a = Mathf.Clamp01((Time.time - wonAt) * 0.7f);
        Ui.Dim(a * 0.85f);
        var col = new Color(1, 1, 1, a);
        Ui.Text(new Rect(0, H * 0.24f, W, 90), L.S("win"), Ui.Title, new Color(1f, 0.82f, 0.5f, a));
        string nm = Settings.Arabic ? PlayerName : PlayerName;
        Ui.Text(new Rect(0, H * 0.24f + 96, W, 36), PlayerName, Ui.Sub, col);
        Ui.Text(new Rect(0, H * 0.24f + 140, W, 36),
            L.S("time") + ": " + Clock(clock) + "      " + L.S("caught") + ": " + spider.Catches, Ui.Label, col);
        float best = PlayerPrefs.GetFloat("best", clock);
        Ui.Text(new Rect(0, H * 0.24f + 178, W, 36), L.S("best") + ": " + Clock(best), Ui.Label, col);
        Ui.Text(new Rect(0, H * 0.24f + 230, W, 36), L.S("again"), Ui.Label, col);
    }
}
