using UnityEngine;

[RequireComponent(typeof(RectTransform))]
public class StampArea : MonoBehaviour
{
    public bool Contains(Vector2 screenPos, Camera cam) =>
        RectTransformUtility.RectangleContainsScreenPoint((RectTransform)transform, screenPos, cam);

    void OnDrawGizmos()
    {
        Vector3[] corners = new Vector3[4];
        ((RectTransform)transform).GetWorldCorners(corners);

        Gizmos.color = Color.green;
        for (int i = 0; i < 4; i++)
            Gizmos.DrawLine(corners[i], corners[(i + 1) % 4]);
    }
}