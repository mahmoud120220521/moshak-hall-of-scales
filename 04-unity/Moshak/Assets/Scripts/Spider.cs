using UnityEngine;

/// The blind bell collector. It cannot see: it walks to whatever it hears, and catches by touch.
/// It waits on the far wall and crawls down when the hero crosses the gap.
public class Spider : MonoBehaviour
{
    public enum Mood { Patrol, Listen, Hunt, Search, Perched, Descend, Stunned }

    public static Spider Instance;
    public Transform model;
    public PlayerMotor prey;
    public float patrolMin = 10f, patrolMax = 18.5f, walkSpeed = 0.9f, huntSpeed = 2.9f;

    public Mood mood = Mood.Patrol;
    public int Catches { get; private set; }
    public float StunAge => stunTimer > 0 ? 2.4f - stunTimer : 99f;
    public void SetCatches(int n) { Catches = n; }

    static readonly Vector3 Perch_ = new Vector3(15.6f, 5.0f, 10.0f);
    Vector3 home, target, modelRest;
    float timer, gait, yaw = 180f, way = -1f, caughtFor = -1f, ringIn, wall, stunTimer, flash;
    int phase;
    bool chase;
    class Part { public Transform t; public Quaternion rest; public Vector3 up, front, side; public float sign; public int group; }
    readonly Part[] legs = new Part[6], knees = new Part[6];
    Part head, bells, armL, armR;
    Renderer[] skins;
    MaterialPropertyBlock block;

    void Awake() { Instance = this; home = transform.position; }
    void OnEnable() => Noise.Heard += Hear;
    void OnDisable() => Noise.Heard -= Hear;

    void Start()
    {
        modelRest = model.localPosition;
        skins = model.GetComponentsInChildren<Renderer>();
        block = new MaterialPropertyBlock();
        var all = model.GetComponentsInChildren<Transform>();
        Part Find(string name)
        {
            var t = System.Array.Find(all, x => x.name == name);
            if (!t) { Debug.LogError("MOSHAK spider missing " + name); return null; }
            return new Part
            {
                t = t, rest = t.localRotation,
                up = t.parent.InverseTransformDirection(model.up),
                front = t.parent.InverseTransformDirection(model.forward),
                side = t.parent.InverseTransformDirection(model.right),
                sign = Mathf.Sign(Vector3.Dot(t.position - model.position, model.right)),
            };
        }
        for (int i = 0; i < 6; i++)
        {
            legs[i] = Find("leg" + i);
            knees[i] = Find("knee" + i);
            if (legs[i] != null) legs[i].group = (i % 3 + (i >= 3 ? 1 : 0)) % 2;
        }
        head = Find("head");
        bells = Find("bells");
        armL = Find("armL");
        armR = Find("armR");
    }

    public bool Contains(Vector3 p)
    {
        if (!isActiveAndEnabled || mood == Mood.Perched || mood == Mood.Descend) return false;
        var c = transform.position;
        return Mathf.Abs(p.x - c.x) < 1.3f && Mathf.Abs(p.z - c.z) < 1.5f && p.y > c.y - 0.3f && p.y < c.y + 2.7f;
    }

    /// A thrown jar landed on it.
    public void Hit()
    {
        if (caughtFor >= 0 || mood == Mood.Perched || mood == Mood.Descend || mood == Mood.Stunned) return;
        mood = Mood.Stunned;
        stunTimer = 2.4f;
        flash = 1f;
        chase = false;
        Sfx.Screech();
    }

    public void Perch()
    {
        mood = Mood.Perched;
        wall = 1f;
        phase = 0;
        caughtFor = -1f;
        transform.position = Perch_;
        Pose();
    }

    public void Descend()
    {
        if (mood != Mood.Perched) return;
        mood = Mood.Descend;
        phase = 0;
        Sfx.Hiss();
    }

    void Pose() => transform.rotation = Quaternion.Euler(-90f * wall, 0, 0) * Quaternion.Euler(0, yaw, 0);

    void Hear(Vector3 at, float radius)
    {
        if (caughtFor >= 0 || mood == Mood.Stunned || mood == Mood.Descend) return;
        if (mood == Mood.Perched)
        {
            if (at.x > 7.5f && Mathf.Abs(at.x - transform.position.x) < radius + 8f) Descend();
            return;
        }
        Vector2 d = new Vector2(at.x - transform.position.x, at.z - transform.position.z);
        if (d.magnitude > radius + 0.8f) return;
        target = new Vector3(Mathf.Clamp(at.x, -5.6f, 19.5f), 0, Mathf.Clamp(at.z, -0.4f, 1.6f));
        if (mood == Mood.Hunt || mood == Mood.Listen) return;
        mood = Mood.Listen;
        timer = 0.7f;
        Sfx.Hiss();
    }

