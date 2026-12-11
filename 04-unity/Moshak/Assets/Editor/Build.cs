using System.Collections.Generic;
using System.Globalization;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

/// Creates the level from scratch and builds the Windows game.
public static class Build
{
    static readonly Dictionary<string, Material> mats = new Dictionary<string, Material>();
    static Texture2D brush;
    static FullScreenPassRendererFeature paint;
    static VolumeProfile lookProfile;

    [MenuItem("Moshak/Rebuild scene and Windows build")]
    public static void All()
    {
        AssetDatabase.DeleteAsset("Assets/Materials");
        foreach (var dir in new[] { "Assets/Settings", "Assets/Materials", "Assets/Scenes" })
            Directory.CreateDirectory(dir);
        AssetDatabase.Refresh();
        mats.Clear();
        brush = BrushTexture();
        SetupPipeline();
        MakeScene();
        PlayerSettings.companyName = "Moshak";
        PlayerSettings.productName = "Moshak Mizan";
        PlayerSettings.colorSpace = ColorSpace.Linear;
        PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
        PlayerSettings.defaultScreenWidth = 1280;
        PlayerSettings.defaultScreenHeight = 720;
        PlayerSettings.runInBackground = true;
        var report = BuildPipeline.BuildPlayer(new[] { "Assets/Scenes/Level.unity" },
            Path.GetFullPath("../../06-builds/final/Moshak.exe"), BuildTarget.StandaloneWindows64, BuildOptions.None);
        Debug.Log("MOSHAK BUILD " + report.summary.result);
        if (report.summary.result != BuildResult.Succeeded) EditorApplication.Exit(1);
    }

    // Overlapping soft strokes: the same texture paints the models and the screen.
    static Texture2D BrushTexture()
    {
        const int n = 512;
        const string path = "Assets/Settings/brush.png";
        var rng = new System.Random(11);
        float R() => (float)rng.NextDouble();
        var px = new Color[n * n];
        for (int i = 0; i < px.Length; i++) px[i] = new Color(0.5f, 0.5f, 0.5f, 1);
        for (int s = 0; s < 2600; s++)
        {
            float cx = R() * n, cy = R() * n, len = 14 + R() * 34, wid = 3 + R() * 7;
            float ang = 0.9f + (R() - 0.5f) * 1.1f, c = Mathf.Cos(ang), sn = Mathf.Sin(ang);
            var col = new Color(0.18f + R() * 0.64f, 0.18f + R() * 0.64f, 0.18f + R() * 0.64f, 1);
            int reach = (int)len + 1;
            for (int y = -reach; y <= reach; y++)
                for (int x = -reach; x <= reach; x++)
                {
                    float u = (x * c + y * sn) / len, v = (-x * sn + y * c) / wid;
                    float d = u * u + v * v;
                    if (d >= 1) continue;
                    float bristle = 0.75f + 0.25f * Mathf.PerlinNoise(v * 6f + s, u * 0.7f);
                    int idx = (((int)cy + y + n) % n) * n + (((int)cx + x + n) % n);
                    px[idx] = Color.Lerp(px[idx], col, Mathf.Clamp01((1 - d) * 2f) * 0.75f * bristle);
                }
        }
        var tex = new Texture2D(n, n, TextureFormat.RGB24, false, true);
        tex.SetPixels(px);
        File.WriteAllBytes(path, tex.EncodeToPNG());
        AssetDatabase.ImportAsset(path);
        var imp = (TextureImporter)AssetImporter.GetAtPath(path);
        imp.sRGBTexture = false;
        imp.wrapMode = TextureWrapMode.Repeat;
        imp.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }

