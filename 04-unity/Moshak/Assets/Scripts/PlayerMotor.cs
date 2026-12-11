using UnityEngine;

/// Walk, run, sneak, jump and climb ledges. Mostly left/right, with a little depth.
[RequireComponent(typeof(CharacterController))]
public class PlayerMotor : MonoBehaviour
{
    public float walkSpeed = 2.2f;
    public float runSpeed = 3.4f;
    public float tiptoeSpeed = 1.1f;
    public float jumpHeight = 0.9f;
    public float climbReach = 1.55f;   // highest ledge (above the feet) the hands can catch
    public float climbTime = 1.0f;
    public float gravity = -17f;
    public float minDepth = -1.6f, maxDepth = 1.6f;
    public Transform model;

    // Filled by the keyboard, or by AutoTest.
    [HideInInspector] public bool scripted;
    [HideInInspector] public bool autoplay;   // true while AutoTest drives
    [HideInInspector] public Vector2 move;
    [HideInInspector] public bool jumpPressed, tiptoe, run;

    CharacterController body;
    Vector3 velocity, spawn;
    float coyote, jumpBuffer;
    float climb = -1f;
    bool wasGrounded = true;
    float fallSpeed;
    [HideInInspector] public bool carrying;
    public int Facing { get; private set; } = 1;
    Vector3 climbFrom, climbTo;

    public bool Grounded => body.isGrounded;
    public bool Climbing => climb >= 0f;
    public int Climbs { get; private set; }
    public float ClimbProgress => Mathf.Clamp01(climb);
    public Vector3 Velocity => velocity;
    Vector3 hang;
    // How high the hands are above the feet when reaching up.
    const float HandHeight = 0.97f;

    void Awake()
    {
        body = GetComponent<CharacterController>();
        spawn = transform.position;
    }

