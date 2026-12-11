using UnityEngine;

/// E picks up the nearest jar or throws the held one. Q puts it down quietly.
[RequireComponent(typeof(PlayerMotor))]
public class Carrier : MonoBehaviour
{
    [HideInInspector] public bool usePressed, dropPressed;
    PlayerMotor motor;
    Jar held;

    public bool Holding => held;

    void Awake() => motor = GetComponent<PlayerMotor>();

    void Start()
    {
        var body = GetComponent<CharacterController>();
        foreach (var jar in FindObjectsByType<Jar>(FindObjectsSortMode.None))
            Physics.IgnoreCollision(jar.GetComponent<Collider>(), body);
    }

    void Update()
    {
        if (!motor.scripted)
        {
            usePressed = Input.GetKeyDown(KeyCode.E);
            dropPressed = Input.GetKeyDown(KeyCode.Q);
        }
        if (usePressed && !motor.Climbing) { if (held) Throw(); else Pick(); }
        else if (dropPressed && held) Drop();
        usePressed = dropPressed = false;
        motor.carrying = held;
    }

    void Pick()
    {
        Jar best = null;
        float near = 0.9f;
        foreach (var jar in FindObjectsByType<Jar>(FindObjectsSortMode.None))
        {
            float d = Vector3.Distance(jar.transform.position, transform.position);
            if (jar.CanPick && d < near) { best = jar; near = d; }
        }
        if (!best) return;
        held = best;
        // The model faces +Z in its own space once PlayerMotor turns it.
        held.Hold(motor.model, new Vector3(0, 0.32f, 0.3f));
    }

    void Throw()
    {
        Vector3 aim = new Vector3(motor.Facing, 0, motor.move.y * 0.6f).normalized;
        held.Release(transform.position + Vector3.up * 0.75f + aim * 0.4f, aim * 5.5f + Vector3.up * 3.8f);
        held = null;
    }

    void Drop()
    {
        Vector3 at = transform.position + new Vector3(motor.Facing * 0.45f, 0, 0);
        if (Physics.Raycast(at + Vector3.up * 0.6f, Vector3.down, out RaycastHit hit, 2f)) at.y = hit.point.y;
        held.Release(at, Vector3.zero);
        held.transform.rotation = Quaternion.identity;
        held = null;
    }

    public void ForceDrop() { if (held) Drop(); }
}
