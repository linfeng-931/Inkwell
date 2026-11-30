using UnityEngine;

public class FloatingPlatform : MonoBehaviour
{
    private float originalYPosition;
    private float randomPhase;

    [SerializeField] private float floatSpeed = 1.5f;
    [SerializeField] private float yOffset = 0.5f;

    void Start()
    {
        originalYPosition = transform.position.y;

        randomPhase = Random.Range(0f, Mathf.PI * 2f);
    }

    void Update()
    { 
        float newY = originalYPosition + Mathf.Sin(Time.time * floatSpeed + randomPhase) * yOffset;

        transform.position = new Vector3(transform.position.x, newY, transform.position.z);
    }
}
