using System.Collections;
using UnityEngine;
using UnityEngine.Events;

public class DialogueEndTrigger : MonoBehaviour
{
    [SerializeField] private float delay = 0f;
    [SerializeField] private bool triggerOnce = true;
    [SerializeField] private bool lockPlayerUntilEnded = true;

    public UnityEvent onDialogueEnded;

    private bool hasTriggered;

    public bool IsWatching { get; private set; }
    public bool CanWatch => !IsWatching && !(triggerOnce && hasTriggered);

    public void BeginWatching()
    {
        IsWatching = true;
        if (lockPlayerUntilEnded) PlayerLock.Lock(this);
    }

    public void CancelWatching()
    {
        IsWatching = false;
        PlayerLock.Unlock(this);
    }

    public void HandleDialogueCompleted()
    {
        if (!IsWatching) return;

        IsWatching = false;
        hasTriggered = true;
        StartCoroutine(InvokeAfterDelay());
    }

    private IEnumerator InvokeAfterDelay()
    {
        if (delay <= 0f) yield return null;
        else yield return new WaitForSeconds(delay);

        onDialogueEnded?.Invoke();
        PlayerLock.Unlock(this);
    }

    private void OnDisable()
    {
        IsWatching = false;
        PlayerLock.UnlockAll(this);
    }
}