using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

public class DialogueEventReceiver : MonoBehaviour
{
    private static readonly List<DialogueEventReceiver> receivers = new List<DialogueEventReceiver>();

    [SerializeField] private string eventId;
    [SerializeField] private UnityEvent<string> onRaised;

    private void OnEnable() => receivers.Add(this);
    private void OnDisable() => receivers.Remove(this);

    public static void Raise(string id, string value)
    {
        bool found = false;
        
        foreach (var receiver in receivers.ToArray())
        {
            if (receiver == null || receiver.eventId != id) continue;
            found = true;
            receiver.onRaised?.Invoke(value);
        }

        if (!found) Debug.LogWarning($"[Dialogue] 找不到事件接收者: {id}");
    }
}
