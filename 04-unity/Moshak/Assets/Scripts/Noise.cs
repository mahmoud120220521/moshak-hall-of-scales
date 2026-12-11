using System;
using UnityEngine;

/// Everything audible goes through here. The monster (step 3) will listen to Heard.
public static class Noise
{
    /// position, radius in metres
    public static event Action<Vector3, float> Heard;

    public const float Sneak = 0.7f, Walk = 2.5f, Run = 5f, Jump = 2f, Land = 4f, Climb = 1.5f, PutDown = 1f, Break = 9f;

    public static void Emit(Vector3 position, float radius) => Heard?.Invoke(position, radius);
}
