using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.EventSystems;
using UnityEngine.UI;

[RequireComponent(typeof(RectTransform))]
public class StampCursor : MonoBehaviour
{
    [SerializeField] private Vector2 offset;
    [SerializeField] private float stickSpeed = 1f;
    [SerializeField] private StampArea validArea;
    [SerializeField] private Image image;

    public Color defaultColor;
    public Color disableColor;

    public event Action<Vector2> Stamped;

    private RectTransform rectTransform;
    private RectTransform parentRect;
    private Canvas canvas;
    private Vector2 cursorPos;
    private bool canStamp;

    void Awake()
    {
        rectTransform = (RectTransform)transform;
        parentRect = (RectTransform)rectTransform.parent;
        canvas = GetComponentInParent<Canvas>().rootCanvas;
        canStamp = false;
        image.color = disableColor;
    }

    void OnEnable()
    {
        Cursor.visible = false;
        cursorPos = Mouse.current != null
            ? Mouse.current.position.ReadValue()
            : new Vector2(Screen.width, Screen.height) * 0.5f;

        GameInputManager.Instance.PointMoved += OnPointMoved;
        GameEvent.OnUIActionTriggered += OnUIAction;

        if (EventSystem.current != null)
            EventSystem.current.sendNavigationEvents = false;
    }

    void OnDisable()
    {
        Cursor.visible = true;

        if (GameInputManager.Instance != null)
            GameInputManager.Instance.PointMoved -= OnPointMoved;
        GameEvent.OnUIActionTriggered -= OnUIAction;

        if (EventSystem.current != null)
            EventSystem.current.sendNavigationEvents = true;
    }

    void Update()
    {
        // handle cursor follow
        cursorPos += GameInputManager.Instance.CursorMoveInput * 
            (stickSpeed * Screen.height * Time.unscaledDeltaTime);

        cursorPos.x = Mathf.Clamp(cursorPos.x, 0, Screen.width);
        cursorPos.y = Mathf.Clamp(cursorPos.y, 0, Screen.height);

        MoveTo(cursorPos + offset);
    }

    private void OnPointMoved(Vector2 position) => cursorPos = position;

    private void OnUIAction(UIActionType type)
    {
        if(!canStamp) return;

        if (type == UIActionType.Stamp) {
            Stamped?.Invoke(cursorPos);
            Debug.Log(cursorPos);
            GameEvent.OnEndStamp.Invoke();
        }
    }

    private void MoveTo(Vector2 screenPos)
    {
        Camera cam = canvas.renderMode == RenderMode.ScreenSpaceOverlay
            ? null
            : canvas.worldCamera;

        if (RectTransformUtility.ScreenPointToWorldPointInRectangle(
                parentRect, screenPos, cam, out Vector3 worldPos))
        {
            rectTransform.position = worldPos;
        }

        IsStampInArea(screenPos, cam);
    }

    private void IsStampInArea(Vector2 screenPos, Camera cam)
    {
        // detect stamp pos to change stampDefaultColor
        if(canStamp && !validArea.Contains(screenPos, cam))
        {
            canStamp = false;
            image.color = disableColor;
        }
        else if(!canStamp && validArea.Contains(screenPos, cam))
        {
            canStamp = true;
            image.color = defaultColor;
        }
    }
}