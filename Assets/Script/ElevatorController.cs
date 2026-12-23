
using UnityEngine;
using System.Collections;
using System.Linq;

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

        [Header("Right Gears X Rotation (4��)")]
        public float rightGearX;

        [Header("Left Gear Z Rotation")]
        public float leftGearZ;

        [Header("Outside Door")]
        public SkinnedMeshRenderer doorSkinMesh;
        public int doorBlendShapeIndex = 0;
        public BoxCollider doorCollider;

        [Header("Interact")]
        public Interaction interaction;
    }

    [Header("Elevator Objects")]
    public Transform elevatorBox;

    [Header("Rope Skin Mesh")]
    public SkinnedMeshRenderer ropeSkinMesh;
    public int ropeBlendShapeIndex = 0;

    [Header("Right Gears (4��)")]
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
    public int defaultFloor;

    [Header("Movement Settings")]
    public float moveDuration = 3f;
    public float doorDuration = 1f;


    private Coroutine moveCoroutine;
    private FloorData currentFloor;

    void Awake()
    {
        currentFloor = floors[0];
        GoToFloor(defaultFloor);
        foreach(FloorData floor in floors)
        {
            if(floor.floor == defaultFloor)
            {
                floor.interaction.enabled = false;
            }
            else
            {
                floor.interaction.enabled = true;
            }
        }
    }

    /// <summary>
    /// change floor
    /// </summary>
    /// <param name="floorNumber"></param>
    public void GoToFloor(int floorNumber)
    {
        FloorData targetFloor = GetFloorData(floorNumber);

        if(currentFloor.floor == targetFloor.floor) return; // already at the floor

        // handle interaction script (for call the elevator)
        floors.First(x => x.floor == currentFloor.floor).interaction.enabled = true;
        targetFloor.interaction.enabled = false;

        currentFloor = targetFloor; // update current floor

        if (targetFloor == null) return;

        if (moveCoroutine != null)
        {
            StopCoroutine(moveCoroutine);
        }

        moveCoroutine = StartCoroutine(MoveElevator(targetFloor));
    }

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

    // �ˬd BlendShape �O�_����
    private bool IsValidBlendShape(
        SkinnedMeshRenderer mesh,
        int index)
    {
        return mesh != null &&
            mesh.sharedMesh != null &&
            index >= 0 &&
            index < mesh.sharedMesh.blendShapeCount;
    }

    // �ھڪ��� BlendShape ���� Collider
    private void UpdateDoorCollider(
        float weight,
        BoxCollider doorCollider)
    {
        if (doorCollider == null)
            return;

        // 100 = �}���ACollider ����
        // 0 = �����ACollider �}��
        doorCollider.enabled = weight < 100f;
    }

    // �]�w���� BlendShape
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

    // ���ƽվ���� BlendShape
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
        // �P�ɱҰʨ⮰����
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

        // �P�ɱҰʩҦ��Ӽh�~��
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

        // ���ݩҦ���������
        yield return leftDoor;
        yield return rightDoor;

        for (int i = 0; i < outsideDoors.Length; i++)
        {
            yield return outsideDoors[i];
        }
    }

    // �����q�褺��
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

    // �����Ҧ��Ӽh�~��
    // ������ Renderer�A�u�վ� BlendShape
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

    // �}�ҫ��w�Ӽh�~��
    // �}�ҫ��w�Ӽh�~��
    private IEnumerator OpenOutsideDoor(FloorData floor)
    {
        // 2F �S���B�z
        if (floor.floor == 2)
        {
            // BlendShape �վ㬰 1
            SetDoorWeight(
                floor.doorSkinMesh,
                floor.doorBlendShapeIndex,
                secondFloorDoorOpenWeight,
                floor.doorCollider
            );

            // ���� 0.5 ��
            yield return new WaitForSeconds(secondFloorDoorWait);

            // BlendShape �զ^ 0
            SetDoorWeight(
                floor.doorSkinMesh,
                floor.doorBlendShapeIndex,
                doorCloseWeight,
                floor.doorCollider
            );
        }
        else
        {
            // ��L�Ӽh�����쥻�}���ʵe
            yield return StartCoroutine(AnimateDoor(
                floor.doorSkinMesh,
                floor.doorBlendShapeIndex,
                doorOpenWeight,
                floor.doorCollider
            ));
        }
    }

    // �}�ҹq�褺��
    private IEnumerator OpenInsideDoors(int floorNumber)
    {
        if (floorNumber == 4)
        {
            // 4F�G�}����
            yield return StartCoroutine(AnimateDoor(
                insideLeftDoor,
                insideLeftBlendShapeIndex,
                doorOpenWeight,
                insideLeftCollider
            ));

            // �k���O������
            SetDoorWeight(
                insideRightDoor,
                insideRightBlendShapeIndex,
                doorCloseWeight,
                insideRightCollider
            );
        }
        else
        {
            // ��L�Ӽh�G�}�k��
            yield return StartCoroutine(AnimateDoor(
                insideRightDoor,
                insideRightBlendShapeIndex,
                doorOpenWeight,
                insideRightCollider
            ));

            // �����O������
            SetDoorWeight(
                insideLeftDoor,
                insideLeftBlendShapeIndex,
                doorCloseWeight,
                insideLeftCollider
            );
        }
    }

    // �q�貾�ʵ{��
    private IEnumerator MoveElevator(FloorData target)
    {
        // ���ʫe���������Υ~��
        yield return StartCoroutine(CloseAllDoorsTogether());

        // �O����l��m
        Vector3 elevatorStart = elevatorBox.localPosition;

        // Rope ��l BlendShape
        float ropeStart = ropeSkinMesh.GetBlendShapeWeight(
            ropeBlendShapeIndex
        );

        // �O���|�ӥk����
        Vector3 rightGear1Start = rightGear1.localEulerAngles;
        Vector3 rightGear2Start = rightGear2.localEulerAngles;
        Vector3 rightGear3Start = rightGear3.localEulerAngles;
        Vector3 rightGear4Start = rightGear4.localEulerAngles;

        // �O��������
        Vector3 leftGearStart = leftGear.localEulerAngles;

        // �q��ؼЦ�m
        Vector3 elevatorTarget = new Vector3(
            elevatorStart.x,
            target.elevatorY,
            elevatorStart.z
        );

        float elapsed = 0f;

        // ���Ʋ���
        while (elapsed < moveDuration)
        {
            elapsed += Time.deltaTime;

            float t = moveDuration <= 0f
                ? 1f
                : Mathf.Clamp01(elapsed / moveDuration);

            // �q�貾�� Y �b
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

            // �k���� 1
            rightGear1.localEulerAngles = new Vector3(
                Mathf.LerpAngle(rightGear1Start.x, target.rightGearX, t),
                0f,
                -90f
            );

            // �k���� 2
            rightGear2.localEulerAngles = new Vector3(
                Mathf.LerpAngle(rightGear2Start.x, target.rightGearX, t),
                0f,
                -90f
            );

            // �k���� 3
            rightGear3.localEulerAngles = new Vector3(
                Mathf.LerpAngle(rightGear3Start.x, target.rightGearX, t),
                0f,
                -90f
            );

            // �k���� 4
            rightGear4.localEulerAngles = new Vector3(
                Mathf.LerpAngle(rightGear4Start.x, target.rightGearX, t),
                0f,
                -90f
            );

            // ������ Z �b
            leftGear.localEulerAngles = new Vector3(
                0f,
                90f,
                Mathf.LerpAngle(leftGearStart.z, target.leftGearZ, t)
            );

            yield return null;
        }

        // �T�O�̫��m���T
        elevatorBox.localPosition = elevatorTarget;

        ropeSkinMesh.SetBlendShapeWeight(
            ropeBlendShapeIndex,
            target.ropeWeight
        );

        // �|�ӥk�����̲ר���
        rightGear1.localEulerAngles = new Vector3(
    target.rightGearX, 0f, -90f
);

        rightGear2.localEulerAngles = new Vector3(
            target.rightGearX, 0f, -90f
        );

        rightGear3.localEulerAngles = new Vector3(
            target.rightGearX, 0f, -90f
        );

        rightGear4.localEulerAngles = new Vector3(
            target.rightGearX, 0f, -90f
        );

        // �������̲ר���
        leftGear.localEulerAngles = new Vector3(
            0f,
            90f,
            target.leftGearZ
        );

        // ��F��}�ҫ��w�Ӽh�~��
        yield return StartCoroutine(OpenOutsideDoor(target));

        // �}�ҫ��w��V������
        yield return StartCoroutine(OpenInsideDoors(target.floor));

        moveCoroutine = null;

        // Debug.Log("�q���F " + target.floor + "F");
    }
}
