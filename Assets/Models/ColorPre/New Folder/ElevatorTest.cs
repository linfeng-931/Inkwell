
using UnityEngine;

public class ElevatorTest : MonoBehaviour
{
    public ElevatorController elevatorController;

    void Update()
    {
        // B1
        if (Input.GetKeyDown(KeyCode.Alpha0))
        {
            elevatorController.GoToFloor(0);
        }

        // 1F
        if (Input.GetKeyDown(KeyCode.Alpha1))
        {
            elevatorController.GoToFloor(1);
        }

        // 2F
        if (Input.GetKeyDown(KeyCode.Alpha2))
        {
            elevatorController.GoToFloor(2);
        }

        // 3F
        if (Input.GetKeyDown(KeyCode.Alpha3))
        {
            elevatorController.GoToFloor(3);
        }

        // 4F
        if (Input.GetKeyDown(KeyCode.Alpha4))
        {
            elevatorController.GoToFloor(4);
        }
    }
}
