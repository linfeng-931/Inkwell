using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class DialoguePresenter : MonoBehaviour
{
    [SerializeField] private DialogueView largeView;
    [SerializeField] private WorldDialogueView mediumView;

    [Header("Choice Views")]
    [SerializeField] private ChoiceView inlineChoiceView;
    [SerializeField] private ChoiceView menuChoiceView;
    [SerializeField] private ChoiceView mediumChoiceView;
    [SerializeField] private WorldDialogueView menuWorldView;

    [Header("Game Object Visual")]
    [SerializeField] private GamePlayHUD gamePlayHUD; // Player UI
    [SerializeField] private PlayerEnergy playerEnergy;
    [SerializeField] private PlayerHealth playerHealth;

    private IDialogueView currentView;
    private DialogueType currentType;
    private Transform currentTarget;
    private bool choicePending;
    private Coroutine choiceRoutine;

    void Start()
    {
        largeView.OnExit();
        mediumView.Close();
        HideChoices();
    }

    private void OnEnable()
    {
        GameEvent.OnDialogueOpened += HandleDialogueOpened;
        GameEvent.OnDialogueLineUpdated += HandleLineUpdated;
        GameEvent.OnDialogueClosed += HandleDialogueClosed;
        GameEvent.OnDialogueNextPressed += HandleNextPressed;
        GameEvent.OnChoicesRequested += HandleChoicesRequested;
    }

    private void OnDisable()
    {
        GameEvent.OnDialogueOpened -= HandleDialogueOpened;
        GameEvent.OnDialogueLineUpdated -= HandleLineUpdated;
        GameEvent.OnDialogueClosed -= HandleDialogueClosed;
        GameEvent.OnDialogueNextPressed -= HandleNextPressed;
        GameEvent.OnChoicesRequested -= HandleChoicesRequested;
    }

    private void HandleDialogueOpened(DialogueType type, Transform target)
    {
        CloseMenuView();
        if (currentView != null) HandleDialogueClosed();

        currentType = type;
        currentTarget = target;

        if (type == DialogueType.Large)
        {
            currentView = largeView;
            HidePlayerUI();
            UIManager.Instance.OpenPanel(largeView);
        }
        else if (type == DialogueType.Medium)
        {
            currentView = mediumView;
            mediumView.Open(target);
        }
        else if (type == DialogueType.Menu && menuWorldView != null)
        {
            menuWorldView.Open(target);
        }
    }

    private void HandleLineUpdated(string text)
    {
        currentView?.UpdateDialogueText(text);
    }

    private void HandleChoicesRequested(string prompt, List<DialogueChoice> choices, bool isMenu)
    {
        choicePending = true;
        choiceRoutine = StartCoroutine(ShowChoices(prompt, choices, isMenu));
    }

    private IEnumerator ShowChoices(string prompt, List<DialogueChoice> choices, bool isMenu)
    {
        if (!isMenu)
            yield return new WaitUntil(() => currentView == null || !currentView.IsTyping);

        var view = isMenu ? menuChoiceView
            : currentType == DialogueType.Medium ? mediumChoiceView
            : inlineChoiceView;
        view.SetFollowTarget(currentTarget);
        view.Show(prompt, choices, OnChoiceSelected);
    }

    private void OnChoiceSelected(DialogueChoice choice)
    {
        choicePending = false;
        DialogueManager.Instance.SelectChoice(choice);
    }

    private void HandleNextPressed()
    {
        if (currentView == null) return;
        if (Time.time - currentView.StartTypingTime < 0.15f) return;

        if (currentView.IsTyping)
        {
            currentView.CompleteText();
        }
        else if (!choicePending)
        {
            DialogueManager.Instance.NextLine();
        }
    }

    private void HandleDialogueClosed()
    {
        HideChoices();
        CloseMenuView();

        if (currentType == DialogueType.Large)
        {
            UIManager.Instance.CloseTopPanel();
            ShowPlayerUI();
        }
        else if (currentType == DialogueType.Medium)
        {
            mediumView.Close();
        }

        currentView = null;
    }

    private void CloseMenuView()
    {
        if (menuWorldView != null) menuWorldView.Close();
    }

    private void HideChoices()
    {
        if (choiceRoutine != null)
        {
            StopCoroutine(choiceRoutine);
            choiceRoutine = null;
        }
        choicePending = false;
        inlineChoiceView.Hide();
        menuChoiceView.Hide();
        mediumChoiceView.Hide();
    }

    private void HidePlayerUI()
    {
        gamePlayHUD.enabled = false;
        playerEnergy.enabled = false;
        playerHealth.enabled = false;
        gamePlayHUD.gameObject.SetActive(false);
    }

    private void ShowPlayerUI()
    {
        // Show Player UI
        gamePlayHUD.gameObject.SetActive(true);
        gamePlayHUD.enabled = true;
        playerEnergy.enabled = true;
        playerHealth.enabled = true;
    }
}