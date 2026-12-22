
using UnityEngine;
using UnityEngine.Events;
using System.Collections;

public class ElevatorController : MonoBehaviour
{
    [System.Serializable]
    public class FloorEvent
    {
        [Header("電梯左門")]
        [Range(0, 1)] public float elevatorLeft = 0;

        [Header("電梯右門")]
        [Range(0, 1)] public float elevatorRight = 0;

        [Header("樓層外門")]
        [Range(0, 1)] public float outsideDoor = 0;

        [Header("抵達樓層事件")]
        public UnityEvent onArrived;
    }

    [Header("電梯移動物體")]
    public Transform elevator;

    [Header("電梯內部左右門")]
    public SkinnedMeshRenderer elevatorLeftDoor;
    public SkinnedMeshRenderer elevatorRightDoor;

    [Header("各樓層外門")]
    public SkinnedMeshRenderer B1_Door;
    public SkinnedMeshRenderer F1_Door;
    public SkinnedMeshRenderer F2_Door;
    public SkinnedMeshRenderer F3_Door;
    public SkinnedMeshRenderer F4_Door;

    [Header("Shape Key 名稱")]
    public string shapeKeyName = "Door_Open";

    [Header("各樓層 Y 座標")]
    public float B1_Y = -3f;
    public float F1_Y = 0f;
    public float F2_Y = 3f;
    public float F3_Y = 6f;
    public float F4_Y = 9f;

    [Header("電梯速度")]
    public float moveSpeed = 2f;

    [Header("各樓層門設定")]
    public FloorEvent B1 = new FloorEvent();
    public FloorEvent F1 = new FloorEvent();
    public FloorEvent F2 = new FloorEvent();
    public FloorEvent F3 = new FloorEvent();
    public FloorEvent F4 = new FloorEvent();

    public enum Floor
    {
        B1,
        F1,
        F2,
        F3,
        F4
    }

    public Floor currentFloor = Floor.F1;

    private Coroutine moveCoroutine;

    // 外部呼叫
    public void GoToB1() => GoToFloor(Floor.B1);
    public void GoTo1F() => GoToFloor(Floor.F1);
    public void GoTo2F() => GoToFloor(Floor.F2);
    public void GoTo3F() => GoToFloor(Floor.F3);
    public void GoTo4F() => GoToFloor(Floor.F4);

    public void GoToFloor(Floor floor)
    {
        if (elevator == null)
            return;

        if (moveCoroutine != null)
            StopCoroutine(moveCoroutine);

        moveCoroutine = StartCoroutine(MoveElevator(floor));
    }

    private IEnumerator MoveElevator(Floor floor)
    {
        float targetY = GetFloorY(floor);

        Vector3 targetPosition = new Vector3(
            elevator.position.x,
            targetY,
            elevator.position.z
        );

        while (Vector3.Distance(
            elevator.position,
            targetPosition) > 0.01f)
        {
            elevator.position = Vector3.MoveTowards(
                elevator.position,
                targetPosition,
                moveSpeed * Time.deltaTime
            );

            yield return null;
        }

        elevator.position = targetPosition;

        currentFloor = floor;

        // 更新七個門
        UpdateDoors(floor);

        // 執行樓層事件
        GetFloorEvent(floor).onArrived?.Invoke();

        moveCoroutine = null;
    }

    private void UpdateDoors(Floor floor)
    {
        FloorEvent data = GetFloorEvent(floor);

        // 電梯內部左右門
        SetShape(elevatorLeftDoor, data.elevatorLeft);
        SetShape(elevatorRightDoor, data.elevatorRight);

        // 先關閉所有樓層外門
        SetShape(B1_Door, 0);
        SetShape(F1_Door, 0);
        SetShape(F2_Door, 0);
        SetShape(F3_Door, 0);
        SetShape(F4_Door, 0);

        // 只開啟目前樓層的外門
        switch (floor)
        {
            case Floor.B1:
                SetShape(B1_Door, data.outsideDoor);
                break;

            case Floor.F1:
                SetShape(F1_Door, data.outsideDoor);
                break;

            case Floor.F2:
                SetShape(F2_Door, data.outsideDoor);
                break;

            case Floor.F3:
                SetShape(F3_Door, data.outsideDoor);
                break;

            case Floor.F4:
                SetShape(F4_Door, data.outsideDoor);
                break;
        }
    }

    private void SetShape(
        SkinnedMeshRenderer skin,
        float value)
    {
        if (skin == null || skin.sharedMesh == null)
            return;

        int index = skin.sharedMesh.GetBlendShapeIndex(shapeKeyName);

        if (index < 0)
            return;

        skin.SetBlendShapeWeight(index, value * 100f);
    }

    private float GetFloorY(Floor floor)
    {
        switch (floor)
        {
            case Floor.B1: return B1_Y;
            case Floor.F1: return F1_Y;
            case Floor.F2: return F2_Y;
            case Floor.F3: return F3_Y;
            case Floor.F4: return F4_Y;
        }

        return F1_Y;
    }

    private FloorEvent GetFloorEvent(Floor floor)
    {
        switch (floor)
        {
            case Floor.B1: return B1;
            case Floor.F1: return F1;
            case Floor.F2: return F2;
            case Floor.F3: return F3;
            case Floor.F4: return F4;
        }

        return F1;
    }
}
