
using UnityEngine;
using System.Collections;

public class ElevatorController : MonoBehaviour
{
    [System.Serializable]
    public class FloorData
    {
        [Header("Floor Number")]
        public int floor;

        [Header("Elevator Box Y")]
        public float elevatorY;

        [Header("Rope BlendShape Weight")]
        public float ropeWeight;

        [Header("Right Gears X Rotation (4個)")]
        public float rightGearX;

        [Header("Left Gear Z Rotation")]
        public float leftGearZ;

        [Header("Outside Door")]
        public SkinnedMeshRenderer doorSkinMesh;
        public int doorBlendShapeIndex = 0;
        public BoxCollider doorCollider;
    }

    [Header("Elevator Objects")]
    public Transform elevatorBox;

    [Header("Rope Skin Mesh")]
    public SkinnedMeshRenderer ropeSkinMesh;
    public int ropeBlendShapeIndex = 0;

    [Header("Right Gears (4個)")]
    public Transform rightGear1;
    public Transform rightGear2;
    public Transform rightGear3;
    public Transform rightGear4;

    [Header("Left Gear (Z Rotation)")]
    public Transform leftGear;

    [Header("Inside Doors")]
    public SkinnedMeshRenderer insideLeftDoor;
    public int insideLeftBlendShapeIndex = 0;
    public BoxCollider insideLeftCollider;

    public SkinnedMeshRenderer insideRightDoor;
    public int insideRightBlendShapeIndex = 0;
    public BoxCollider insideRightCollider;

    [Header("Door Settings")]
    public float doorOpenWeight = 100f;
    public float doorCloseWeight = 0f;

    [Header("2F Special Door Settings")]
    public float secondFloorDoorOpenWeight = 1f;
    public float secondFloorDoorWait = 0.5f;

    [Header("Door Animation Speed")]
    public float doorOpenDuration = 1f;
    public float doorCloseDuration = 0.3f;

    [Header("Floor Settings")]
    public FloorData[] floors;

    [Header("Movement Settings")]
    public float moveDuration = 3f;
    public float doorDuration = 1f;


    private Coroutine moveCoroutine;

    // 從其他 Script 呼叫
    public void GoToFloor(int floorNumber)
    {
        FloorData targetFloor = GetFloorData(floorNumber);

        if (targetFloor == null)
        {
            Debug.LogWarning("找不到樓層：" + floorNumber);
            return;
        }

        if (moveCoroutine != null)
        {
            StopCoroutine(moveCoroutine);
        }

        moveCoroutine = StartCoroutine(MoveElevator(targetFloor));
    }

    // 尋找樓層
    private FloorData GetFloorData(int floorNumber)
    {
        foreach (FloorData floor in floors)
        {
            if (floor.floor == floorNumber)
            {
                return floor;
            }
        }

        return null;
    }

    // 檢查 BlendShape 是否有效
    private bool IsValidBlendShape(
        SkinnedMeshRenderer mesh,
        int index)
    {
        return mesh != null &&
               mesh.sharedMesh != null &&
               index >= 0 &&
               index < mesh.sharedMesh.blendShapeCount;
    }

    // 根據門的 BlendShape 控制 Collider
    private void UpdateDoorCollider(
        float weight,
        BoxCollider doorCollider)
    {
        if (doorCollider == null)
            return;

        // 100 = 開門，Collider 關閉
        // 0 = 關門，Collider 開啟
        doorCollider.enabled = weight < 100f;
    }

    // 設定門的 BlendShape
    private void SetDoorWeight(
        SkinnedMeshRenderer mesh,
        int index,
        float weight,
        BoxCollider doorCollider)
    {
        if (!IsValidBlendShape(mesh, index))
            return;

        mesh.SetBlendShapeWeight(index, weight);
        UpdateDoorCollider(weight, doorCollider);
    }

    // 平滑調整門的 BlendShape
    private IEnumerator AnimateDoor(
    SkinnedMeshRenderer mesh,
    int index,
    float targetWeight,
    BoxCollider doorCollider)
    {
        if (!IsValidBlendShape(mesh, index))
            yield break;

        float startWeight = mesh.GetBlendShapeWeight(index);

        float duration = targetWeight >= doorOpenWeight
            ? doorOpenDuration
            : doorCloseDuration;

        float elapsed = 0f;

        if (duration <= 0f)
        {
            SetDoorWeight(mesh, index, targetWeight, doorCollider);
            yield break;
        }

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;

            float t = Mathf.Clamp01(elapsed / duration);

            float currentWeight = Mathf.Lerp(
                startWeight,
                targetWeight,
                t
            );

            SetDoorWeight(
                mesh,
                index,
                currentWeight,
                doorCollider
            );

            yield return null;
        }

