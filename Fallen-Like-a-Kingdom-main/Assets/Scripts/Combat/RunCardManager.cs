using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

// Fallen Like a Kingdom 0.7: EXP, niveles, cartas limitadas, exclusivas unicas y escala de enemigos.
[RequireComponent(typeof(PlayerCombat))]
[RequireComponent(typeof(PlayerHealth))]
public class RunCardManager : MonoBehaviour
{
    [Header("Experiencia")]
    public int experiencePerKill = 3;
    public int baseXpToLevel = 6;
    public int extraXpPerLevel = 4;
    [Header("Balance")]
    [Range(0f, .3f)] public float exclusiveChancePerSlot = .04f;
    [Min(1)] public int jumpCardLimit = 3;
    [Min(1)] public int fireRateCardLimit = 3;
    [Min(1)] public int cardsPerEnemyIncrease = 5;
    [Range(0f, 1f)] public float enemyIncrease = .15f;
    public bool IsChoosing { get { return choosing; } }
    public void OpenArenaReward() { arenaReward = true; OpenChoice(); }
    public int Level { get { return level; } }
    public int Experience { get { return experience; } }
    public int CardsTaken { get { return cardsTaken; } }
    public float EnemyMultiplier { get { return Mathf.Pow(1f + enemyIncrease, cardsTaken / cardsPerEnemyIncrease); } }
    private int XpNeeded { get { return baseXpToLevel + (level - 1) * extraXpPerLevel; } }

    private PlayerMovement movement;
    private PlayerCombat combat;
    private PlayerHealth health;
    private NightAbilities night;
    private int originalMaxHealth, originalAmmo, originalBulletDamage, originalMeleeDamage;
    private float originalMoveSpeed, originalRunSpeed, originalJumpHeight, originalFireInterval;
    private int level = 1, experience, cardsTaken, pendingRewards;
    private int jumpCards, fireRateCards;
    private readonly HashSet<int> exclusiveTaken = new HashSet<int>();
    private bool choosing;
    private bool arenaReward;
    private float previousTimeScale = 1f;
    private readonly List<int> offered = new List<int>();

    private readonly string[] names = {
        "FUERZA CRECIENTE", "PASO LIGERO", "CORAZON RESISTENTE", "SALTO ELEVADO",
        "CARGADOR AMPLIADO", "GOLPE REFORZADO", "CADENCIA FANTASMAL", "PRIMEROS AUXILIOS",
        "WINGS OF REBELLION", "PHANTOM STEALTH", "THE SHOW'S OVER"
    };
    private readonly string[] descriptions = {
        "+1 de dano con pistolas", "+15% velocidad", "+2 de vida maxima y recupera 2 PV",
        "+5% de altura de salto (maximo 3)", "+8 balas disponibles",
        "+1 de dano cuerpo a cuerpo", "+5% cadencia (maximo 3)", "Recupera 3 puntos de vida",
        "Salto extra con alas de Arsene; 5s de espera al aterrizar",
        "35% de invisibilidad durante 5s tras eliminar un enemigo",
        "G: 8s doble dano y balas infinitas; explosion final; requiere 5 bajas"
    };
    private readonly string[] rarity = {
        "RARA", "COMUN", "RARA", "COMUN", "COMUN", "RARA", "COMUN", "COMUN",
        "EXCLUSIVA", "EXCLUSIVA", "EXCLUSIVA"
    };

    private GUIStyle titleStyle, subtitleStyle, cardTitleStyle, cardDescriptionStyle;
    private GUIStyle rarityStyle, buttonStyle, hintStyle, smallButtonStyle;
    private Texture2D buttonBackground, buttonHover;
    private const float UiWidth = 1280f;
    private const float UiHeight = 720f;

