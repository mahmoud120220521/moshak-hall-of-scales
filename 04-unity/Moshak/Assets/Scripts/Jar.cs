using System.Collections;
using UnityEngine;

/// A jar that can be carried and thrown. It breaks on a hard hit and comes back later.
public class Jar : MonoBehaviour
{
    public Material shardMaterial;
    Rigidbody body;
    Collider shape;
    Vector3 home;
    bool flying, broken;

    public bool CanPick => !flying && !broken;

    void Awake()
    {
        body = GetComponent<Rigidbody>();
        shape = GetComponent<Collider>();
        shape.isTrigger = true;           // a jar on the floor never blocks the hero
        home = transform.position;
    }

    public void Hold(Transform holder, Vector3 local)
    {
        shape.enabled = false;
        body.isKinematic = true;
        transform.SetParent(holder, false);
        transform.localPosition = local;
        transform.localRotation = Quaternion.identity;
        Sfx.Clink(0.4f);
    }

    public void Release(Vector3 position, Vector3 velocity)
    {
        transform.SetParent(null, true);
        transform.position = position;
        shape.enabled = true;
        if (velocity == Vector3.zero)
        {
            Sfx.Clink(0.25f);
            Noise.Emit(position, Noise.PutDown);
            return;
        }
        flying = true;
        shape.isTrigger = false;
        body.isKinematic = false;
        body.linearVelocity = velocity;
        body.angularVelocity = Random.insideUnitSphere * 6f;
        Sfx.Whoosh();
    }

    void OnCollisionEnter(Collision hit)
    {
        if (flying && !broken && hit.relativeVelocity.magnitude > 2f) StartCoroutine(Smash(hit.contacts[0].point));
    }

    void Update()
    {
        if (flying && !broken && transform.position.y < -5f) StartCoroutine(Smash(transform.position));
        if (flying && !broken && Spider.Instance && Spider.Instance.Contains(transform.position))
        {
            StartCoroutine(Smash(transform.position));
            Spider.Instance.Hit();
        }
    }

    IEnumerator Smash(Vector3 at)
    {
        broken = true;
        Sfx.Smash();
        Noise.Emit(at, Noise.Break);
        for (int i = 0; i < 12; i++)
        {
            var shard = GameObject.CreatePrimitive(PrimitiveType.Cube);
            shard.layer = 2;
            shard.transform.position = at + Random.insideUnitSphere * 0.15f + Vector3.up * 0.1f;
            shard.transform.rotation = Random.rotation;
            shard.transform.localScale = new Vector3(Random.Range(0.05f, 0.14f), 0.02f, Random.Range(0.05f, 0.12f));
            shard.GetComponent<Renderer>().sharedMaterial = shardMaterial;
            var player = FindFirstObjectByType<CharacterController>();
            if (player) Physics.IgnoreCollision(shard.GetComponent<Collider>(), player);
            shard.AddComponent<Rigidbody>().linearVelocity = Random.insideUnitSphere * 2.5f + Vector3.up * 1.5f;
            Destroy(shard, 5f);
        }
        foreach (var r in GetComponentsInChildren<Renderer>()) r.enabled = false;
        body.isKinematic = true;
        shape.enabled = false;

        yield return new WaitForSeconds(6f);
        transform.SetPositionAndRotation(home, Quaternion.identity);
        foreach (var r in GetComponentsInChildren<Renderer>()) r.enabled = true;
        shape.enabled = true;
        shape.isTrigger = true;
        flying = broken = false;
    }
}
