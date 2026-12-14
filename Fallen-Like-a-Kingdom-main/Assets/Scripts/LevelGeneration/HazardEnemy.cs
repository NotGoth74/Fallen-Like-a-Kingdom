using UnityEngine;

public class HazardEnemy : MonoBehaviour
{
    public ProceduralLevel level;
    public float patrolDistance = 2.5f;
    public float speed = 1.3f;
    private Vector3 origin;

    void Start() { origin = transform.localPosition; }

    void Update()
    {
        Vector3 p = origin;
        p.x += Mathf.Sin(Time.time * speed) * patrolDistance;
        transform.localPosition = p;
        transform.Rotate(0, 65f * Time.deltaTime, 0);
    }

    void OnTriggerEnter(Collider other)
    {
        if (level != null && other.GetComponent<CharacterController>() != null &&
            other.transform == level.player)
        {
            level.ResetPlayer();
        }
    }
}