    void Awake()
    {
        movement = GetComponent<PlayerMovement>();
        combat = GetComponent<PlayerCombat>();
        health = GetComponent<PlayerHealth>();
        night = GetComponent<NightAbilities>();
        originalMoveSpeed = movement != null ? movement.moveSpeed : 5f;
        originalRunSpeed = movement != null ? movement.runSpeed : 8f;
        originalJumpHeight = movement != null ? movement.jumpHeight : 2f;
        originalMaxHealth = health.maxHealth;
        originalAmmo = combat.maxAmmo;
        originalBulletDamage = combat.bulletDamage;
        originalMeleeDamage = combat.meleeDamage;
        originalFireInterval = combat.fireInterval;
    }
    public void BeginNewRun()
    {
        CloseChoice();
        if (movement != null)
        {
            movement.moveSpeed = originalMoveSpeed;
            movement.runSpeed = originalRunSpeed;
            movement.jumpHeight = originalJumpHeight;
        }
        combat.bulletDamage = originalBulletDamage;
        combat.meleeDamage = originalMeleeDamage;
        combat.fireInterval = originalFireInterval;
        combat.maxAmmo = originalAmmo;
        combat.ResetForNewRun();
        health.SetMaxHealthForNewRun(originalMaxHealth);
        if (night == null) night = GetComponent<NightAbilities>();
        if (night != null) night.ResetForNewRun();
        level = 1; experience = 0; cardsTaken = 0; pendingRewards = 0; arenaReward = false;
        jumpCards = 0; fireRateCards = 0; exclusiveTaken.Clear();
    }
    public void NotifyEnemyDefeated(int totalKills) { AddExperience(experiencePerKill); }
    public void AddExperience(int amount)
    {
        if (amount <= 0) return;
        experience += amount;
        int safety = 0;
        while (experience >= XpNeeded && safety++ < 50)
        {
            experience -= XpNeeded;
            level++;
            pendingRewards++;
        }
        TryOpenPending();
    }
    void TryOpenPending()
    {
        if (choosing || PauseMenu.IsPaused || pendingRewards <= 0) return;
        pendingRewards--;
        OpenChoice();
    }
    void Update()
    {
        if (PauseMenu.IsPaused) return;
        Keyboard kb = Keyboard.current;
        if (kb == null) return;
        if (!choosing)
        {
            var enie = kb.FindKeyOnCurrentKeyboardLayout("ñ");
            if (enie != null && enie.wasPressedThisFrame) OpenChoice();
            if (!choosing) TryOpenPending();
            return;
        }
        if (kb.digit1Key.wasPressedThisFrame || kb.numpad1Key.wasPressedThisFrame) Choose(0);
        else if (kb.digit2Key.wasPressedThisFrame || kb.numpad2Key.wasPressedThisFrame) Choose(1);
        else if (kb.digit3Key.wasPressedThisFrame || kb.numpad3Key.wasPressedThisFrame) Choose(2);
    }
    private bool Available(int id)
    {
        if (id == 3 && jumpCards >= jumpCardLimit) return false;
        if (id == 6 && fireRateCards >= fireRateCardLimit) return false;
        if (id >= 8 && (exclusiveTaken.Contains(id) || night == null)) return false;
        return true;
    }
    public void OpenChoice()
    {
        if (choosing || PauseMenu.IsPaused || PauseMenu.InTitle) return;
        offered.Clear();
        List<int> commons = new List<int>(), exclusives = new List<int>();
        for (int id = 0; id < names.Length; id++)
        {
            if (!Available(id)) continue;
            if (id >= 8) exclusives.Add(id); else commons.Add(id);
        }
        for (int slot = 0; slot < 3; slot++)
        {
            if (arenaReward && exclusives.Count > 0)
            {
                int special = Random.Range(0, exclusives.Count);
                offered.Add(exclusives[special]); exclusives.RemoveAt(special);
                continue;
            }
            bool rollExclusive = exclusives.Count > 0 && Random.value < exclusiveChancePerSlot;
            List<int> pool = rollExclusive ? exclusives : commons;
            if (pool.Count == 0) pool = exclusives;
            if (pool.Count == 0) break;
            int choice = Random.Range(0, pool.Count);
            offered.Add(pool[choice]);
            pool.RemoveAt(choice);
        }
        if (offered.Count == 0) return;
        choosing = true;
        previousTimeScale = Time.timeScale;
        Time.timeScale = 0f;
        Cursor.lockState = CursorLockMode.None; Cursor.visible = true;
    }
    void Choose(int slot)
    {
        if (!choosing || slot < 0 || slot >= offered.Count) return;
        int id = offered[slot];
        switch (id)
        {
            case 0: combat.bulletDamage += 1; break;
            case 1: if (movement != null) { movement.moveSpeed *= 1.15f; movement.runSpeed *= 1.15f; } break;
            case 2: health.IncreaseMaxHealth(2); break;
            case 3: if (movement != null) { movement.jumpHeight *= 1.05f; jumpCards++; } break;
            case 4: combat.AddAmmo(8); break;
            case 5: combat.meleeDamage += 1; break;
            case 6: combat.FireIntervalMultiplier *= .95f; fireRateCards++; break;
            case 7: health.Heal(3); break;
            case 8: night.UnlockWings(); exclusiveTaken.Add(id); break;
            case 9: night.UnlockStealth(); exclusiveTaken.Add(id); break;
            case 10: night.UnlockUltimate(); exclusiveTaken.Add(id); break;
        }
        cardsTaken++;
        arenaReward = false;
        Debug.Log("Carta elegida: " + names[id] + " | Cartas: " + cardsTaken + " | Enemigos x" + EnemyMultiplier.ToString("F2"));
        UpdateEnemies();
        CloseChoice();
        TryOpenPending();
    }
    void UpdateEnemies()
    {
        foreach (CombatEnemy enemy in FindObjectsByType<CombatEnemy>(FindObjectsSortMode.None))
            if (enemy != null) enemy.SetDifficulty(EnemyMultiplier);
        foreach (FlyingEnemy enemy in FindObjectsByType<FlyingEnemy>(FindObjectsSortMode.None))
            if (enemy != null) enemy.SetDifficulty(EnemyMultiplier);
    }
    void CloseChoice()
    {
        if (choosing)
        {
            Time.timeScale = previousTimeScale;
            if (!PauseMenu.IsPaused && !PauseMenu.InTitle) { Cursor.lockState = CursorLockMode.Locked; Cursor.visible = false; }
        }
        choosing = false;
        offered.Clear();
        arenaReward = false;
    }
    void OnDisable() { CloseChoice(); }
    void OnDestroy()
    {
        if (buttonBackground != null) Destroy(buttonBackground);
        if (buttonHover != null) Destroy(buttonHover);
    }

