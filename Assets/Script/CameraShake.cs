using UnityEngine;
using Unity.Cinemachine;

public class CameraShake : MonoBehaviour
{
    public CinemachineImpulseSource impulseSource;

    void Start()
    {
    }

    public void Shake(float intensity, float duration)
    {
        if (impulseSource == null) return;

        impulseSource.ImpulseDefinition.ImpulseDuration = duration;
        impulseSource.GenerateImpulseWithForce(intensity);
    }

    public void Shake(ShakePreset preset)
    {
        if (preset == null)
        {
            Debug.LogWarning("ShakePreset is null");
            return;
        }
        Shake(preset.intensity, preset.duration);
    }
}

