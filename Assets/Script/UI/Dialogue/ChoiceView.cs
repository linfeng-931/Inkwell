using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;

public class ChoiceView : MonoBehaviour
{
    [SerializeField] private GameObject root;
    [SerializeField] private GameObject promptRoot;
    [SerializeField] private TMP_Text promptText;
    [SerializeField] private ChoiceButton[] buttons; // 5
    [SerializeField] private float inputDelay = 0.15f;

    private Action<DialogueChoice> onSelected;
    private float openedTime;

    public void Show(string prompt, IReadOnlyList<DialogueChoice> choices, Action<DialogueChoice> callback)
    {
        onSelected = callback;
        openedTime = Time.unscaledTime;

        bool hasPrompt = !string.IsNullOrEmpty(prompt);
        promptRoot.SetActive(hasPrompt);
        if (hasPrompt) promptText.text = prompt;

        for (int i = 0; i < buttons.Length; i++)
        {
            if (i < choices.Count) buttons[i].Show(choices[i], Select);
            else buttons[i].Hide();
        }

        root.SetActive(true);

        // keyboard / controller select
        if (EventSystem.current != null && choices.Count > 0)
            EventSystem.current.SetSelectedGameObject(buttons[0].Button.gameObject);
    }

    public void Hide()
    {
        onSelected = null;
        root.SetActive(false);
    }

    private void Select(DialogueChoice choice)
    {
        // dialogue next line delay
        if (Time.unscaledTime - openedTime < inputDelay) return;

        var callback = onSelected;
        if (callback == null) return;
        Hide();
        callback(choice);
    }
}