using UnityEngine;

public class RelicPickup : MonoBehaviour
{
    public ProceduralLevel level;
    private Vector3 initialPosition;

    void Start() { initialPosition = transform.localPosition; }

    void Update()
    {
        transform.localPosition = initialPosition + Vector3.up * (0.15f * Mathf.Sin(Time.time * 2.5f));
        transform.Rotate(Vector3.up, 90f * Time.deltaTime, Space.World);
    }

    void OnTriggerEnter(Collider other)
    {
        if (level != null && other.GetComponent<CharacterController>() != null &&
            other.transform == level.player)
        {
            level.AddRelic();
            gameObject.SetActive(false);
        }
    }
}
