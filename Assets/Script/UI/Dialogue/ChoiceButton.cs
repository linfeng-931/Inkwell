using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class ChoiceButton : MonoBehaviour
{
    [Serializable]
    private struct StyleEntry
    {
        public string key;
        public GameObject decoration;
    }

    [SerializeField] private Button button;
    [SerializeField] private TMP_Text label;
    [SerializeField] private StyleEntry[] styles; // inline stay empty

    public Button Button => button;

    private void Reset()
    {
        button = GetComponent<Button>();
        label = GetComponentInChildren<TMP_Text>();
    }

    public void Show(DialogueChoice choice, Action<DialogueChoice> onClick)
    {
        label.text = choice.locked && !string.IsNullOrEmpty(choice.lockedText) ? choice.lockedText : choice.text;
        button.interactable = !choice.locked;

        foreach (var style in styles)
        {
            if (style.decoration != null) style.decoration.SetActive(style.key == choice.style);
        }

        button.onClick.RemoveAllListeners();
        button.onClick.AddListener(() => onClick(choice));
        gameObject.SetActive(true);
    }

    public void Hide() => gameObject.SetActive(false);
}