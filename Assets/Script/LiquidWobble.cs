using UnityEngine;

public class LiquidWobble : MonoBehaviour
{
    public float bobSpeed = 2f;      // 上下晃動速度
    public float bobHeight = 0.03f;  // 上下晃動幅度
    public float tiltAngle = 2f;     // 左右傾斜角度

    private Vector3 startPos;
    private Quaternion startRot;

    void Start()
    {
        startPos = transform.localPosition;
        startRot = transform.localRotation;
    }

    void Update()
    {
        float yOffset = Mathf.Sin(Time.time * bobSpeed) * bobHeight;
        float zTilt = Mathf.Cos(Time.time * bobSpeed * 0.8f) * tiltAngle;

        transform.localPosition = startPos + new Vector3(0, yOffset, 0);
        transform.localRotation = startRot * Quaternion.Euler(0, 0, zTilt);
    }
}