    private static Texture2D Solid(Color color)
    {
        Texture2D t = new Texture2D(1, 1);
        t.SetPixel(0, 0, color);
        t.Apply();
        return t;
    }

    private static GUIStyle TextStyle(int size, Color color, bool bold = false, TextAnchor anchor = TextAnchor.MiddleCenter)
    {
        GUIStyle style = new GUIStyle(GUI.skin.label);
        style.fontSize = size;
        style.fontStyle = bold ? FontStyle.Bold : FontStyle.Normal;
        style.alignment = anchor;
        style.wordWrap = true;
        style.normal.textColor = color;
        return style;
    }

    private void BuildStyles()
    {
        titleStyle = TextStyle(38, new Color(1f, 0.88f, 0.55f), true);
        subtitleStyle = TextStyle(18, new Color(0.82f, 0.84f, 0.94f));
        cardTitleStyle = TextStyle(24, Color.white, true);
        cardDescriptionStyle = TextStyle(19, new Color(0.87f, 0.88f, 0.96f));
        rarityStyle = TextStyle(17, new Color(0.96f, 0.83f, 0.5f), true);
        hintStyle = TextStyle(16, Color.white);
        buttonBackground = Solid(new Color(0.27f, 0.19f, 0.48f));
        buttonHover = Solid(new Color(0.40f, 0.28f, 0.65f));
        buttonStyle = new GUIStyle(GUI.skin.button);
        buttonStyle.fontSize = 20;
        buttonStyle.fontStyle = FontStyle.Bold;
        buttonStyle.normal.textColor = Color.white;
        buttonStyle.hover.textColor = Color.white;
        buttonStyle.active.textColor = Color.white;
        buttonStyle.normal.background = buttonBackground;
        buttonStyle.hover.background = buttonHover;
        buttonStyle.active.background = buttonHover;
        smallButtonStyle = new GUIStyle(buttonStyle);
        smallButtonStyle.fontSize = 17;
    }

