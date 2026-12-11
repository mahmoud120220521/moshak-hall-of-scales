using UnityEngine;

/// The hall's own sounds: a low drone that tightens when the spider hunts, drips, chain creaks, far gears.
public class Ambience : MonoBehaviour
{
    public Spider spider;
    AudioSource drone, tense;
    AudioClip[] drips = new AudioClip[3], creaks = new AudioClip[2];
    float next = 2f, level;
    const int Rate = 22050;

    static AudioClip Make(string name, float seconds, System.Func<float, float> f, bool loop = false)
    {
        int n = (int)(seconds * Rate);
        var d = new float[n];
        for (int i = 0; i < n; i++) d[i] = f(i / (float)Rate);
        var c = AudioClip.Create(name, n, 1, Rate, false);
        c.SetData(d, 0);
        return c;
    }

    void Start()
    {
        // Loops are whole-cycle sines so they join without clicks.
        var low = Make("drone", 8f, t => (Mathf.Sin(t * 2 * Mathf.PI * 55f) * 0.5f + Mathf.Sin(t * 2 * Mathf.PI * 82.5f) * 0.25f
            + Mathf.Sin(t * 2 * Mathf.PI * 110.25f) * 0.12f * (0.5f + 0.5f * Mathf.Sin(t * 2 * Mathf.PI / 8f))));
        var high = Make("tense", 8f, t => (Mathf.Sin(t * 2 * Mathf.PI * 233f) * 0.25f + Mathf.Sin(t * 2 * Mathf.PI * 246.5f) * 0.25f)
            * (0.6f + 0.4f * Mathf.Sin(t * 2 * Mathf.PI * 2f)));
        drone = Source(low, 0.18f);
        tense = Source(high, 0f);
        for (int i = 0; i < drips.Length; i++)
        {
            float pitch = 900f + i * 260f;
            drips[i] = Make("drip", 0.5f, t => Mathf.Sin(t * 2 * Mathf.PI * pitch * (1 + t * 1.5f)) * Mathf.Exp(-t * 18f) * 0.4f);
        }
        var rng = new System.Random(3);
        for (int i = 0; i < creaks.Length; i++)
        {
            float f0 = 120f + i * 45f;
            creaks[i] = Make("creak", 1.2f, t => Mathf.Sin(t * 2 * Mathf.PI * f0 * (1 + 0.4f * Mathf.Sin(t * 7f)))
                * Mathf.Sin(Mathf.PI * t / 1.2f) * 0.18f * (0.7f + 0.3f * Mathf.Sign(Mathf.Sin(t * 90f))));
        }
    }

    AudioSource Source(AudioClip c, float volume)
    {
        var s = gameObject.AddComponent<AudioSource>();
        s.clip = c;
        s.loop = true;
        s.volume = volume;
        s.spatialBlend = 0;
        s.Play();
        return s;
    }

    void Update()
    {
        float want = spider && spider.enabled ? (spider.mood == Spider.Mood.Hunt ? 1f : spider.mood == Spider.Mood.Listen ? 0.6f : 0f) : 0f;
        level = Mathf.MoveTowards(level, want, Time.deltaTime * 0.8f);
        tense.volume = level * 0.16f * Settings.Music;
        drone.volume = 0.18f * Settings.Music;
        drone.pitch = 1f - level * 0.04f;
        next -= Time.deltaTime;
        if (Level.Title) return;
        if (next > 0) return;
        next = Random.Range(2.5f, 7f);
        var clip = Random.value < 0.65f ? drips[Random.Range(0, drips.Length)] : creaks[Random.Range(0, creaks.Length)];
        AudioSource.PlayClipAtPoint(clip, Camera.main.transform.position + new Vector3(Random.Range(-8f, 8f), 0, 4f), Random.Range(0.35f, 0.7f) * Settings.Sfx);
    }
}
