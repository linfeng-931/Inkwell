using UnityEngine;
using UnityEngine.Events;

[RequireComponent(typeof(Collider))]
public class PlayerTriggerZone : MonoBehaviour
{
    public UnityEvent onPlayerEnter;

    public bool triggerOnlyOnce = true;
    private bool hasTriggered = false;

    private void OnTriggerEnter(Collider other)
    {
        if (hasTriggered) return;

        if (other.CompareTag("Player"))
        {
            onPlayerEnter?.Invoke();

            if (triggerOnlyOnce)
            {
                hasTriggered = true;
            }
        }
    }
}