using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

[Serializable]
public class StampData
{
    public string id;
    public Sprite sprite;
    public Color color = Color.black;
}

public class StampController : MonoBehaviour
{
    [SerializeField] private GameObject stampCursor;
    [SerializeField] private List<StampData> stamps;
    [SerializeField] private GameObject stampContainer;

    private string currentStampId = "";

    void Awake()
    {
        stampCursor.SetActive(false);
    }

    private void OnEnable()
    {
        GameEvent.OnEnterStamp += EnterStamp;
        GameEvent.OnEndStamp += EndStamp;
    }

    private void OnDisable()
    {
        GameEvent.OnEnterStamp -= EnterStamp;
        GameEvent.OnEndStamp -= EndStamp;
    }

    public void ChangeStamp(string stampId)
    {
        currentStampId = stampId;
        stampCursor.GetComponent<Image>().sprite = stamps.Find(x => x.id == currentStampId).sprite;
    }

    public void EnterStamp(string stampId)
    {
        stampCursor.SetActive(true);
        ChangeStamp(stampId);
    }

    public void EndStamp(Vector2 pos)
    {
        var data = stamps.Find(x => x.id == currentStampId);
        if(data != null){
            RectTransform container = (RectTransform)stampContainer.transform;
            RectTransform cursorRect = (RectTransform)stampCursor.transform;
            Canvas canvas = container.GetComponentInParent<Canvas>().rootCanvas;
            Camera cam = canvas.renderMode == RenderMode.ScreenSpaceOverlay
                ? null
                : canvas.worldCamera;

            // screen pos to container pos
            if (RectTransformUtility.ScreenPointToWorldPointInRectangle(
                    container, pos, cam, out Vector3 worldPos))
            {
                GameObject stamp = new GameObject($"Stamp_{data.id}", typeof(RectTransform), typeof(Image));
                RectTransform stampRect = (RectTransform)stamp.transform;
                stampRect.SetParent(container, false);

                // handle size
                stampRect.sizeDelta = cursorRect.sizeDelta;
                stampRect.pivot = cursorRect.pivot;
                stampRect.localScale = cursorRect.localScale;
                stampRect.position = worldPos;

                Image img = stamp.GetComponent<Image>();
                img.sprite = data.sprite;
                img.raycastTarget = false;
                img.color = data.color;
            }
        }

        stampCursor.SetActive(false);
    }
}
