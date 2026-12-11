using UnityEngine;

/// Poses the jointed model every frame. Every joint eases toward its target, so nothing snaps.
[RequireComponent(typeof(PlayerMotor))]
public class Puppet : MonoBehaviour
{
    enum J { LegL, KneeL, LegR, KneeR, ArmL, ElbowL, ArmR, ElbowR, Chest, Head, Scarf, Count }
    static readonly string[] Names = { "legL", "kneeL", "legR", "kneeR", "armL", "elbowL", "armR", "elbowR", "chest", "head", "scarf" };

    class Joint
    {
        public Transform t;
        public Quaternion rest;
        public Vector3 scale;
        public Vector3 side, up, front;   // character axes, expressed in the parent's rest frame
        public Vector3 now, goal;         // x = swing (negative = forward), y = turn, z = spread
    }

    readonly Joint[] joints = new Joint[(int)J.Count];
    PlayerMotor motor;
    Transform model;
    float phase, blend, idle;
    int footfall;

    void Start()
    {
        motor = GetComponent<PlayerMotor>();
        model = motor.model;
        var all = model.GetComponentsInChildren<Transform>();
        for (int i = 0; i < joints.Length; i++)
        {
            var found = System.Array.Find(all, t => t.name == Names[i]);
            if (!found) { Debug.LogError("MOSHAK missing joint " + Names[i]); continue; }
            joints[i] = new Joint
            {
                t = found,
                rest = found.localRotation,
                scale = found.localScale,
                side = found.parent.InverseTransformDirection(model.right),
                up = found.parent.InverseTransformDirection(model.up),
                front = found.parent.InverseTransformDirection(model.forward),
            };
        }
    }

    void Set(J joint, float swing, float turn = 0, float spread = 0)
    {
        if (joints[(int)joint] != null) joints[(int)joint].goal = new Vector3(swing, turn, spread);
    }

    void LateUpdate()
    {
        float dt = Time.deltaTime;
        Vector3 v = motor.Velocity;
        float speed = new Vector2(v.x, v.z).magnitude;
        bool moving = motor.Grounded && speed > 0.15f && !motor.Climbing;
        blend = Mathf.MoveTowards(blend, moving ? 1f : 0f, 5f * dt);

        float height = 0f, rate = 14f;
        if (motor.Climbing) { ClimbPose(motor.ClimbProgress); rate = 18f; }
        else if (!motor.Grounded) AirPose(v.y);
        else height = GroundPose(speed, moving, dt);

        // Cartoon stretch: the arms grow a little while climbing, so the hands clear the big pot.
        float reach = motor.Climbing && motor.ClimbProgress < 0.75f ? 1.45f : 1f;
        foreach (var j in new[] { joints[(int)J.ArmL], joints[(int)J.ArmR] })
            if (j != null) j.t.localScale = Vector3.Lerp(j.t.localScale.sqrMagnitude > 0 ? j.t.localScale : j.scale, j.scale * reach, 1f - Mathf.Exp(-15f * dt));

        float k = 1f - Mathf.Exp(-rate * dt);
        foreach (var j in joints)
        {
            if (j == null) continue;
            j.now = Vector3.Lerp(j.now, j.goal, k);
            j.t.localRotation = Quaternion.AngleAxis(j.now.y, j.up) * Quaternion.AngleAxis(j.now.z, j.front)
                              * Quaternion.AngleAxis(j.now.x, j.side) * j.rest;
        }
        model.localPosition = Vector3.Lerp(model.localPosition, new Vector3(0, height - 0.02f, 0), 20f * dt);
    }

