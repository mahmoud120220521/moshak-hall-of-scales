using UnityEngine;

/// All sounds are generated here, so there are no files and no licences to track.
public class Sfx : MonoBehaviour
{
    static Sfx instance;
    AudioSource source;
    AudioClip step, thud, whoosh, smash, clink, hiss, screech, bell;
    const int Rate = 44100;

    void Awake()
    {
        instance = this;
        source = gameObject.AddComponent<AudioSource>();
        var rng = new System.Random(5);
        float low = 0;
        float White() => (float)rng.NextDouble() * 2f - 1f;
        float Soft(float k) => low += (White() - low) * k;

        step = Make("step", 0.09f, t => Soft(0.12f) * Mathf.Exp(-t * 55f) * 2.2f);
        thud = Make("thud", 0.25f, t => (Mathf.Sin(t * 2 * Mathf.PI * (90f - 140f * t)) * 0.8f + Soft(0.08f)) * Mathf.Exp(-t * 18f));
        whoosh = Make("whoosh", 0.3f, t => Soft(0.05f) * Mathf.Sin(Mathf.PI * t / 0.3f) * 1.6f);
        smash = Make("smash", 0.7f, t =>
        {
            float v = White() * Mathf.Exp(-t * 14f) * 0.8f;
            foreach (var f in new[] { 2100f, 3350f, 4870f }) v += Mathf.Sin(t * 2 * Mathf.PI * f) * Mathf.Exp(-t * (f / 400f)) * 0.25f;
            return v + (rng.NextDouble() < 0.004 ? White() : 0f) * Mathf.Exp(-t * 4f);
        });
        hiss = Make("hiss", 0.8f, t => Soft(0.6f) * Mathf.Sin(Mathf.PI * t / 0.8f) * (0.6f + 0.4f * Mathf.Sin(t * 90f)) * 0.7f);
        screech = Make("screech", 1.1f, t => (Mathf.Sin(t * 2 * Mathf.PI * (700f + 500f * Mathf.Sin(t * 9f))) * 0.45f
            + Mathf.Sin(t * 2 * Mathf.PI * 1337f * (1f + 0.3f * t)) * 0.3f + White() * 0.25f) * Mathf.Sin(Mathf.PI * Mathf.Min(1f, t / 1.1f)));
        bell = Make("bell", 0.9f, t => (Mathf.Sin(t * 2 * Mathf.PI * 523f) + 0.6f * Mathf.Sin(t * 2 * Mathf.PI * 1247f)
            + 0.35f * Mathf.Sin(t * 2 * Mathf.PI * 1891f)) * Mathf.Exp(-t * 6f) * 0.35f);
        clink = Make("clink", 0.18f, t => (Mathf.Sin(t * 2 * Mathf.PI * 1400f) + 0.5f * Mathf.Sin(t * 2 * Mathf.PI * 2210f)) * Mathf.Exp(-t * 30f) * 0.4f);
    }

    static AudioClip Make(string name, float seconds, System.Func<float, float> wave)
    {
        var data = new float[(int)(seconds * Rate)];
        for (int i = 0; i < data.Length; i++) data[i] = Mathf.Clamp(wave(i / (float)Rate), -1f, 1f);
        var clip = AudioClip.Create(name, data.Length, 1, Rate, false);
        clip.SetData(data, 0);
        return clip;
    }

    static void Play(AudioClip clip, float volume, float spread = 0.12f)
    {
        instance.source.pitch = Random.Range(1f - spread, 1f + spread);
        instance.source.PlayOneShot(clip, volume * Settings.Sfx);
    }

    public static void Step(float volume) { if (instance) Play(instance.step, volume); }
    public static void Thud(float volume) { if (instance) Play(instance.thud, volume); }
    public static void Hiss() { if (instance) Play(instance.hiss, 0.6f); }
    public static void Screech() { if (instance) Play(instance.screech, 0.8f, 0.04f); }
    public static void Bell(float volume) { if (instance) Play(instance.bell, volume, 0.2f); }
    public static void Whoosh() { if (instance) Play(instance.whoosh, 0.5f); }
    public static void Smash() { if (instance) Play(instance.smash, 1f, 0.08f); }
    public static void Clink(float volume) { if (instance) Play(instance.clink, volume); }
}
