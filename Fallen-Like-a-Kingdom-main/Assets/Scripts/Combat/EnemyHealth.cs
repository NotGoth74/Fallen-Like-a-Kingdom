using UnityEngine;

public class EnemyHealth : MonoBehaviour
{
    [Min(1)] public int maxHealth = 3;
    public int CurrentHealth { get; private set; }
    public bool IsAlive { get { return CurrentHealth > 0; } }

    void Awake() { CurrentHealth = maxHealth; }

    public void SetHealthMultiplier(float multiplier)
    {
        int newMax = Mathf.Max(1, Mathf.CeilToInt(3f * multiplier));
        int difference = newMax - maxHealth;
        maxHealth = newMax;
        CurrentHealth = Mathf.Clamp(CurrentHealth + difference, 1, maxHealth);
    }

    public void ConfigureMaxHealth(int maximum)
    {
        maxHealth = Mathf.Max(1, maximum);
        CurrentHealth = maxHealth;
    }

    // Devuelve true solamente cuando este golpe elimina al enemigo.
    public bool TakeDamage(int amount, bool melee = false)
    {
        if (!IsAlive || amount <= 0) return false;
        BossCombat boss = GetComponent<BossCombat>();
        if (boss != null) amount = boss.FilterDamage(amount, melee);
        if (amount <= 0) return false;
        CurrentHealth = Mathf.Max(0, CurrentHealth - amount);
        ModelPresentation visual=GetComponentInChildren<ModelPresentation>();
        if(visual!=null) visual.Hit();
        if (CurrentHealth == 0)
        {
            Destroy(gameObject);
            return true;
        }
        return false;
    }
}