    float GroundPose(float speed, bool moving, float dt)
    {
        bool sneak = motor.tiptoe, run = motor.run && !sneak;
        phase += speed * dt * (run ? 5.6f : sneak ? 8.5f : 7.2f);
        idle += dt;
        float s = Mathf.Sin(phase), c = Mathf.Cos(phase);

        float thigh = run ? 52f : sneak ? 30f : 36f;
        float knee = run ? 95f : sneak ? 70f : 55f;
        float arm = run ? 62f : sneak ? 14f : 38f;
        float crouch = sneak ? 1f : 0f;

        Set(J.LegL, (-s * thigh - 28f * crouch) * blend - 24f * crouch * (1 - blend));
        Set(J.LegR, (s * thigh - 28f * crouch) * blend - 24f * crouch * (1 - blend));
        // A knee folds while its leg is swinging forward.
        Set(J.KneeL, (8f + Mathf.Max(0, c) * knee) * blend + 50f * crouch);
        Set(J.KneeR, (8f + Mathf.Max(0, -c) * knee) * blend + 50f * crouch);

        float breathe = Mathf.Sin(idle * 2.1f);
        if (motor.carrying)
        {
            Set(J.ArmL, -62f, 0, 8f); Set(J.ArmR, -62f, 0, -8f);
            Set(J.ElbowL, -38f); Set(J.ElbowR, -38f);
        }
        else
        {
            // Arms swing against the legs; the elbow bends on the forward swing.
            float bend = run ? 70f : sneak ? 55f : 18f;
            Set(J.ArmL, s * arm * blend - 25f * crouch + breathe * 2.5f * (1 - blend), 0, -4f - breathe * 1.5f);
            Set(J.ArmR, -s * arm * blend - 25f * crouch + breathe * 2.5f * (1 - blend), 0, 4f + breathe * 1.5f);
            Set(J.ElbowL, -bend - Mathf.Max(0, -s) * 35f * blend);
            Set(J.ElbowR, -bend - Mathf.Max(0, s) * 35f * blend);
        }

        float lean = (run ? 18f : sneak ? 24f : 6f) * blend + crouch * 8f;
        Set(J.Chest, lean + breathe * 1.6f * (1 - blend), s * 7f * blend);
        // Standing still he listens: now and then he looks around.
        float look = Mathf.Sin(idle * 0.7f) > 0.3f ? Mathf.Sin(idle * 1.6f) * 28f : 0f;
        Set(J.Head, -lean * 0.7f + c * c * 4f * blend, -s * 5f * blend + look * (1 - blend));
        Set(J.Scarf, speed * 14f + Mathf.Sin(idle * 7f) * 4f * (0.2f + blend), 0, s * 6f * blend);

        // One footfall every half cycle: sound for you, and for the monster later.
        int now = Mathf.FloorToInt(phase / Mathf.PI);
        if (now != footfall && moving)
        {
            Sfx.Step(sneak ? 0.08f : run ? 0.8f : 0.4f);
            Noise.Emit(transform.position, sneak ? Noise.Sneak : run ? Noise.Run : Noise.Walk);
        }
        footfall = now;

        float bob = Mathf.Abs(c) * (run ? 0.065f : sneak ? 0.012f : 0.032f) * blend;
        return bob - 0.055f * crouch;
    }

    void AirPose(float vertical)
    {
        float up = Mathf.Clamp01(vertical / 4f * 0.5f + 0.5f);
        float arm = Mathf.Lerp(-70f, -135f, up);
        Set(J.ArmL, arm, 0, -22f); Set(J.ArmR, motor.carrying ? -80f : arm + 25f, 0, 22f);
        Set(J.ElbowL, -35f); Set(J.ElbowR, -35f);
        Set(J.LegL, -48f); Set(J.KneeL, 70f);
        Set(J.LegR, 12f); Set(J.KneeR, 38f);
        Set(J.Chest, 10f); Set(J.Head, Mathf.Lerp(12f, -12f, up)); Set(J.Scarf, -vertical * 10f);
    }

    // 0-0.3 reach and grab, 0.3-0.72 pull up with a knee over, 0.72-1 stand up.
    void ClimbPose(float k)
    {
        if (k < 0.3f)
        {
            Set(J.ArmL, -122f, 0, -16f); Set(J.ArmR, -122f, 0, 16f);
            Set(J.ElbowL, -8f); Set(J.ElbowR, -8f);
            Set(J.LegL, -10f); Set(J.KneeL, 35f); Set(J.LegR, 15f); Set(J.KneeR, 20f);
            Set(J.Chest, 4f); Set(J.Head, -14f);
        }
        else if (k < 0.72f)
        {
            float t = (k - 0.3f) / 0.42f;
            Set(J.ArmL, Mathf.Lerp(-122f, -45f, t), 0, -24f); Set(J.ArmR, Mathf.Lerp(-122f, -45f, t), 0, 24f);
            Set(J.ElbowL, -80f * Mathf.Sin(t * Mathf.PI * 0.85f)); Set(J.ElbowR, -80f * Mathf.Sin(t * Mathf.PI * 0.85f));
            Set(J.LegL, Mathf.Lerp(-20f, -105f, t)); Set(J.KneeL, Mathf.Lerp(40f, 115f, t));
            Set(J.LegR, 18f + Mathf.Sin(t * 14f) * 14f); Set(J.KneeR, 30f + Mathf.Sin(t * 14f) * 18f);
            Set(J.Chest, 28f * t); Set(J.Head, -20f * t);
        }
        else
        {
            float t = (k - 0.72f) / 0.28f;
            Set(J.ArmL, Mathf.Lerp(-55f, 0f, t), 0, -22f * (1 - t)); Set(J.ArmR, Mathf.Lerp(-55f, 0f, t), 0, 22f * (1 - t));
            Set(J.ElbowL, -20f); Set(J.ElbowR, -20f);
            Set(J.LegL, Mathf.Lerp(-90f, 0f, t)); Set(J.KneeL, Mathf.Lerp(100f, 5f, t));
            Set(J.LegR, Mathf.Lerp(-30f, 0f, t)); Set(J.KneeR, Mathf.Lerp(70f, 5f, t));
            Set(J.Chest, Mathf.Lerp(28f, 4f, t)); Set(J.Head, -8f * (1 - t));
        }
    }
}