    void Update()
    {
        if (!scripted)
        {
            move = new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical"));
            jumpPressed = Input.GetKeyDown(KeyCode.Space);
            tiptoe = Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.C);
            run = Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);
            if (Input.GetKeyDown(KeyCode.R)) Respawn();
        }

        float dt = Time.deltaTime;
        if (Climbing) { Climb(dt); return; }

        float top = tiptoe ? tiptoeSpeed : run ? runSpeed : walkSpeed;
        Vector2 m = Vector2.ClampMagnitude(move, 1f) * top;
        // A little weight: it takes a moment to start and to stop.
        velocity.x = Mathf.MoveTowards(velocity.x, m.x, 14f * dt);
        velocity.z = Mathf.MoveTowards(velocity.z, m.y, 14f * dt);

        // Small grace windows so jumping feels fair.
        coyote = body.isGrounded ? 0.12f : coyote - dt;
        jumpBuffer = jumpPressed ? 0.12f : jumpBuffer - dt;
        jumpPressed = false;
        if (body.isGrounded && velocity.y < 0) velocity.y = -2f;
        if (jumpBuffer > 0 && coyote > 0)
        {
            velocity.y = Mathf.Sqrt(-2f * gravity * jumpHeight);
            coyote = jumpBuffer = 0;
            Sfx.Step(0.5f);
            Noise.Emit(transform.position, Noise.Jump);
        }
        velocity.y += gravity * dt;
        if (Mathf.Abs(move.x) > 0.1f) Facing = move.x > 0 ? 1 : -1;
        if (!body.isGrounded) fallSpeed = Mathf.Max(fallSpeed, -velocity.y);
        body.Move(velocity * dt);
        if (body.isGrounded && !wasGrounded && fallSpeed > 3f)
        {
            Sfx.Thud(Mathf.Clamp01(fallSpeed / 9f));
            Noise.Emit(transform.position, tiptoe ? Noise.Walk : Noise.Land);
        }
        if (body.isGrounded) fallSpeed = 0;
        wasGrounded = body.isGrounded;
        if (!carrying && !body.isGrounded && velocity.y < 3f && TryClimb()) return;

        Vector3 p = transform.position;
        float z = Mathf.Clamp(p.z, minDepth, maxDepth);
        if (z != p.z) body.Move(new Vector3(0, 0, z - p.z));
        if (p.y < -6f) Respawn();
        // Past the gap, a catch no longer sends you all the way back.
        if (body.isGrounded && p.x > 9.2f && spawn.x < 9f) spawn = new Vector3(9.2f, 0.05f, -1.2f);

        Face(dt);
    }

    // In the air, pushing against a ledge within reach: grab it and pull up.
    bool TryClimb()
    {
        if (move.sqrMagnitude < 0.1f) return false;
        Vector3 dir = Mathf.Abs(move.x) >= Mathf.Abs(move.y)
            ? new Vector3(Mathf.Sign(move.x), 0, 0) : new Vector3(0, 0, Mathf.Sign(move.y));
        Vector3 feet = transform.position;
        if (!Physics.Raycast(feet + Vector3.up * 0.25f, dir, out RaycastHit wall, body.radius + 0.2f)) return false;
        Vector3 above = wall.point + dir * 0.12f;
        above.y = feet.y + climbReach;
        if (!Physics.Raycast(above, Vector3.down, out RaycastHit ledge, climbReach - 0.2f)) return false;
        Vector3 to = ledge.point + dir * body.radius + Vector3.up * 0.05f;
        if (to.z < minDepth || to.z > maxDepth) return false;
        if (Physics.CheckCapsule(to + Vector3.up * 0.3f, to + Vector3.up * 0.8f, body.radius * 0.9f)) return false;
        climbFrom = feet;
        climbTo = to;
        // Hang just in front of the wall with the hands on the edge.
        hang = new Vector3(wall.point.x, ledge.point.y - HandHeight, wall.point.z) - dir * (body.radius + 0.14f);   // arms stretched forward onto the edge
        // Drop to arm's length under the edge, but never below the ground.
        if (Physics.Raycast(feet + Vector3.up * 0.1f, Vector3.down, out RaycastHit ground, 3f))
            hang.y = Mathf.Max(hang.y, ground.point.y);
        climb = 0f;
        Climbs++;
        Sfx.Thud(0.25f);
        Noise.Emit(feet, Noise.Climb);
        wasGrounded = true;
        fallSpeed = 0;
        velocity = Vector3.zero;
        body.enabled = false;
        model.localRotation = Quaternion.LookRotation(dir);
        return true;
    }

    void Climb(float dt)
    {
        climb += dt / climbTime;
        float k = Mathf.Clamp01(climb);
        Vector3 p;
        if (k < 0.3f) p = Vector3.Lerp(climbFrom, hang, Mathf.SmoothStep(0, 1, k / 0.3f));
        else if (k < 0.72f)
        {
            p = hang;
            p.y = Mathf.Lerp(hang.y, climbTo.y - 0.18f, Mathf.SmoothStep(0, 1, (k - 0.3f) / 0.42f));
        }
        else
        {
            float t = (k - 0.72f) / 0.28f;
            p = Vector3.Lerp(hang, climbTo, Mathf.SmoothStep(0, 1, t));
            p.y = Mathf.Lerp(climbTo.y - 0.18f, climbTo.y, Mathf.SmoothStep(0, 1, t * 2f));
        }
        transform.position = p;
        if (k >= 1f)
        {
            climb = -1f;
            velocity = Vector3.zero;
            body.enabled = true;
        }
    }

    void Face(float dt)
    {
        if (!model) return;
        Vector3 flat = new Vector3(velocity.x, 0, velocity.z);
        // Standing still he turns three quarters toward us, so face and arms stay visible.
        Vector3 idle = carrying ? Vector3.right * Facing : new Vector3(0.55f * Facing, 0, -1f);
        Quaternion look = Quaternion.LookRotation(flat.magnitude > 0.15f ? flat.normalized : idle.normalized);
        model.localRotation = Quaternion.Slerp(model.localRotation, look, 1f - Mathf.Exp(-9f * dt));
    }

    public Vector3 Spawn { get => spawn; set => spawn = value; }

    public void Respawn()
    {
        if (TryGetComponent(out Carrier carrier)) carrier.ForceDrop();
        wasGrounded = true;
        fallSpeed = 0;
        body.enabled = false;
        transform.position = spawn;
        velocity = Vector3.zero;
        climb = -1f;
        body.enabled = true;
    }
}
