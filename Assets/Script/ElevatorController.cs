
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

    [Header("Cabin Area")]
    public BoxCollider cabinArea; // inside of elevator
    private PlayerController rider;

    private Coroutine moveCoroutine;
    private FloorData currentFloor;
    private float gearX;
    private float gearZ;

    void Start()
    {
        currentFloor = floors[0];
        gearX = currentFloor.rightGearX;
        gearZ = currentFloor.leftGearZ;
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
        if (moveCoroutine != null) return;

        FloorData target = GetFloorData(floorNumber);
        if (target == null) return;

        if (target.floor == currentFloor.floor)
        {
            moveCoroutine = StartCoroutine(OpenDoors(target));
            return;
        }

        currentFloor.interaction.enabled = true;
        target.interaction.enabled = false;
        currentFloor = target;

        moveCoroutine = StartCoroutine(MoveElevator(target));
    }

    private IEnumerator OpenDoors(FloorData floor)
    {
        yield return StartCoroutine(OpenOutsideDoor(floor));
        yield return StartCoroutine(OpenInsideDoors(floor.floor));
        moveCoroutine = null;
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

    private IEnumerator MoveElevator(FloorData target)
    {
        PlayerController player = MapManager.Instance.player.GetComponent<PlayerController>();
        if (cabinArea.bounds.Contains(player.col.bounds.center))
        {
            rider = player;
            rider.SetElevatorRide(true);
        }

        yield return StartCoroutine(CloseAllDoorsTogether());

        Vector3 startPos = elevatorBox.localPosition;
        Vector3 targetPos = new Vector3(startPos.x, target.elevatorY, startPos.z);
        float ropeStart = ropeSkinMesh.GetBlendShapeWeight(ropeBlendShapeIndex);
        float gearXStart = gearX;
        float gearZStart = gearZ;

        float elapsed = 0f;
        while (elapsed < moveDuration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.SmoothStep(0f, 1f, elapsed / moveDuration); // 緩起緩停

            MoveBox(Vector3.Lerp(startPos, targetPos, t));
            ropeSkinMesh.SetBlendShapeWeight(ropeBlendShapeIndex, Mathf.Lerp(ropeStart, target.ropeWeight, t));
            SetGears(
                Mathf.LerpAngle(gearXStart, target.rightGearX, t),
                Mathf.LerpAngle(gearZStart, target.leftGearZ, t));

            yield return null;
        }

        MoveBox(targetPos); 
        ropeSkinMesh.SetBlendShapeWeight(ropeBlendShapeIndex, target.ropeWeight);
        SetGears(target.rightGearX, target.leftGearZ);

        yield return StartCoroutine(OpenOutsideDoor(target));
        yield return StartCoroutine(OpenInsideDoors(target.floor));

        // unlock player and rig
        if (rider != null)
        {
            rider.SetElevatorRide(false);
            rider = null;
        }

        moveCoroutine = null;
    }

    private void SetGears(float x, float z)
    {
        gearX = x;
        gearZ = z;

        Quaternion right = Quaternion.Euler(x, 0f, -90f);
        rightGear1.localRotation = right;
        rightGear2.localRotation = right;
        rightGear3.localRotation = right;
        rightGear4.localRotation = right;
        leftGear.localRotation = Quaternion.Euler(0f, 90f, z);
    }

    private void MoveBox(Vector3 localPos)
    {
        Vector3 before = elevatorBox.position;
        elevatorBox.localPosition = localPos;

        if (rider != null)
            rider.transform.position += elevatorBox.position - before;
    }
}
