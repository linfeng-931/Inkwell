using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;

[DefaultExecutionOrder(1000)]
public class ChoiceView : MonoBehaviour
{
    [SerializeField] private GameObject root;
    [SerializeField] private GameObject promptRoot;
    [SerializeField] private TMP_Text promptText;
    [SerializeField] private ChoiceButton[] buttons; // 5
    [SerializeField] private float inputDelay = 0.15f;

    [Header("Follow Target (Choice)")]
    [SerializeField] private bool followWorldTarget;
    [SerializeField] private Vector3 worldOffset = new Vector3(0, 2f, 0);
    [SerializeField] private float referenceDistance = 5f;
    [SerializeField] private float minScale = 0.55f;
    [SerializeField] private float maxScale = 0.85f;

    private Transform followTarget;
    private RectTransform rootRect;
    private Camera mainCam;
    private bool isShown;

    private Action<DialogueChoice> onSelected;
    private float openedTime;

    public void SetFollowTarget(Transform target) => followTarget = target;

    private void LateUpdate()
    {
        if (!isShown || !followWorldTarget || followTarget == null) return;
        if (mainCam == null) mainCam = Camera.main;
        if (rootRect == null) rootRect = root.GetComponent<RectTransform>();

        Vector3 worldPos = followTarget.position + worldOffset;
        Vector3 screenPos = mainCam.WorldToScreenPoint(worldPos);

        bool inFront = screenPos.z > 0f;
        if (root.activeSelf != inFront) root.SetActive(inFront);
        if (!inFront) return;

        rootRect.position = screenPos;
        float distance = Vector3.Distance(mainCam.transform.position, worldPos);
        rootRect.localScale = Vector3.one * Mathf.Clamp(referenceDistance / Mathf.Max(distance, 0.01f), minScale, maxScale);
    }

    public void Show(string prompt, IReadOnlyList<DialogueChoice> choices, Action<DialogueChoice> callback)
    {
        isShown = true;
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
        if (EventSystem.current != null)
        {
            for (int i = 0; i < choices.Count; i++)
            {
                if (choices[i].locked) continue;
                EventSystem.current.SetSelectedGameObject(buttons[i].Button.gameObject);
                break;
            }
        }
    }

    public void Hide()
    {
        isShown = false;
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