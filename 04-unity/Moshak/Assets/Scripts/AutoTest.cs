using System;
using System.Collections;
using System.IO;
using UnityEngine;

/// Run the build with:  -autotest <folder>   to drive the player and save pictures.
public class AutoTest : MonoBehaviour
{
    public PlayerMotor player;
    public Spider spider;
    public Hider hider;
    public Level level;
    readonly StringWriter log = new StringWriter();
    string dir;

    IEnumerator Start()
    {
        string[] args = Environment.GetCommandLineArgs();
        int i = Array.IndexOf(args, "-autotest");
        if (i < 0 || i + 1 >= args.Length) yield break;
        dir = args[i + 1];
        Directory.CreateDirectory(dir);
        Application.logMessageReceived += (m, s, t) => { if (t == LogType.Error || t == LogType.Exception) log.WriteLine("ERROR " + m); };
        player.scripted = player.autoplay = true;
        spider.enabled = false;
        var carrier = player.GetComponent<Carrier>();
        Transform t0 = player.transform;
        yield return new WaitForSeconds(2f);
        log.WriteLine($"gpu={SystemInfo.graphicsDeviceName}");
        Settings.High = true;
        Settings.ApplyQuality();
        Settings.Lang = 0;
        yield return Fps("high quality");
        Settings.High = false;
        Settings.ApplyQuality();
        yield return Fps("light quality");
        Settings.High = true;
        Settings.ApplyQuality();
        // menus in both languages
        foreach (int lang in new[] { 0, 1 })
        {
            Settings.Lang = lang;
            level.SetTyped(lang == 1 ? "محمود abc" : "Mahmoud");
            level.OpenMenu(Level.Page.Main);
            yield return new WaitForSeconds(0.4f);
            yield return Shot("m1-main-" + lang);
            level.page = Level.Page.Controls;
            yield return new WaitForSeconds(0.2f);
            yield return Shot("m2-controls-" + lang);
            level.page = Level.Page.Settings;
            yield return new WaitForSeconds(0.2f);
            yield return Shot("m3-settings-" + lang);
            level.CloseMenu();
        }
        yield return Shot("m4-hint-ar");
        Settings.Lang = 0;
        yield return Shot("01-start");

        float x = t0.position.x;
        player.move = Vector2.right;
        yield return new WaitForSeconds(1f);
        log.WriteLine($"walk 1s dx={t0.position.x - x:F2}");
        yield return Shot("02-walk-close", 13f);
        player.move = Vector2.zero;

        yield return Warp(new Vector3(-1.7f, 0.05f, 0.9f));
        player.move = Vector2.right;
        yield return new WaitForSeconds(0.2f);
        player.jumpPressed = true;
        for (float e = 0; e < 1f && !player.Climbing; e += Time.deltaTime) yield return null;
        while (player.Climbing && player.ClimbProgress < 0.35f) yield return null;
        yield return Shot("03-climb-close", 15f);
        player.move = Vector2.zero;
        yield return new WaitForSeconds(1.2f);
        log.WriteLine($"climbs={player.Climbs} top y={t0.position.y:F2}");

        yield return Warp(new Vector3(-4.6f, 0.05f, -0.4f));
        carrier.usePressed = true;
        yield return new WaitForSeconds(0.6f);
        log.WriteLine($"holding={carrier.Holding}");
        carrier.usePressed = true;
        yield return new WaitForSeconds(1f);

        yield return Warp(new Vector3(1.9f, 0.05f, -0.6f));
        yield return new WaitForSeconds(1f);
        yield return Shot("04-hall");
        yield return Warp(new Vector3(6.4f, 0.05f, -0.8f));
        yield return new WaitForSeconds(1.2f);
        yield return Shot("05-gap");

        // Spider waits on the wall and comes down when the hero crosses the gap.
        spider.enabled = true;
        spider.Perch();
        yield return Warp(new Vector3(7.2f, 0.05f, -0.8f));
        yield return new WaitForSeconds(0.5f);
        yield return Shot("05b-on-wall");
        yield return Warp(new Vector3(9.4f, 0.05f, -1.4f));
        yield return new WaitForSeconds(2f);
        log.WriteLine($"descend: mood={spider.mood} y={spider.transform.position.y:F1}");
        yield return Shot("05c-descending", 35f, spider.transform.position + Vector3.up * 1.5f);
        yield return new WaitForSeconds(7f);
        log.WriteLine($"after descent: mood={spider.mood} x={spider.transform.position.x:F1} z={spider.transform.position.z:F1}");
        spider.enabled = false;
        // A thrown jar hits it.
        spider.ResetHunt();
        spider.enabled = true;
        var jarList = FindObjectsByType<Jar>(FindObjectsSortMode.None);
        jarList[0].Release(spider.transform.position + new Vector3(-3f, 1.6f, 0), new Vector3(7f, 0.5f, 0));
        yield return new WaitForSeconds(0.6f);
        log.WriteLine($"jar hit: mood={spider.mood}");
        yield return Shot("05d-jar-hit", 22f, spider.transform.position + Vector3.up * 1.3f);
        spider.enabled = false;
        // jars do not block
        yield return Warp(new Vector3(-4.7f, 0.05f, -0.4f));
        player.move = Vector2.right;
        yield return new WaitForSeconds(1.0f);
        log.WriteLine($"walked through jar spot: x={t0.position.x:F1}");
        player.move = Vector2.zero;
        level.SaveNow();
        log.WriteLine($"saved={PlayerPrefs.GetInt("save")} x={PlayerPrefs.GetFloat("save_x"):F1}");
        // The monster: silent hero, then a loud noise, then touch.
        yield return Warp(new Vector3(9.4f, 0.05f, -1.4f));
        spider.ResetHunt();
        spider.enabled = true;
        yield return new WaitForSeconds(1.5f);
        log.WriteLine($"spider quiet: mood={spider.mood} x={spider.transform.position.x:F1}");
        yield return Shot("06-spider");
        yield return Shot("07-spider-close", 22f, spider.transform.position + Vector3.up * 1.3f);
        yield return new WaitForSeconds(0.45f);
        yield return Shot("07b-spider-close", 22f, spider.transform.position + Vector3.up * 1.3f);
        Noise.Emit(new Vector3(18f, 0, 0), Noise.Break);
        yield return new WaitForSeconds(2.2f);
        log.WriteLine($"after crash at x=18: mood={spider.mood} x={spider.transform.position.x:F1}");
        yield return Shot("08-hunting");
        yield return new WaitForSeconds(4f);
        spider.ResetHunt();
        yield return Warp(new Vector3(9.4f, 0.05f, 0.5f));
        int before = spider.Catches;
        player.run = true;
        player.move = Vector2.right;
        yield return new WaitForSeconds(1.1f);
        yield return Shot("09-caught");
        player.move = Vector2.zero;
        player.run = false;
        yield return new WaitForSeconds(2.5f);
        log.WriteLine($"ran at it: catches={spider.Catches - before} hero back at x={t0.position.x:F1}");

        // Hiding: lure the spider onto us, then crawl into the barrel.
        spider.ResetHunt();
        yield return Warp(new Vector3(10.0f, 0.05f, -1.4f));
        spider.transform.position = new Vector3(12.5f, 0, 1f);
        hider.Toggle();
        log.WriteLine($"hidden={Hider.Hidden}");
        int seen = spider.Catches;
        Noise.Emit(new Vector3(10f, 0, -1.4f), Noise.Break);
        yield return new WaitForSeconds(3.5f);
        yield return Shot("09a-hidden");
        log.WriteLine($"while hidden: caught={spider.Catches - seen} mood={spider.mood} dx={spider.transform.position.x - 10f:F1}");
        hider.Toggle();
        spider.ResetHunt();
        // Chase beat: run past the trigger with the spider awake.
        spider.ResetHunt();
        yield return Warp(new Vector3(16.8f, 0.05f, 0.9f));
        player.run = true;
        player.move = Vector2.right;
        yield return new WaitForSeconds(0.9f);
        log.WriteLine($"chase: mood={spider.mood} won={Level.Won}");
        yield return Shot("09b-chase");
        player.move = Vector2.zero;
        player.run = false;
        yield return new WaitForSeconds(2.5f);
        // Cross the pans with the monster gone.
        spider.enabled = false;
        spider.transform.position = new Vector3(40, 0, 0);
        yield return Warp(new Vector3(9.2f, 0.05f, 0));
        player.run = true;
        player.move = Vector2.right;
        for (int k = 0; k < 6; k++)
        {
            player.jumpPressed = true;
            yield return new WaitForSeconds(0.8f);
            if (k == 2) yield return Shot("10-pans");
        }
        yield return Shot("11-door");
        log.WriteLine($"won={Level.Won}");
        log.WriteLine($"end x={t0.position.x:F1} y={t0.position.y:F2}");
        File.WriteAllText(Path.Combine(dir, "result.txt"), log.ToString());
        Application.Quit();
    }