    static void SetupPipeline()
    {
        var data = ScriptableObject.CreateInstance<UniversalRendererData>();
        AssetDatabase.CreateAsset(data, "Assets/Settings/Renderer.asset");
        ResourceReloader.ReloadAllNullIn(data, UniversalRenderPipelineAsset.packagePath);
        data.postProcessData = AssetDatabase.LoadAssetAtPath<PostProcessData>(
            "Packages/com.unity.render-pipelines.universal/Runtime/Data/PostProcessData.asset");

        var filter = new Material(Shader.Find("Hidden/Moshak/PaintFilter"));
        filter.SetTexture("_Brush", brush);
        filter.SetFloat("_Radius", 2);
        AssetDatabase.CreateAsset(filter, "Assets/Settings/PaintFilter.mat");
        paint = ScriptableObject.CreateInstance<FullScreenPassRendererFeature>();
        paint.name = "Paint";
        paint.passMaterial = filter;
        paint.injectionPoint = FullScreenPassRendererFeature.InjectionPoint.BeforeRenderingPostProcessing;
        paint.fetchColorBuffer = true;
        paint.requirements = ScriptableRenderPassInput.None;
        AssetDatabase.AddObjectToAsset(paint, data);
        AssetDatabase.TryGetGUIDAndLocalFileIdentifier(paint, out string _, out long id);
        var so = new SerializedObject(data);
        var list = so.FindProperty("m_RendererFeatures");
        var map = so.FindProperty("m_RendererFeatureMap");
        list.arraySize = 1;
        map.arraySize = 1;
        list.GetArrayElementAtIndex(0).objectReferenceValue = paint;
        map.GetArrayElementAtIndex(0).longValue = id;
        so.ApplyModifiedPropertiesWithoutUndo();

        var urp = UniversalRenderPipelineAsset.Create(data);
        urp.msaaSampleCount = 4;
        urp.shadowDistance = 28f;
        urp.supportsHDR = true;
        urp.maxAdditionalLightsCount = 8;
        AssetDatabase.CreateAsset(urp, "Assets/Settings/URP.asset");
        GraphicsSettings.defaultRenderPipeline = urp;
        QualitySettings.renderPipeline = urp;
        AssetDatabase.SaveAssets();
    }

    static Color Hex(string h)
    {
        ColorUtility.TryParseHtmlString("#" + h, out Color c);
        return c;
    }

    static Material Mat(string hex, float rough = 0.85f, float metal = 0f, float emit = 0f, bool world = false)
    {
        string key = string.Format(CultureInfo.InvariantCulture, "{0}_{1}_{2}_{3}{4}", hex, rough, metal, emit, world ? "_w" : "");
        if (mats.TryGetValue(key, out var m)) return m;
        m = new Material(Shader.Find("Moshak/Painted"));
        m.SetColor("_BaseColor", Hex(hex));
        m.SetFloat("_Metal", metal);
        m.SetFloat("_Gloss", 1f - rough);
        m.SetFloat("_Emission", emit);
        m.SetTexture("_Brush", brush);
        m.SetFloat("_World", world ? 1 : 0);
        m.SetFloat("_BrushScale", world ? 0.55f : 1.7f);
        AssetDatabase.CreateAsset(m, "Assets/Materials/" + key + ".mat");
        return mats[key] = m;
    }

    // An invisible box the player can stand on; the hall model is what you see.
    static void Solid(string name, Vector3 pos, Vector3 size)
    {
        var o = new GameObject(name);
        o.transform.position = pos;
        o.AddComponent<BoxCollider>().size = size;
    }

