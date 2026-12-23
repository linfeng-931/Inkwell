using System.Collections.Generic;

[System.Serializable]
public class DialogueAction
{
    public string type; // ex. "play_sound"
    public string key; // target ID
    public string value; // value or status
}

[System.Serializable]
public class DialogueChoice
{
    public string text;
    public string style; // style key (dialogue choice, only choice)
    public string condition; // show condition
    public bool showLocked;
    public string lockedText;
    [System.NonSerialized] public bool locked;
    public string nextId; // the dialogue id after choice
    public List<DialogueAction> actions;
}

[System.Serializable]
public class DialogueData
{
    public string id;
    public List<string> texts;
    public string playCondition;
    public List<DialogueAction> actions;

    public string choiceMode;
    public string prompt; // choice text
    public List<DialogueChoice> choices;
}

public class DialogueDatabase
{
    public List<DialogueData> dialogues;
}