    IEnumerator Fps(string label)
    {
        float start = Time.realtimeSinceStartup;
        for (int i = 0; i < 90; i++) yield return null;
        log.WriteLine($"fps {label}: {90f / (Time.realtimeSinceStartup - start):F1}");
    }

    IEnumerator Warp(Vector3 to)
    {
        var body = player.GetComponent<CharacterController>();
        body.enabled = false;
        player.transform.position = to;
        body.enabled = true;
        yield return new WaitForSeconds(0.4f);
    }

    IEnumerator Shot(string name, float zoom = 0f, Vector3? aim = null)
    {
        var cam = Camera.main;
        var follow = cam.GetComponent<SideCamera>();
        float fov = cam.fieldOfView;
        Quaternion rot = cam.transform.rotation;
        if (zoom > 0)
        {
            follow.enabled = false;
            cam.fieldOfView = zoom;
            cam.transform.rotation = Quaternion.LookRotation((aim ?? player.transform.position + Vector3.up * 0.55f) - cam.transform.position);
        }
        yield return new WaitForEndOfFrame();
        var tex = ScreenCapture.CaptureScreenshotAsTexture();
        File.WriteAllBytes(Path.Combine(dir, name + ".png"), tex.EncodeToPNG());
        Destroy(tex);
        cam.fieldOfView = fov;
        cam.transform.rotation = rot;
        follow.enabled = true;
    }
}