    public void Chase() { if (caughtFor >= 0 || mood == Mood.Perched || mood == Mood.Descend) return; chase = true; mood = Mood.Hunt; Sfx.Screech(); }

    void Update()
    {
        float dt = Time.deltaTime;
        if (caughtFor >= 0) { Caught(dt); return; }
        Flash(dt);

        if (mood == Mood.Perched)
        {
            transform.position = Perch_ + new Vector3(Mathf.Sin(Time.time * 0.7f) * 0.1f, 0, 0);
            Pose();
            Animate(0.35f, dt);
            return;
        }
        if (mood == Mood.Descend) { DescendStep(dt); return; }

        Vector3 p = transform.position;
        float speed = 0f;
        Vector3 goal = p;
        timer -= dt;
        switch (mood)
        {
            case Mood.Patrol:
                goal = new Vector3(way < 0 ? patrolMin : patrolMax, p.y, home.z);
                speed = walkSpeed;
                if (Mathf.Abs(p.x - goal.x) < 0.2f) way = -way;
                break;
            case Mood.Listen:
                if (timer <= 0) mood = Mood.Hunt;
                break;
            case Mood.Hunt:
                if (chase) target = new Vector3(prey.transform.position.x, 0, Mathf.Clamp(prey.transform.position.z, -0.4f, 1.6f));
                goal = target;
                speed = chase ? huntSpeed + 0.35f : huntSpeed;
                if (new Vector2(p.x - target.x, p.z - target.z).magnitude < 0.35f) { if (chase) speed = 0; else { mood = Mood.Search; timer = 3.5f; } }
                break;
            case Mood.Search:
                if (timer <= 0) mood = Mood.Patrol;
                break;
            case Mood.Stunned:
                stunTimer -= dt;
                if (stunTimer <= 0)
                {
                    target = new Vector3(Mathf.Clamp(prey.transform.position.x, -5.6f, 19.5f), 0, Mathf.Clamp(prey.transform.position.z, -0.4f, 1.6f));
                    mood = Mood.Hunt;
                }
                break;
        }

        Vector3 flat = new Vector3(goal.x - p.x, 0, goal.z - p.z);
        float step = Mathf.Min(flat.magnitude, speed * dt);
        if (flat.magnitude > 0.05f && speed > 0) p += flat.normalized * step;

        // Its long legs carry it over whatever is below.
        float ground = float.NegativeInfinity;
        for (int i = -1; i <= 1; i++)
            if (Physics.Raycast(new Vector3(p.x + i * 0.9f, 4.5f, p.z), Vector3.down, out RaycastHit hit, 9f))
                ground = Mathf.Max(ground, hit.point.y);
        if (ground > float.NegativeInfinity) p.y = Mathf.MoveTowards(p.y, ground, 2.5f * dt);
        transform.position = p;

        // Face roughly where it walks, but keep the face turned toward us.
        float wantYaw = speed > 0 && Mathf.Abs(flat.x) > 0.1f ? 180f - Mathf.Sign(flat.x) * 50f : 180f;
        if (mood == Mood.Search) wantYaw = 180f + Mathf.Sin(Time.time * 1.7f) * 55f;
        yaw = Mathf.LerpAngle(yaw, wantYaw, 1f - Mathf.Exp(-3f * dt));
        wall = Mathf.MoveTowards(wall, 0f, dt);
        Pose();

        Animate(mood == Mood.Stunned ? 2.6f : speed, dt);

        Vector3 h = prey.transform.position - p;
        if (mood != Mood.Stunned && !Hider.Hidden && Mathf.Abs(h.x) < 1.05f && Mathf.Abs(h.z) < 1.5f && h.y > -1f && h.y < 1.7f)
        {
            caughtFor = 0f;
            Catches++;
            Sfx.Screech();
        }
    }

    void DescendStep(float dt)
    {
        Vector3 p = transform.position;
        if (phase == 0)
        {
            p.y = Mathf.MoveTowards(p.y, 0.2f, 1.9f * dt);
            p.x = Mathf.MoveTowards(p.x, home.x, 0.4f * dt);
            if (p.y <= 0.25f) phase = 1;
            Animate(1.6f, dt);
        }
        else
        {
            wall = Mathf.MoveTowards(wall, 0f, dt * 0.9f);
            Vector3 goal = new Vector3(home.x, 0, home.z);
            Vector3 flat = new Vector3(goal.x - p.x, 0, goal.z - p.z);
            p += flat.normalized * Mathf.Min(flat.magnitude, 2.8f * dt);
            p.y = Mathf.MoveTowards(p.y, 0f, 3f * dt);
            Animate(2.2f, dt);
            if (wall <= 0f && flat.magnitude < 0.25f) { mood = Mood.Patrol; p.y = 0; }
        }
        transform.position = p;
        Pose();
    }

