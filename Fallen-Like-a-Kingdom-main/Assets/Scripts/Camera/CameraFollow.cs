using UnityEngine;
using UnityEngine.InputSystem;

// Camara libre en tercera persona con colision y sensibilidad ajustable.
public class CameraFollow : MonoBehaviour
{
    public Transform target;
    public Vector3 offset = new Vector3(0f, 4f, -7f); // Campo existente, se conserva para serializacion.
    public float smoothSpeed = 12f;
    public float distance = 7f;
    public float height = 1.55f;
    public float mouseSensitivity = .12f;
    public float minPitch = -35f;
    public float maxPitch = 70f;
    public float collisionRadius = .25f;
    private float yaw, pitch = 15f;

    void Start()
    {
        yaw = transform.eulerAngles.y;
        // La camara no captura el cursor mientras el menu de inicio esta abierto.
    }
    void LateUpdate()
    {
        if (target == null) return;
        if (Time.timeScale > 0f && Cursor.lockState == CursorLockMode.Locked && Mouse.current != null)
        {
            Vector2 delta = Mouse.current.delta.ReadValue();
            yaw += delta.x * mouseSensitivity;
            pitch = Mathf.Clamp(pitch - delta.y * mouseSensitivity, minPitch, maxPitch);
        }
        Vector3 pivot = target.position + Vector3.up * height;
        Quaternion rotation = Quaternion.Euler(pitch, yaw, 0);
        Vector3 backwards = rotation * Vector3.back;
        float actualDistance = distance;
        RaycastHit[] hits = Physics.SphereCastAll(pivot, collisionRadius, backwards, distance, ~0, QueryTriggerInteraction.Ignore);
        foreach (RaycastHit hit in hits)
        {
            if (hit.collider.transform == target || hit.collider.transform.IsChildOf(target.transform)) continue;
            if (hit.distance < actualDistance) actualDistance = Mathf.Max(.65f, hit.distance - .15f);
        }
        Vector3 position = pivot + backwards * actualDistance;
        transform.position = Vector3.Lerp(transform.position, position, 1f - Mathf.Exp(-smoothSpeed * Time.unscaledDeltaTime));
        transform.rotation = Quaternion.LookRotation(pivot - transform.position, Vector3.up);
    }
}
