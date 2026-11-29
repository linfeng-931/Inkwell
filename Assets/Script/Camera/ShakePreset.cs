using UnityEngine;

[CreateAssetMenu(fileName = "New Shake Preset", menuName = "Camera/Shake Preset")]
public class ShakePreset : ScriptableObject
{
    // Shake intensity & duration
    public float intensity = 0.1f;
    public float duration = 0.2f;
}
