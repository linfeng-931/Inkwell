using System.Collections.Generic;
using Newtonsoft.Json;
using UnityEngine;
using System.Collections;

public enum DialogueType
{
    Large,
    Medium,
    Small,
    Menu
}

public class DialogueManager : MonoBehaviour
{
    public static DialogueManager Instance;

    [SerializeField] private WorldDialogueView smallDialogueView;

    // save all loading dialogue
    private Dictionary<string, DialogueData> dialogueDictionary = new Dictionary<string, DialogueData>();
    private HashSet<string> loadedFiles = new HashSet<string>();

    private int currentLineIndex = 0;
    private DialogueData currentPlayingDialogue;
    private bool isFromTimeline = false;
    private bool awaitingChoice = false;
    private DialogueType requestedType;
    private DialogueType currentType;
    private Transform currentTarget;

    private Coroutine delayCoroutine;
    private System.Action onDialogueCompleted;

    void Awake()
    {
        Instance = this;
    }

    public bool TryPlayDialogue(string targetId, DialogueType type = DialogueType.Large, Transform followTarget = null,
        bool fromTimeline = false, float delay = 0f, System.Action onCompleted = null)
    {
        if (!TryGetDialogue(targetId, out DialogueData data) || !CheckCondition(data.playCondition)) return false;
        if (type == DialogueType.Small && smallDialogueView == null) return false;

        if (type != DialogueType.Small)
        {
            isFromTimeline = fromTimeline;
            onDialogueCompleted = onCompleted;
        }

        ExecuteDialogue(data, type, followTarget, delay, onCompleted);
        return true;
    }

    private bool TryGetDialogue(string targetId, out DialogueData data)
    {
        data = null;
        string fileName = targetId.Split('_')[0];

        if (!loadedFiles.Contains(fileName) && !LoadDialogueFile(fileName)) return false;

        return dialogueDictionary.TryGetValue(targetId, out data);
    }

    private bool LoadDialogueFile(string fileName)
    {
        string path = $"Dialogues/{fileName}";
        TextAsset jsonFile = Resources.Load<TextAsset>(path);

        DialogueDatabase db = JsonConvert.DeserializeObject<DialogueDatabase>(jsonFile.text);

        foreach (var data in db.dialogues)
        {
            if (!dialogueDictionary.ContainsKey(data.id))
            {
                dialogueDictionary.Add(data.id, data);
            }
        }

        loadedFiles.Add(fileName);
        Resources.UnloadAsset(jsonFile);
        return true;
    }

    /// <summary>
    /// can play the dialogue?
    /// </summary>
    /// <param name="condition"></param>
    /// <returns></returns>
    private bool CheckCondition(string condition)
    {
        if (string.IsNullOrEmpty(condition)) return true;
        if (condition[0] == '!') return !CheckCondition(condition.Substring(1));

        var flags = SaveManager.Instance.CurrentSave.flags;
        if (flags.TryGetValue(condition, out bool isTrue))
        {
            return isTrue;
        }
        return false;
    }

    /// <summary>
    /// start to play dialogue
    /// </summary>
    /// <param name="data"></param>
    private void ExecuteDialogue(DialogueData data, DialogueType type, Transform followTarget, float delay, System.Action onCompleted)
    {
        if (delayCoroutine != null)
        {
            StopCoroutine(delayCoroutine);
            delayCoroutine = null;
        }

        if (type == DialogueType.Small)
        {
            System.Action done = () =>
            {
                ExecuteDialogueActions(data);
                onCompleted?.Invoke();
            };

            if (delay > 0f) delayCoroutine = StartCoroutine(PlaySmallDelayed(data, followTarget, delay, done));
            else smallDialogueView.PlaySmallDialogue(followTarget, data.texts, () => done());
            return;
        }

        if (smallDialogueView != null) smallDialogueView.Close();

        if (!isFromTimeline)
        {
            GameEvent.OnCutsceneStateChanged.Invoke(true);
            GameEvent.OnInteractStateChanged.Invoke(true);
        }

        if (delay > 0f) delayCoroutine = StartCoroutine(ShowDialogueDelayed(data, type, followTarget, delay));
        else OpenDialogueUI(data, type, followTarget);
    }

    private IEnumerator ShowDialogueDelayed(DialogueData data, DialogueType type, Transform followTarget, float delay)
    {
        yield return new WaitForSeconds(delay);
        delayCoroutine = null;
        OpenDialogueUI(data, type, followTarget);
    }

