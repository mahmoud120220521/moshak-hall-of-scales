using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

/// Player choices: language, volumes, picture quality. Quality always starts light.
public static class Settings
{
    public static int Lang;                 // 0 English, 1 Arabic
    public static float Music = 0.8f, Sfx = 0.9f;
    public static bool High;
    public static ScriptableRendererFeature Paint;
    public static VolumeProfile Look;

    public static bool Arabic => Lang == 1;

    public static void Load()
    {
        Lang = PlayerPrefs.GetInt("lang", 0);
        Music = PlayerPrefs.GetFloat("music", 0.8f);
        Sfx = PlayerPrefs.GetFloat("sfx", 0.9f);
    }

    public static void Save()
    {
        PlayerPrefs.SetInt("lang", Lang);
        PlayerPrefs.SetFloat("music", Music);
        PlayerPrefs.SetFloat("sfx", Sfx);
        PlayerPrefs.Save();
    }

    public static void ApplyQuality()
    {
        if (Paint) Paint.SetActive(High);
        if (Look)
        {
            if (Look.TryGet(out DepthOfField d)) d.active = High;
            if (Look.TryGet(out FilmGrain g)) g.active = High;
            if (Look.TryGet(out ChromaticAberration c)) c.active = High;
        }
        var urp = UniversalRenderPipeline.asset;
        if (urp) urp.msaaSampleCount = High ? 4 : 2;
    }
}