    void Flash(float dt)
    {
        if (flash <= 0 || skins == null) return;
        flash = Mathf.Max(0, flash - dt * 0.9f);
        block.SetFloat("_Emission", flash * 1.1f);
        foreach (var r in skins) r.SetPropertyBlock(flash > 0 ? block : null);
    }

    void Animate(float speed, float dt)
    {
        gait += speed * dt * 5.5f + dt * 1.2f;
        float moving = speed > 0 ? 1f : 0f;
        float k = 1f - Mathf.Exp(-18f * dt);
        for (int i = 0; i < 6; i++)
        {
            Part leg = legs[i], knee = knees[i];
            if (leg == null || knee == null) continue;
            float ph = gait + leg.group * Mathf.PI;
            float lift = Mathf.Max(0, Mathf.Sin(ph)) * 38f * moving + Mathf.Max(0, Mathf.Sin(Time.time * 2f + i)) * 5f;
            float swing = Mathf.Cos(ph) * 28f * moving + Mathf.Sin(Time.time * 1.6f + i * 1.3f) * 4f;
            float twitch = Mathf.PerlinNoise(i * 3.1f, Time.time * 1.3f) * 5f - 2.5f;
            Quaternion want = Quaternion.AngleAxis(swing * leg.sign, leg.up) * Quaternion.AngleAxis(leg.sign * (lift + twitch), leg.front) * leg.rest;
            leg.t.localRotation = Quaternion.Slerp(leg.t.localRotation, want, k);
            Quaternion bend = Quaternion.AngleAxis(-leg.sign * lift * 1.1f, knee.front) * knee.rest;
            knee.t.localRotation = Quaternion.Slerp(knee.t.localRotation, bend, k);
        }
        float t = Time.time;
        float tilt = mood == Mood.Listen ? 28f : mood == Mood.Stunned ? Mathf.Sin(t * 30f) * 30f : Mathf.Sin(t * 0.9f) * 7f;
        if (head != null)
            head.t.localRotation = Quaternion.Slerp(head.t.localRotation,
                Quaternion.AngleAxis(tilt, head.front) * Quaternion.AngleAxis(mood == Mood.Hunt ? 12f : 0f, head.side) * head.rest,
                1f - Mathf.Exp(-8f * dt));
        if (bells != null) bells.t.localRotation = Quaternion.AngleAxis(Mathf.Sin(t * 5f) * (2f + 7f * moving), bells.front) * bells.rest;
        foreach (var arm in new[] { armL, armR })
            if (arm != null)
                arm.t.localRotation = Quaternion.AngleAxis(Mathf.Sin(t * (mood == Mood.Search || mood == Mood.Stunned ? 6f : 2f) + arm.sign) * (mood == Mood.Search ? 22f : mood == Mood.Stunned ? 40f : 8f), arm.side) * arm.rest;
        float breathe = Mathf.Sin(t * 2f) * 0.035f + (mood == Mood.Listen ? 0.22f : mood == Mood.Hunt ? -0.18f : 0f);
        Vector3 shake = mood == Mood.Stunned ? new Vector3(Mathf.Sin(t * 45f), 0, Mathf.Cos(t * 38f)) * 0.06f : Vector3.zero;
        model.localPosition = Vector3.Lerp(model.localPosition, modelRest + Vector3.up * breathe + shake, 1f - Mathf.Exp(-6f * dt));

        ringIn -= dt;
        if (speed > 0 && ringIn <= 0)
        {
            float near = Mathf.Clamp01(1f - Mathf.Abs(transform.position.x - prey.transform.position.x) / 14f);
            Sfx.Bell(0.05f + near * 0.35f);
            ringIn = mood == Mood.Hunt ? 0.28f : 0.75f;
        }
    }

    void Caught(float dt)
    {
        caughtFor += dt;
        prey.scripted = true;
        prey.move = Vector2.zero;
        if (caughtFor > 1.2f)
        {
            prey.Respawn();
            prey.scripted = prey.autoplay;
            ResetHunt();
        }
    }

    public void ResetHunt()
    {
        transform.position = home;
        mood = Mood.Patrol;
        chase = false;
        wall = 0f;
        caughtFor = -1f;
        way = -1f;
        flash = 0f;
        Pose();
    }

    void OnGUI()
    {
        if (caughtFor < 0) return;
        GUI.color = new Color(0, 0, 0, Mathf.Clamp01(caughtFor * 1.6f));
        GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), Texture2D.whiteTexture);
        GUI.color = Color.white;
    }
}
