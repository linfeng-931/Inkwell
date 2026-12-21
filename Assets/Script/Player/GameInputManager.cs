using System;
using UnityEngine;
using UnityEngine.InputSystem;
using System.Collections;

public enum PlayerActionType
{
    Jump,
    Dash,
    Attack,
    Interact,
    Hook,
    Shoot
}

public enum UIActionType
{
    Cancel, 
    ToggleNote, 
    DialogueNext,
    Stamp
}

[DefaultExecutionOrder(-100)]
public class GameInputManager : MonoBehaviour
{
    public static GameInputManager Instance {get; private set;}

    [Header("Input Asset")]
    public InputActionAsset inputAsset; 
    private InputActionMap playerMap;
    private InputActionMap uiMap;
    private InputActionMap globalMap;

    [Header("Input Actions (Player)")]
    public InputActionReference moveAction;
    public InputActionReference walkAction;
    public InputActionReference jumpAction;
    public InputActionReference dashAction;
    public InputActionReference attackAction;
    public InputActionReference interactAction;
    public InputActionReference hookAction;
    public InputActionReference shootAction;

    [Header("Input Actions (UI)")]
    public InputActionReference cancelAction;
    public InputActionReference toggleNoteAction;
    public InputActionReference dialogueAction;
    public InputActionReference pointAction;
    public InputActionReference cursorMoveAction;
    public InputActionReference stampAction;

    public Vector2 CursorMoveInput => cursorMoveAction?.action?.ReadValue<Vector2>() ?? Vector2.zero;
    public event Action<Vector2> PointMoved;

    // Continuous states
    public Vector2 MoveInput => moveAction?.action?.ReadValue<Vector2>() ?? Vector2.zero;
    public float MoveInputX => MoveInput.x;

    public bool IsMoveInputFromGamepad
    {
        get
        {
            if (moveAction?.action?.activeControl == null) return false;
            return moveAction.action.activeControl.device is Gamepad;
        }
    }

    public bool IsWalking => walkAction.action.IsPressed();
    public bool IsJumpHeld => jumpAction.action.IsPressed();

    private const string REBINDS_KEY = "PlayerInputRebinds";
    private InputActionRebindingExtensions.RebindingOperation currentRebindOperation;