    // Blender material names are "rrggbb_rough_metal_emission".
    static GameObject Model(string file, Transform parent, bool world = false)
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Models/" + file + ".fbx");
        var holder = new GameObject(file);
        holder.transform.SetParent(parent, false);
        var inst = Object.Instantiate(prefab, holder.transform, false);
        foreach (var r in inst.GetComponentsInChildren<Renderer>())
        {
            var list = r.sharedMaterials;
            for (int i = 0; i < list.Length; i++)
            {
                var p = list[i].name.Split('_', '.', ' ');
                if (p.Length >= 4 && int.TryParse(p[1], out int rough) && int.TryParse(p[2], out int metal)
                    && int.TryParse(p[3], out int emit))
                    list[i] = Mat(p[0], rough / 100f, metal / 100f, emit / 10f, world);
                else
                    Debug.LogWarning("MOSHAK unknown material: " + list[i].name);
            }
            r.sharedMaterials = list;
        }
        return holder;
    }

    static void Sun(string name, Vector3 angles, string color, float power, bool shadows)
    {
        var l = new GameObject(name).AddComponent<Light>();
        l.type = LightType.Directional;
        l.transform.eulerAngles = angles;
        l.color = Hex(color);
        l.intensity = power;
        l.shadows = shadows ? LightShadows.Soft : LightShadows.None;
    }

    static void Point(Vector3 at, string color, float power, float range)
    {
        var l = new GameObject("lamp light").AddComponent<Light>();
        l.type = LightType.Point;
        l.transform.position = at;
        l.color = Hex(color);
        l.intensity = power;
        l.range = range;
    }

    static Material GlowMat(string key, string hex, float strength, bool shaft)
    {
        var m = new Material(Shader.Find("Moshak/Glow"));
        var c = Hex(hex);
        c.a = strength;
        m.SetColor("_BaseColor", c);
        m.SetFloat("_Shaft", shaft ? 1 : 0);
        AssetDatabase.CreateAsset(m, "Assets/Materials/glow-" + key + ".mat");
        return m;
    }

    static void Halo(Vector3 at, float w, float h, Material m, float tilt = 0, float flicker = 0)
    {
        var q = GameObject.CreatePrimitive(PrimitiveType.Quad);
        q.name = "glow";
        Object.DestroyImmediate(q.GetComponent<Collider>());
        q.transform.position = at;
        q.transform.localScale = new Vector3(w, h, 1);
        q.transform.eulerAngles = new Vector3(0, 0, tilt);
        var r = q.GetComponent<Renderer>();
        r.sharedMaterial = m;
        r.shadowCastingMode = ShadowCastingMode.Off;
        if (flicker > 0) q.AddComponent<FaceCamera>().flicker = flicker;
    }

    static void Dust(Material m)
    {
        var go = new GameObject("dust");
        go.transform.position = new Vector3(7, 3, 1);
        var ps = go.AddComponent<ParticleSystem>();
        var main = ps.main;
        main.startLifetime = 14f;
        main.startSpeed = 0.05f;
        main.startSize = new ParticleSystem.MinMaxCurve(0.025f, 0.075f);
        main.maxParticles = 420;
        main.prewarm = true;
        main.startColor = new Color(1f, 0.85f, 0.6f, 0.8f);
        var em = ps.emission;
        em.rateOverTime = 30f;
        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Box;
        shape.scale = new Vector3(30, 6, 7);
        var noise = ps.noise;
        noise.enabled = true;
        noise.strength = 0.12f;
        noise.frequency = 0.25f;
        var fade = ps.colorOverLifetime;
        fade.enabled = true;
        var g = new Gradient();
        g.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) },
                  new[] { new GradientAlphaKey(0, 0), new GradientAlphaKey(1, 0.3f), new GradientAlphaKey(1, 0.7f), new GradientAlphaKey(0, 1) });
        fade.color = g;
        go.GetComponent<ParticleSystemRenderer>().sharedMaterial = m;
    }

    static T Effect<T>(VolumeProfile profile) where T : VolumeComponent
    {
        var c = profile.Add<T>(true);
        c.name = typeof(T).Name;
        AssetDatabase.AddObjectToAsset(c, profile);
        return c;
    }

    static void PostProcessing()
    {
        var profile = ScriptableObject.CreateInstance<VolumeProfile>();
        AssetDatabase.CreateAsset(profile, "Assets/Settings/Look.asset");
        lookProfile = profile;
        var bloom = Effect<Bloom>(profile);
        bloom.intensity.Override(0.9f);
        bloom.threshold.Override(0.95f);
        bloom.scatter.Override(0.72f);
        var grade = Effect<ColorAdjustments>(profile);
        grade.postExposure.Override(-0.1f);
        grade.contrast.Override(22f);
        grade.saturation.Override(-26f);
        var split = Effect<SplitToning>(profile);
        split.shadows.Override(Hex("3a4f78"));
        split.highlights.Override(Hex("d7a56a"));
        var vignette = Effect<Vignette>(profile);
        vignette.intensity.Override(0.45f);
        var grain = Effect<FilmGrain>(profile);
        grain.type.Override(FilmGrainLookup.Thin1);
        grain.intensity.Override(0.4f);
        grain.response.Override(0.8f);
        var dof = Effect<DepthOfField>(profile);
        dof.mode.Override(DepthOfFieldMode.Gaussian);
        dof.gaussianStart.Override(11f);
        dof.gaussianEnd.Override(30f);
        dof.gaussianMaxRadius.Override(1.4f);
        var ca = Effect<ChromaticAberration>(profile);
        ca.intensity.Override(0.12f);
        vignette.smoothness.Override(0.45f);
        EditorUtility.SetDirty(profile);
        AssetDatabase.SaveAssets();
        var volume = new GameObject("look").AddComponent<Volume>();
        volume.isGlobal = true;
        volume.sharedProfile = profile;
    }

    static Transform Barrel(Vector3 at)
    {
        var b = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        b.name = "barrel";
        Object.DestroyImmediate(b.GetComponent<Collider>());
        b.transform.position = at + Vector3.up * 0.45f;
        b.transform.localScale = new Vector3(0.8f, 0.45f, 0.8f);
        b.GetComponent<Renderer>().sharedMaterial = Mat("5a3a26", 0.8f, 0f, 0f, true);
        foreach (float y in new[] { -0.55f, 0.55f })
        {
            var band = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            Object.DestroyImmediate(band.GetComponent<Collider>());
            band.transform.SetParent(b.transform, false);
            band.transform.localPosition = new Vector3(0, y, 0);
            band.transform.localScale = new Vector3(1.04f, 0.05f, 1.04f);
            band.GetComponent<Renderer>().sharedMaterial = Mat("8d6a34", 0.5f, 0.8f, 0f, true);
        }
        return b.transform;
    }

    static void MakeScene()
    {
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        Solid("floor A", new Vector3(-1.2f, -0.5f, 0.6f), new Vector3(16.4f, 1, 6.4f));
        Solid("floor B", new Vector3(15.75f, -0.5f, 0.6f), new Vector3(14.5f, 1, 6.4f));
        Solid("left wall", new Vector3(-7.25f, 1.5f, 0), new Vector3(0.5f, 4, 4));
        Solid("right wall", new Vector3(20.75f, 1.5f, 0), new Vector3(0.5f, 4, 4));
        Solid("ledger stack", new Vector3(3, 0.35f, 0), new Vector3(1.5f, 0.7f, 4));
        Solid("plinth", new Vector3(4.8f, 0.7f, 0), new Vector3(1.5f, 1.4f, 4));
        Solid("giant weight", new Vector3(-0.2f, 0.65f, 0.9f), new Vector3(1.2f, 1.3f, 1.6f));
        Solid("pan 1", new Vector3(11.5f, 0.4f, 0), new Vector3(2, 0.2f, 4));
        Solid("pan 2", new Vector3(15.5f, 1.0f, 0), new Vector3(2, 0.2f, 4));

        var hall = Model("hall", null, true);
        hall.transform.rotation = Quaternion.Euler(0, 180, 0);

        var player = new GameObject("Moshak");
        player.transform.position = new Vector3(-3, 0.1f, 0);
        var cc = player.AddComponent<CharacterController>();
        cc.height = 1f;
        cc.radius = 0.22f;
        cc.center = new Vector3(0, 0.5f, 0);
        cc.stepOffset = 0.2f;
        cc.skinWidth = 0.03f;
        var motor = player.AddComponent<PlayerMotor>();
        player.AddComponent<Carrier>();
        var model = Model("moshak", player.transform);
        model.transform.localRotation = Quaternion.Euler(0, 180, 0);
        motor.model = model.transform;
        player.AddComponent<Puppet>();

        var monster = new GameObject("spider");
        monster.transform.position = new Vector3(14f, 0, 1.2f);
        monster.transform.rotation = Quaternion.Euler(0, 180, 0);
        var spider = monster.AddComponent<Spider>();
        spider.model = Model("collector", monster.transform).transform;
        spider.prey = motor;

        var cam = new GameObject("camera").AddComponent<Camera>();
        cam.tag = "MainCamera";
        cam.fieldOfView = 31f;
        cam.rect = new Rect(0, 0.07f, 1, 0.86f);
        cam.transform.rotation = Quaternion.Euler(9f, 0, 0);
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = Hex("14142a");
        cam.allowHDR = true;
        cam.gameObject.AddComponent<AudioListener>();
        cam.gameObject.AddComponent<SideCamera>().target = player.transform;
        cam.gameObject.AddComponent<UniversalAdditionalCameraData>().renderPostProcessing = true;

        Sun("key", new Vector3(42, 38, 0), "ffd2a0", 0.75f, true);
        Sun("moonlight", new Vector3(28, 205, 0), "6fb4e0", 0.5f, false);
        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = Hex("3a4466");
        RenderSettings.ambientEquatorColor = Hex("2d2a45");
        RenderSettings.ambientGroundColor = Hex("181420");
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.Linear;
        RenderSettings.fogColor = Hex("111828");
        RenderSettings.fogStartDistance = 8f;
        RenderSettings.fogEndDistance = 26f;

        var lampGlow = GlowMat("lamp", "ffa447", 0.55f, false);
        var candleGlow = GlowMat("candle", "ff8c30", 0.35f, false);
        foreach (var at in new[] { new Vector3(-3.4f, 2.7f, 1.4f), new Vector3(2.2f, 3.2f, 2.2f),
                                   new Vector3(9.6f, 2.9f, 1.6f), new Vector3(17.6f, 3.1f, 1.5f) })
        {
            Point(at + new Vector3(0, -0.15f, -0.3f), "ffb060", 9f, 7f);
            Halo(at, 1.8f, 1.8f, lampGlow, 0, 0.16f);
        }
        foreach (var at in new[] { new Vector3(-5.9f, 0.45f, 2.4f), new Vector3(-2.6f, 0.45f, 3.3f), new Vector3(1.5f, 0.45f, 2.7f),
                                   new Vector3(6.2f, 0.45f, 2.2f), new Vector3(9.2f, 0.45f, 3.2f), new Vector3(13.2f, 0.45f, 2.4f),
                                   new Vector3(18.4f, 0.45f, 2.3f), new Vector3(4.8f, 1.85f, 1.4f) })
            Halo(at, 1.1f, 0.9f, candleGlow, 0, 0.25f);
        Point(new Vector3(-2.4f, 0.9f, 2.9f), "ff9040", 4f, 5f);
        Point(new Vector3(13.2f, 0.9f, 2.0f), "ff9040", 4f, 5f);
        Point(new Vector3(2.4f, 4.4f, 8.5f), "7fd8e8", 30f, 11f);
        Point(new Vector3(19.8f, 4.2f, 8.5f), "ffc070", 22f, 10f);
        Point(new Vector3(15.5f, 3.2f, 7.2f), "9ab8ff", 22f, 10f);
        Point(new Vector3(7.75f, -2.6f, 0.2f), "ff7a30", 9f, 6f);

        var moonShaft = GlowMat("shaft-moon", "6fc8e0", 0.16f, true);
        Halo(new Vector3(1.0f, 3.0f, 4.6f), 2.4f, 7.5f, moonShaft, -24f);
        Halo(new Vector3(3.6f, 3.2f, 4.9f), 1.3f, 7.5f, moonShaft, -20f);
        var goldShaft = GlowMat("shaft-gold", "ffc878", 0.12f, true);
        Halo(new Vector3(18.4f, 2.8f, 4.5f), 2.2f, 7f, goldShaft, -22f);
        Halo(new Vector3(13.4f, 3.4f, 5.2f), 3.2f, 8f, GlowMat("shaft-high", "b9a0ff", 0.07f, true));
        Halo(new Vector3(7.75f, -1.9f, 0.4f), 2.6f, 3.2f, GlowMat("chasm", "ff6a20", 0.7f, false));
        Halo(new Vector3(2.4f, 4.6f, 10.0f), 7.5f, 7.5f, GlowMat("moon", "5fb8d0", 0.3f, false));
        Point(new Vector3(19.6f, 1.5f, 6.6f), "ffd890", 14f, 9f);
        Halo(new Vector3(19.6f, 1.9f, 7.4f), 5f, 6f, GlowMat("door", "ffc070", 0.5f, false));
        Dust(GlowMat("dust", "ffd9a0", 0.9f, false));
        PostProcessing();

        // Throwable jars. Layer 2 keeps them out of the climbing rays.
        var shards = Mat("8a5a2c", 0.4f);
        foreach (var at in new[] { new Vector3(-4.2f, 0, -0.4f), new Vector3(-5.2f, 0, 0.6f), new Vector3(1.4f, 0, -1.2f),
                                   new Vector3(6.2f, 0, 0.8f), new Vector3(9.5f, 0, -0.8f), new Vector3(18.5f, 0, 0.2f) })
        {
            var jar = new GameObject("jar");
            jar.layer = 2;
            jar.transform.position = at;
            var shape = jar.AddComponent<CapsuleCollider>();
            shape.center = new Vector3(0, 0.19f, 0);
            shape.height = 0.38f;
            shape.radius = 0.15f;
            var body = jar.AddComponent<Rigidbody>();
            body.isKinematic = true;
            body.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;
            jar.AddComponent<Jar>().shardMaterial = shards;
            Model("jar", jar.transform);
        }

        var spots = new[] { Barrel(new Vector3(6.1f, 0, -1.5f)), Barrel(new Vector3(10.0f, 0, -1.6f)), Barrel(new Vector3(13.6f, 0, -1.5f)) };
        var hider = player.AddComponent<Hider>();
        hider.spots = spots;
        hider.motor = motor;

        var ring = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
        ring.SetColor("_BaseColor", Hex("ffd27a"));
        AssetDatabase.CreateAsset(ring, "Assets/Materials/noise-ring.mat");

        var game = new GameObject("game");
        game.AddComponent<Sfx>();
        game.AddComponent<Bars>();
        game.AddComponent<NoiseRings>().material = ring;
        var hud = game.AddComponent<Hud>();
        hud.paint = paint;
        hud.look = lookProfile;
        game.AddComponent<Ambience>().spider = spider;
        var level = game.AddComponent<Level>();
        level.player = motor;
        level.spider = spider;
        level.hider = hider;
        // (test wiring below)
        var test = game.AddComponent<AutoTest>();
        test.player = motor;
        test.spider = spider;
        test.hider = hider;
        test.level = level;

        EditorSceneManager.SaveScene(scene, "Assets/Scenes/Level.unity");
    }
}
