using UnityEngine;

/// Paints the two letterbox bars black every frame, behind every other piece of interface.
public class Bars : MonoBehaviour
{
    void OnGUI()
    {
        GUI.depth = 100;
        float h = Screen.height * 0.07f;
        GUI.color = Color.black;
        GUI.DrawTexture(new Rect(0, 0, Screen.width, h), Texture2D.whiteTexture);
        GUI.DrawTexture(new Rect(0, Screen.height - h, Screen.width, h), Texture2D.whiteTexture);
        GUI.color = Color.white;
    }
}
