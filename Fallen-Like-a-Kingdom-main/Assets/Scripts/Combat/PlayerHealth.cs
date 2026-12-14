using UnityEngine;

// Vida ampliable y curacion sin perder la reaparicion del kit 0.5.
public class PlayerHealth : MonoBehaviour
{
    [Min(1)] public int maxHealth = 5;
    [Min(0f)] public float invulnerabilitySeconds = 1f;
    public int CurrentHealth { get; private set; }
    private float immuneUntil;
    private ProceduralLevel level;

    void Awake() { CurrentHealth = maxHealth; }
    void Start() { level = FindFirstObjectByType<ProceduralLevel>(); }

    public void TakeDamage(int amount)
    {
        if (amount <= 0 || Time.time < immuneUntil) return;
        CurrentHealth = Mathf.Max(0, CurrentHealth - amount);
        BossGauntlet gauntlet = FindFirstObjectByType<BossGauntlet>();
        if (gauntlet != null) gauntlet.RegisterDamageTaken(amount);
        immuneUntil = Time.time + invulnerabilitySeconds;
        if (CurrentHealth == 0)
        {
            if (level == null) level = FindFirstObjectByType<ProceduralLevel>();
            if (level != null) level.ResetPlayer();
            else Debug.LogWarning("PlayerHealth: no se encontro ProceduralLevel.");
        }
    }

    public void Heal(int amount)
    {
        CurrentHealth = Mathf.Min(maxHealth, CurrentHealth + Mathf.Max(0, amount));
    }

    public void IncreaseMaxHealth(int amount)
    {
        maxHealth = Mathf.Max(1, maxHealth + amount);
        Heal(amount);
    }

    public void SetMaxHealthForNewRun(int newMaximum)
    {
        maxHealth = Mathf.Max(1, newMaximum);
        Restore();
    }

    public void Restore()
    {
        CurrentHealth = maxHealth;
        immuneUntil = Time.time + invulnerabilitySeconds;
    }
}