    private void Fill(Rect rect, Color color)
    {
        Color old = GUI.color;
        GUI.color = color;
        GUI.DrawTexture(rect, Texture2D.whiteTexture);
        GUI.color = old;
    }

    void OnGUI()
    {
        if (titleStyle == null) BuildStyles();
        Matrix4x4 saved = GUI.matrix;
        GUI.matrix = Matrix4x4.Scale(new Vector3(Screen.width / UiWidth, Screen.height / UiHeight, 1f));

        if (PauseMenu.InTitle) { GUI.matrix = saved; return; }
        if (!choosing)
        {
            if (!PauseMenu.IsPaused)
            {
                if (GUI.Button(new Rect(UiWidth - 338, 14, 162, 48), "CARTAS (PRUEBA)", smallButtonStyle))
                    OpenChoice();
                GUI.Label(new Rect(12, UiHeight - 148, 480, 26),
                    "Nivel " + level + " | XP " + experience + "/" + XpNeeded + " | Cartas: " + cardsTaken, hintStyle);
            }
            GUI.matrix = saved;
            return;
        }

        Fill(new Rect(0, 0, UiWidth, UiHeight), new Color(0.035f, 0.035f, 0.075f, 0.92f));
        GUI.Label(new Rect(140, 49, 1000, 65), "ELIGE TU RECOMPENSA", titleStyle);
        GUI.Label(new Rect(210, 116, 860, 40), "El mundo se detiene mientras eliges una carta", subtitleStyle);
        GUI.Label(new Rect(310, 165, 660, 24), "Haz clic en ELEGIR o pulsa 1, 2 o 3", subtitleStyle);

        const float x0 = 68f;
        const float gap = 22f;
        const float cardWidth = 366f;
        const float y = 225f;
        const float cardHeight = 373f;
        Color[] palette = {
            new Color(0.38f, 0.40f, 0.51f),
            new Color(0.32f, 0.58f, 0.74f),
            new Color(0.59f, 0.36f, 0.76f)
        };
        for (int i = 0; i < offered.Count; i++)
        {
            int id = offered[i];
            float x = x0 + i * (cardWidth + gap);
            Color accent = rarity[id] == "EXCLUSIVA" ? new Color(0.92f, .65f, .25f) : rarity[id] == "EPICA" ? palette[2] : rarity[id] == "RARA" ? palette[1] : palette[0];
            Fill(new Rect(x - 3f, y - 3f, cardWidth + 6, cardHeight + 6), accent);
            Fill(new Rect(x, y, cardWidth, cardHeight), new Color(0.115f, 0.12f, 0.21f));
            Fill(new Rect(x, y, cardWidth, 10), accent);
            GUI.Label(new Rect(x + 12, y + 28, cardWidth - 24, 32), rarity[id], rarityStyle);
            GUI.Label(new Rect(x + 19, y + 81, cardWidth - 38, 86), names[id], cardTitleStyle);
            GUI.Label(new Rect(x + 32, y + 173, cardWidth - 64, 91), descriptions[id], cardDescriptionStyle);
            if (GUI.Button(new Rect(x + 37, y + 289, cardWidth - 74, 60),
                "ELEGIR  [" + (i + 1) + "]", buttonStyle)) Choose(i);
        }
        GUI.Label(new Rect(120, 639, 1040, 35),
            "Las cartas exclusivas de Night solo pueden obtenerse una vez por partida.", hintStyle);
        GUI.matrix = saved;
    }
}
