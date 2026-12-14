using UnityEngine;

public class EnemyProjectile : MonoBehaviour
{
    public Vector3 direction;
    public float speed = 11f;
    public float lifetime = 4f;
    public int damage = 1;
    public Transform source;
    void Update()
    {
        transform.position += direction * speed * Time.deltaTime;
        lifetime -= Time.deltaTime;
        if (lifetime <= 0f) Destroy(gameObject);
    }
    void OnTriggerEnter(Collider other)
    {
        if (source != null && (other.transform == source || other.transform.IsChildOf(source))) return;
        PlayerHealth hp = other.GetComponentInParent<PlayerHealth>();
        if (hp != null) { hp.TakeDamage(damage); Destroy(gameObject); }
        else if (!other.isTrigger && other.GetComponentInParent<EnemyHealth>() == null) Destroy(gameObject);
    }
}