    // the key can't be binding
    private static readonly System.Collections.Generic.HashSet<string> ForbiddenPaths =
    new System.Collections.Generic.HashSet<string>(StringComparer.OrdinalIgnoreCase)
    {
        "<Keyboard>/escape",
        "<Keyboard>/tab",
        "<Keyboard>/leftMeta",
        "<Keyboard>/rightMeta", 
        "<Keyboard>/contextMenu",
        "<Keyboard>/printScreen",
        "<Keyboard>/scrollLock",
        "<Keyboard>/pause",
        "<Keyboard>/capsLock",
        "<Keyboard>/numLock"
    };

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
        }
        else
        {
            Destroy(gameObject);
            return;
        }

        playerMap = inputAsset.FindActionMap("Player");
        uiMap = inputAsset.FindActionMap("UI");
        globalMap = inputAsset.FindActionMap("Global");

        LoadBinding();

        globalMap.Enable();

        EnablePlayerInput();
    }

    private void OnEnable()
    {
        // Player
        jumpAction.action.performed += OnJump;
        dashAction.action.performed += OnDash;
        attackAction.action.performed += OnAttack;
        interactAction.action.performed += OnInteract;
        hookAction.action.performed += OnHook;
        shootAction.action.performed += OnShoot;

        // UI
        cancelAction.action.performed += OnCancel;
        toggleNoteAction.action.performed += OnToggleNote;
        dialogueAction.action.performed += OnDialogue;
        pointAction.action.performed += OnPoint;
        stampAction.action.performed += OnStamp;
    }

    private void OnDisable()
    {
        // Player
        jumpAction.action.performed -= OnJump;
        dashAction.action.performed -= OnDash;
        attackAction.action.performed -= OnAttack;
        interactAction.action.performed -= OnInteract;
        hookAction.action.performed -= OnHook;
        shootAction.action.performed -= OnShoot;

        // UI
        cancelAction.action.performed -= OnCancel;
        toggleNoteAction.action.performed -= OnToggleNote;
        dialogueAction.action.performed -= OnDialogue;
        pointAction.action.performed -= OnPoint;
        stampAction.action.performed -= OnStamp;
    }

    // Player event
    private void OnJump(InputAction.CallbackContext ctx) => GameEvent.OnActionTriggered?.Invoke(PlayerActionType.Jump);
    private void OnDash(InputAction.CallbackContext ctx) => GameEvent.OnActionTriggered?.Invoke(PlayerActionType.Dash);
    private void OnAttack(InputAction.CallbackContext ctx) => GameEvent.OnActionTriggered?.Invoke(PlayerActionType.Attack);
    private void OnInteract(InputAction.CallbackContext ctx) => GameEvent.OnActionTriggered?.Invoke(PlayerActionType.Interact);
    private void OnHook(InputAction.CallbackContext ctx) => GameEvent.OnActionTriggered?.Invoke(PlayerActionType.Hook);
    private void OnShoot(InputAction.CallbackContext ctx) => GameEvent.OnActionTriggered?.Invoke(PlayerActionType.Shoot);

    // UI event
    private void OnCancel(InputAction.CallbackContext ctx) => GameEvent.OnUIActionTriggered?.Invoke(UIActionType.Cancel);
    private void OnToggleNote(InputAction.CallbackContext ctx) => GameEvent.OnUIActionTriggered?.Invoke(UIActionType.ToggleNote);
    private void OnDialogue(InputAction.CallbackContext ctx) => GameEvent.OnUIActionTriggered?.Invoke(UIActionType.DialogueNext);
    private void OnPoint(InputAction.CallbackContext ctx) => PointMoved?.Invoke(ctx.ReadValue<Vector2>());
    private void OnStamp(InputAction.CallbackContext ctx) => GameEvent.OnUIActionTriggered?.Invoke(UIActionType.Stamp);

    private Coroutine switchMapCoroutine;

    public void EnableUIInput() => SwitchMapNextFrame(uiMap, playerMap);
    public void EnablePlayerInput() => SwitchMapNextFrame(playerMap, uiMap);

    private void SwitchMapNextFrame(InputActionMap mapToEnable, InputActionMap mapToDisable)
    {
        if (switchMapCoroutine != null) StopCoroutine(switchMapCoroutine);
        switchMapCoroutine = StartCoroutine(SwitchMapRoutine(mapToEnable, mapToDisable));
    }

    private IEnumerator SwitchMapRoutine(InputActionMap mapToEnable, InputActionMap mapToDisable)
    {
        mapToDisable.Disable();
        yield return null;
        mapToEnable.Enable();
        switchMapCoroutine = null;
    }

    #region Get, Save, Reset Key Binding
    public void SaveBinding()
    {
        string rebinds = inputAsset.SaveBindingOverridesAsJson();
        PlayerPrefs.SetString(REBINDS_KEY, rebinds);
        PlayerPrefs.Save();
    }

    public void LoadBinding()
    {
        if (PlayerPrefs.HasKey(REBINDS_KEY))
        {
            string rebinds = PlayerPrefs.GetString(REBINDS_KEY, string.Empty);
            if (!string.IsNullOrEmpty(rebinds))
            {
                inputAsset.LoadBindingOverridesFromJson(rebinds);
            }
        }
    }

    public void ResetAllBindings()
    {
        inputAsset.RemoveAllBindingOverrides();
        PlayerPrefs.DeleteKey(REBINDS_KEY);
        PlayerPrefs.Save();
    }

    public string GetBindingPath(InputActionReference actionRef, int bindingIndex)
    {
        if (actionRef?.action == null || bindingIndex < 0 || bindingIndex >= actionRef.action.bindings.Count)
            return string.Empty;

        return actionRef.action.bindings[bindingIndex].effectivePath;
    }
    #endregion

    #region Customize, Check Key Binding
    public void StartRebind(
        InputActionReference actionRef,
        int bindingIndex,
        Action onComplete,
        Action onCancel = null,
        Action onDuplicate = null,
        Action onInvalid = null,
        Func<string, bool> isPathAllowed = null
    )
    {
        InputAction action = actionRef.action;
        if (action == null || bindingIndex < 0 || bindingIndex >= action.bindings.Count)
            return;

        // has current action => cancel
        currentRebindOperation?.Cancel();

        // record current key
        string previousOverridePath = action.bindings[bindingIndex].overridePath;

        // stop listening key action (global)
        bool wasEnabled = action.enabled;
        action.Disable();

        currentRebindOperation = action.PerformInteractiveRebinding(bindingIndex)
            // exclude some mouse action
            .WithControlsExcluding("<Mouse>/position")
            .WithControlsExcluding("<Mouse>/delta")
            .WithControlsExcluding("<Mouse>/scroll")
            // cancel action
            .WithCancelingThrough("<Keyboard>/escape")
            .OnComplete(operation =>
            {
                operation.Dispose();
                currentRebindOperation = null;

                string newPath = action.bindings[bindingIndex].effectivePath;

                // check key avalible
                bool isForbidden = ForbiddenPaths.Contains(newPath);
                bool isAllowedByDb = isPathAllowed == null || isPathAllowed(newPath);

                if (isForbidden || !isAllowedByDb)
                {
                    RestoreBinding(action, bindingIndex, previousOverridePath);
                    if (wasEnabled) action.Enable();
                    onInvalid?.Invoke();
                    return;
                }

                // check key repeat
                if (CheckDuplicateBindings(action, bindingIndex))
                {
                    RestoreBinding(action, bindingIndex, previousOverridePath);
                    if (wasEnabled) action.Enable();
                    onDuplicate?.Invoke();
                    return;
                }

                // save
                SaveBinding();
                if (wasEnabled) action.Enable();
                onComplete?.Invoke();
            })
            .OnCancel(operation =>
            {
                operation.Dispose();
                currentRebindOperation = null;

                if (wasEnabled) action.Enable();
                onCancel?.Invoke();
            })
            .Start();
    }    

    private void RestoreBinding(InputAction action, int bindingIndex, string previousOverridePath)
    {
        if (string.IsNullOrEmpty(previousOverridePath))
            action.RemoveBindingOverride(bindingIndex);
        else
            action.ApplyBindingOverride(bindingIndex, previousOverridePath);
    }

    private bool CheckDuplicateBindings(InputAction targetAction, int targetBindingIndex)
    {
        InputBinding newBinding = targetAction.bindings[targetBindingIndex];

        foreach (InputBinding binding in targetAction.actionMap.bindings)
        {
            if (binding.id == newBinding.id || binding.isComposite)
                continue;

            if (string.Equals(binding.effectivePath, newBinding.effectivePath, StringComparison.OrdinalIgnoreCase)) 
                return true;
        }
        return false;
    }

    public string GetBindingName(InputActionReference actionRef, int bindingIndex)
    {
        if (actionRef?.action == null) return string.Empty;
        return actionRef.action.GetBindingDisplayString(bindingIndex);
    }

    #endregion
}
