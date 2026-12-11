using UnityEngine;

/// Barrels the hero can crawl into. A hidden hero cannot be caught.
public class Hider : MonoBehaviour
{
    public Transform[] spots;
    public PlayerMotor motor;
    public static bool Hidden;
    GameObject body;

    void Start() { Hidden = false; body = motor.model.gameObject; }

    public Transform Near()
    {
        Transform best = null;
        float d = 1.1f;
        foreach (var s in spots)
        {
            var p = s.position - transform.position;
            p.y = 0;
            if (p.magnitude < d) { d = p.magnitude; best = s; }
        }
        return best;
    }

    void Update()
    {
        if (Level.Title || Level.Won || !Input.GetKeyDown(KeyCode.F)) return;
        Toggle();
    }

    public void Toggle()
    {
        if (Hidden)
        {
            Hidden = false;
            body.SetActive(true);
            motor.scripted = motor.autoplay;
            return;
        }
        if (Level.Chasing || motor.Climbing || GetComponent<Carrier>().Holding) return;
        var spot = Near();
        if (!spot) return;
        Hidden = true;
        motor.move = Vector2.zero;
        motor.scripted = true;
        body.SetActive(false);
    }

    void OnGUI()
    {
        if (!Hidden) return;
        GUI.color = new Color(0, 0, 0, 0.35f);
        GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), Texture2D.whiteTexture);
        GUI.color = Color.white;
    }
}