    private IEnumerator PlaySmallDelayed(DialogueData data, Transform followTarget, float delay, System.Action done)
    {
        yield return new WaitForSeconds(delay);
        delayCoroutine = null;
        smallDialogueView.PlaySmallDialogue(followTarget, data.texts, () => done());
    }

    private void OpenDialogueUI(DialogueData data, DialogueType type, Transform followTarget)
    {
        requestedType = type;
        currentTarget = followTarget;
        currentType = data.choiceMode == "menu" ? DialogueType.Menu : type;

        GameEvent.OnDialogueOpened?.Invoke(currentType, followTarget);
        StartDialogueContent(data);
    }

    private void StartDialogueContent(DialogueData data)
    {
        currentPlayingDialogue = data;
        currentLineIndex = 0;
        awaitingChoice = false;

        if (data.choiceMode == "menu") RequestChoices();
        else ShowCurrentLine();
    }

    private void ShowCurrentLine()
    {
        string currentText = currentPlayingDialogue.texts[currentLineIndex];

        //text ui
        GameEvent.OnDialogueLineUpdated.Invoke(currentText);

        if (currentLineIndex == currentPlayingDialogue.texts.Count - 1) RequestChoices();
    }

    private void RequestChoices()
    {
        var choices = currentPlayingDialogue.choices?.FindAll(c =>
        {
            c.locked = !CheckCondition(c.condition);
            return !c.locked || c.showLocked;
        });
        if (choices == null || choices.Count == 0) return;

        awaitingChoice = true;
        GameEvent.OnChoicesRequested?.Invoke(currentPlayingDialogue.prompt, choices, currentPlayingDialogue.choiceMode == "menu");
    }

    public void SelectChoice(DialogueChoice choice)
    {
        if (!awaitingChoice) return;
        awaitingChoice = false;

        if (string.IsNullOrEmpty(choice.nextId) || !TryGetDialogue(choice.nextId, out DialogueData next))
        {
            CompleteDialogue();
            ExecuteActions(choice.actions);
            return;
        }

        ExecuteActions(currentPlayingDialogue.actions);
        ExecuteActions(choice.actions);

        DialogueType nextType = next.choiceMode == "menu" ? DialogueType.Menu : requestedType;
        if (nextType != currentType) OpenDialogueUI(next, requestedType, currentTarget);
        else StartDialogueContent(next);
    }

    public void NextLine()
    {
        if (currentPlayingDialogue == null || awaitingChoice) return;

        currentLineIndex++;
        if (currentLineIndex < currentPlayingDialogue.texts.Count)
        {
            ShowCurrentLine();
        }
        else
        {
            CompleteDialogue();
        }
    }

    public void CompleteDialogue()
    {
        if (currentPlayingDialogue == null) return;

        var finished = currentPlayingDialogue;
        var callback = onDialogueCompleted;

        currentPlayingDialogue = null;
        onDialogueCompleted = null;
        currentLineIndex = 0;
        awaitingChoice = false;

        GameEvent.OnDialogueClosed.Invoke();

        if (!isFromTimeline)
        {
            GameEvent.OnCutsceneStateChanged.Invoke(false);
            GameEvent.OnInteractStateChanged.Invoke(false);
        }

        ExecuteDialogueActions(finished);
        callback?.Invoke();
    }

    private void ExecuteDialogueActions(DialogueData data)
    {
        ExecuteActions(data.actions);
    }

    private void ExecuteActions(List<DialogueAction> actions)
    {
        if (actions == null) return;

        foreach (var action in actions)
        {
            ProcessAction(action);
        }
    }

    private void ProcessAction(DialogueAction action)
    {
        switch (action.type)
        {
            case "set_flag": // don't repeat the dialogue
                SaveManager.Instance.CurrentSave.flags[action.key] = action.value != "false";
                GameEvent.OnFlagUpdated?.Invoke(action.key);
                break;
            case "invoke_event":
                DialogueEventReceiver.Raise(action.key, action.value);
                break;
            case "give_item":
                break;
            case "play_sound":
                break;
            case "play_timeline":
                break;
            case "auto_save":
                SaveManager.Instance.SaveGame();
                break;
            default:
                break;
        }
    }

    public void ClearDialogueMemory()
    {
        dialogueDictionary.Clear();
        loadedFiles.Clear();
    }

    public void CloseSmallDialogue(Transform target = null)
    {
        if (smallDialogueView == null) return;

        if (target == null || smallDialogueView.CurrentTarget == target)
        {
            smallDialogueView.Close();
        }
    }
}