        SetDoorWeight(mesh, index, targetWeight, doorCollider);
    }

    private IEnumerator CloseAllDoorsTogether()
    {
        // 同時啟動兩扇內門
        Coroutine leftDoor = StartCoroutine(AnimateDoor(
            insideLeftDoor,
            insideLeftBlendShapeIndex,
            doorCloseWeight,
            insideLeftCollider
        ));

        Coroutine rightDoor = StartCoroutine(AnimateDoor(
            insideRightDoor,
            insideRightBlendShapeIndex,
            doorCloseWeight,
            insideRightCollider
        ));

        // 同時啟動所有樓層外門
        Coroutine[] outsideDoors = new Coroutine[floors.Length];

        for (int i = 0; i < floors.Length; i++)
        {
            FloorData floor = floors[i];

            outsideDoors[i] = StartCoroutine(AnimateDoor(
                floor.doorSkinMesh,
                floor.doorBlendShapeIndex,
                doorCloseWeight,
                floor.doorCollider
            ));
        }

        // 等待所有門都關閉
        yield return leftDoor;
        yield return rightDoor;

        for (int i = 0; i < outsideDoors.Length; i++)
        {
            yield return outsideDoors[i];
        }
    }

    // 關閉電梯內門
    private IEnumerator CloseInsideDoors()
    {
        yield return StartCoroutine(AnimateDoor(
            insideLeftDoor,
            insideLeftBlendShapeIndex,
            doorCloseWeight,
            insideLeftCollider
        ));

        yield return StartCoroutine(AnimateDoor(
            insideRightDoor,
            insideRightBlendShapeIndex,
            doorCloseWeight,
            insideRightCollider
        ));
    }

    // 關閉所有樓層外門
    // 不關閉 Renderer，只調整 BlendShape
    private IEnumerator CloseAllOutsideDoors()
    {
        foreach (FloorData floor in floors)
        {
            yield return StartCoroutine(AnimateDoor(
                floor.doorSkinMesh,
                floor.doorBlendShapeIndex,
                doorCloseWeight,
                floor.doorCollider
            ));
        }
    }

    // 開啟指定樓層外門
    // 開啟指定樓層外門
    private IEnumerator OpenOutsideDoor(FloorData floor)
    {
        // 2F 特殊處理
        if (floor.floor == 2)
        {
            // BlendShape 調整為 1
            SetDoorWeight(
                floor.doorSkinMesh,
                floor.doorBlendShapeIndex,
                secondFloorDoorOpenWeight,
                floor.doorCollider
            );

            // 等待 0.5 秒
            yield return new WaitForSeconds(secondFloorDoorWait);

            // BlendShape 調回 0
            SetDoorWeight(
                floor.doorSkinMesh,
                floor.doorBlendShapeIndex,
                doorCloseWeight,
                floor.doorCollider
            );
        }
        else
        {
            // 其他樓層維持原本開門動畫
            yield return StartCoroutine(AnimateDoor(
                floor.doorSkinMesh,
                floor.doorBlendShapeIndex,
                doorOpenWeight,
                floor.doorCollider
            ));
        }
    }

    // 開啟電梯內門
    private IEnumerator OpenInsideDoors(int floorNumber)
    {
        if (floorNumber == 4)
        {
            // 4F：開左門
            yield return StartCoroutine(AnimateDoor(
                insideLeftDoor,
                insideLeftBlendShapeIndex,
                doorOpenWeight,
                insideLeftCollider
            ));

            // 右門保持關閉
            SetDoorWeight(
                insideRightDoor,
                insideRightBlendShapeIndex,
                doorCloseWeight,
                insideRightCollider
            );
        }
        else
        {
            // 其他樓層：開右門
            yield return StartCoroutine(AnimateDoor(
                insideRightDoor,
                insideRightBlendShapeIndex,
                doorOpenWeight,
                insideRightCollider
            ));

            // 左門保持關閉
            SetDoorWeight(
                insideLeftDoor,
                insideLeftBlendShapeIndex,
                doorCloseWeight,
                insideLeftCollider
            );
        }
    }

    // 電梯移動程序
    private IEnumerator MoveElevator(FloorData target)
    {
        // 移動前關閉內門及外門
        yield return StartCoroutine(CloseAllDoorsTogether());

        // 記錄初始位置
        Vector3 elevatorStart = elevatorBox.localPosition;

        // Rope 初始 BlendShape
        float ropeStart = ropeSkinMesh.GetBlendShapeWeight(
            ropeBlendShapeIndex
        );

        // 記錄四個右齒輪
        Vector3 rightGear1Start = rightGear1.localEulerAngles;
        Vector3 rightGear2Start = rightGear2.localEulerAngles;
        Vector3 rightGear3Start = rightGear3.localEulerAngles;
        Vector3 rightGear4Start = rightGear4.localEulerAngles;

        // 記錄左齒輪
        Vector3 leftGearStart = leftGear.localEulerAngles;

        // 電梯目標位置
        Vector3 elevatorTarget = new Vector3(
            elevatorStart.x,
            target.elevatorY,
            elevatorStart.z
        );

        float elapsed = 0f;

        // 平滑移動
        while (elapsed < moveDuration)
        {
            elapsed += Time.deltaTime;

            float t = moveDuration <= 0f
                ? 1f
                : Mathf.Clamp01(elapsed / moveDuration);

            // 電梯移動 Y 軸
            elevatorBox.localPosition = Vector3.Lerp(
                elevatorStart,
                elevatorTarget,
                t
            );

            // Rope BlendShape
            ropeSkinMesh.SetBlendShapeWeight(
                ropeBlendShapeIndex,
                Mathf.Lerp(ropeStart, target.ropeWeight, t)
            );

            // 右齒輪 1
            rightGear1.localEulerAngles = new Vector3(
                Mathf.LerpAngle(rightGear1Start.x, target.rightGearX, t),
                rightGear1Start.y,
                rightGear1Start.z
            );

            // 右齒輪 2
            rightGear2.localEulerAngles = new Vector3(
                Mathf.LerpAngle(rightGear2Start.x, target.rightGearX, t),
                rightGear2Start.y,
                rightGear2Start.z
            );

            // 右齒輪 3
            rightGear3.localEulerAngles = new Vector3(
                Mathf.LerpAngle(rightGear3Start.x, target.rightGearX, t),
                rightGear3Start.y,
                rightGear3Start.z
            );

            // 右齒輪 4
            rightGear4.localEulerAngles = new Vector3(
                Mathf.LerpAngle(rightGear4Start.x, target.rightGearX, t),
                rightGear4Start.y,
                rightGear4Start.z
            );

            // 左齒輪 Z 軸
            leftGear.localEulerAngles = new Vector3(
                leftGearStart.x,
                leftGearStart.y,
                Mathf.LerpAngle(leftGearStart.z, target.leftGearZ, t)
            );

            yield return null;
        }

        // 確保最後位置正確
        elevatorBox.localPosition = elevatorTarget;

        ropeSkinMesh.SetBlendShapeWeight(
            ropeBlendShapeIndex,
            target.ropeWeight
        );

        // 四個右齒輪最終角度
        rightGear1.localEulerAngles = new Vector3(
            target.rightGearX,
            rightGear1Start.y,
            rightGear1Start.z
        );

        rightGear2.localEulerAngles = new Vector3(
            target.rightGearX,
            rightGear2Start.y,
            rightGear2Start.z
        );

        rightGear3.localEulerAngles = new Vector3(
            target.rightGearX,
            rightGear3Start.y,
            rightGear3Start.z
        );

        rightGear4.localEulerAngles = new Vector3(
            target.rightGearX,
            rightGear4Start.y,
            rightGear4Start.z
        );

        // 左齒輪最終角度
        leftGear.localEulerAngles = new Vector3(
            leftGearStart.x,
            leftGearStart.y,
            target.leftGearZ
        );

        // 抵達後開啟指定樓層外門
        yield return StartCoroutine(OpenOutsideDoor(target));

        // 開啟指定方向的內門
        yield return StartCoroutine(OpenInsideDoors(target.floor));

        moveCoroutine = null;

        Debug.Log("電梯抵達 " + target.floor + "F");
    }
}
