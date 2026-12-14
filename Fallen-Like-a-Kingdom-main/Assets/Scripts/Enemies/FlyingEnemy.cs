using UnityEngine;

// Dos arquetipos aereos: embestida y disparo de proyectiles.
[RequireComponent(typeof(EnemyHealth))]
public class FlyingEnemy : MonoBehaviour
{
    public Transform player;
    public bool ranged;
    public float detectionRange = 20f;
    public float speed = 5.5f;
    public float attackRange = 9f;
    public float fireCooldown = 2f;
    public int damage = 1;
    private Vector3 home;
    private float nextAttack;
    private EnemyHealth hp;
    private bool pursuing;
    private float lastSeen;
    private float baseSpeed = -1f;
    private float baseCooldown;
    private int baseDamage;
    public void SetDifficulty(float multiplier)
    {
        if (baseSpeed < 0f) { baseSpeed = speed; baseCooldown = fireCooldown; baseDamage = damage; }
        speed = baseSpeed * multiplier;
        fireCooldown = Mathf.Max(.4f,baseCooldown / multiplier);
        damage = Mathf.Max(1,Mathf.FloorToInt(baseDamage * multiplier));
        EnemyHealth health = GetComponent<EnemyHealth>();
        if (health != null) health.SetHealthMultiplier(multiplier);
    }
    void Start() { home = transform.position; hp = GetComponent<EnemyHealth>(); }
    void Update()
    {
        if (player == null || hp == null || !hp.IsAlive || Time.timeScale == 0f) return;
        NightAbilities night = player.GetComponent<NightAbilities>();
        bool invisible = night != null && night.IsStealthed;
        Vector3 desired = home + Vector3.up * Mathf.Sin(Time.time * 2f + home.x) * .6f;
        float d = Vector3.Distance(player.position, transform.position);
        if (!invisible && d < detectionRange) { pursuing = true; lastSeen = Time.time; }
        if (invisible || d > detectionRange * 1.7f || Time.time - lastSeen > 5f) pursuing = false;
        if (pursuing)
        {
            Vector3 target = player.position + Vector3.up * (ranged ? 3.8f : 1f);
            if (ranged)
            {
                desired = d > attackRange * .75f ? target + (transform.position - target).normalized * (attackRange * .75f) : transform.position;
                if (d < attackRange && Time.time >= nextAttack) { Fire(); nextAttack = Time.time + fireCooldown; }
            }
            else
            {
                desired = target;
                if (d < 1.9f && Time.time >= nextAttack)
                {
                    ModelPresentation visual=GetComponentInChildren<ModelPresentation>();
                    if(visual!=null) visual.Attack();
                    PlayerHealth health = player.GetComponent<PlayerHealth>();
                    if (health != null) health.TakeDamage(damage);
                    nextAttack = Time.time + 1.2f;
                }
            }
        }
        transform.position = Vector3.MoveTowards(transform.position, desired, speed * Time.deltaTime);
        Vector3 look = (player != null && pursuing ? player.position : desired) - transform.position;
        if (look.sqrMagnitude > .05f) transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(look), 8f * Time.deltaTime);
    }
    void Fire()
    {
        ModelPresentation visual=GetComponentInChildren<ModelPresentation>();
        if(visual!=null) visual.Attack();
        GameObject projectile = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        projectile.name = "Proyectil_enemigo";
        projectile.transform.position = transform.position + Vector3.down * .3f;
        projectile.transform.localScale = Vector3.one * .35f;
        Renderer r = projectile.GetComponent<Renderer>();
        if (r != null) r.material.color = new Color(.95f,.24f,.57f);
        Collider c = projectile.GetComponent<Collider>(); c.isTrigger = true;
        Rigidbody body = projectile.AddComponent<Rigidbody>(); body.useGravity = false; body.isKinematic = true;
        EnemyProjectile bullet = projectile.AddComponent<EnemyProjectile>();
        bullet.direction = (player.position + Vector3.up * .4f - projectile.transform.position).normalized;
        bullet.damage = damage;
        bullet.source = transform;
    }
}
