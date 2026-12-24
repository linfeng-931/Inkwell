using UnityEngine;

public class DialogueTrigger : MonoBehaviour
{
    public string targetDialogueId;
    public DialogueType dialogueType = DialogueType.Large;
    public Transform followTarget;
    public float delaySeconds = 0f;
    [SerializeField] private DialogueEndTrigger endWatcher;

    private void Awake()
    {
        if (endWatcher == null) endWatcher = GetComponent<DialogueEndTrigger>();
    }

    public void StartDialogue()
    {
        if (endWatcher != null) endWatcher.Watch();
        DialogueManager.Instance.TryPlayDialogue(
            targetDialogueId,
            dialogueType,
            followTarget != null ? followTarget : transform,
            delay: delaySeconds);
    }
}