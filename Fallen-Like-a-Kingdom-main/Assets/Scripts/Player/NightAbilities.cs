using UnityEngine;
using UnityEngine.InputSystem;

// Kit 0.7: habilidades exclusivas. No modifica PlayerMovement original.
[RequireComponent(typeof(CharacterController))]
public class NightAbilities : MonoBehaviour
{
    [Header("Wings of Rebellion")]
    public float wingsCooldown = 5f;
    public float wingsImpulse = 9f;
    [Header("Phantom Stealth")]
    public float stealthSeconds = 5f;
    [Header("The Show's Over")]
    public float ultimateSeconds = 8f;
    public float ultimateRadius = 8f;
    public int ultimateBlastDamage = 7;

    public bool HasWings { get; private set; }
    public bool HasStealth { get; private set; }
    public bool HasUltimate { get; private set; }
    public bool IsStealthed { get { return Time.time < stealthUntil; } }
    public bool IsUltimateActive { get { return Time.time < ultimateUntil; } }

    private CharacterController controller;
    private PlayerCombat combat;
    private Renderer[] renderers;
    private bool wasGrounded, usedAirJump, wingsVisual;
    private float wingsReady, boostSpeed, stealthUntil, ultimateUntil;
    private GameObject wingsLeft, wingsRight;
    private float oldDamageMultiplier = 1f;
    private bool oldUnlimitedAmmo;
    private float lastUltimateEnd = -100f;
    private int killsSinceUltimate;

    void Awake()
    {
        controller = GetComponent<CharacterController>();
        combat = GetComponent<PlayerCombat>();
        renderers = GetComponentsInChildren<Renderer>();
        BuildWings();
    }
    void BuildWings()
    {
        wingsLeft = GameObject.CreatePrimitive(PrimitiveType.Cube);
        wingsRight = GameObject.CreatePrimitive(PrimitiveType.Cube);
        wingsLeft.name = "Ala_Arsene_izquierda";
        wingsRight.name = "Ala_Arsene_derecha";
        SetupWing(wingsLeft, -1f); SetupWing(wingsRight, 1f);
        ShowWings(false);
    }
    void SetupWing(GameObject wing, float side)
    {
        wing.transform.SetParent(transform, false);
        wing.transform.localPosition = new Vector3(side * .62f, .65f, -.3f);
        wing.transform.localRotation = Quaternion.Euler(12, 0, side * 32f);
        wing.transform.localScale = new Vector3(.20f, 1.5f, .55f);
        Collider c = wing.GetComponent<Collider>(); if (c != null) Destroy(c);
        Renderer r = wing.GetComponent<Renderer>();
        if (r != null) r.material.color = new Color(.42f, .16f, .75f);
    }
    void ShowWings(bool visible)
    {
        wingsVisual = visible;
        if (wingsLeft != null) wingsLeft.SetActive(visible);
        if (wingsRight != null) wingsRight.SetActive(visible);
    }
    public void UnlockWings() { HasWings = true; }
    public void UnlockStealth() { HasStealth = true; }
    public void UnlockUltimate() { HasUltimate = true; killsSinceUltimate = 0; }

    public void OnEnemyDefeated()
    {
        if (HasStealth && !IsStealthed && Random.value < .35f) stealthUntil = Time.time + stealthSeconds;
        if (HasUltimate && !IsUltimateActive) killsSinceUltimate++;
    }
    public void BreakStealth() { stealthUntil = 0f; }

    public void ResetForNewRun()
    {
        FinishUltimate(false);
        HasWings = HasStealth = HasUltimate = false;
        stealthUntil = ultimateUntil = 0f;
        usedAirJump = false; wingsReady = 0f; boostSpeed = 0f;
        killsSinceUltimate = 0;
        ShowWings(false);
        if (combat != null) { combat.UnlimitedAmmo = false; combat.DamageMultiplier = 1f; }
    }
    void Update()
    {
        if (Time.timeScale == 0f) return;
        bool grounded = controller.isGrounded;
        if (grounded && !wasGrounded)
        {
            usedAirJump = false;
            boostSpeed = 0f;
            if (wingsVisual) { ShowWings(false); wingsReady = Time.time + wingsCooldown; }
        }
        wasGrounded = grounded;

        Keyboard kb = Keyboard.current;
        if (ultimateUntil > 0f && Time.time >= ultimateUntil) FinishUltimate(true);

        if (HasUltimate && !IsUltimateActive && killsSinceUltimate >= 5 && kb != null && kb.gKey.wasPressedThisFrame)
            ActivateUltimate();
    }
    // El controlador principal solicita el salto extra; asi evitamos dos movimientos verticales.
    public bool TryAirJump()
    {
        if (!HasWings || usedAirJump || Time.time < wingsReady || Time.timeScale == 0f) return false;
        usedAirJump = true;
        ShowWings(true);
        return true;
    }
    public void ActivateUltimate()
    {
        if (!HasUltimate || IsUltimateActive || killsSinceUltimate < 5 || combat == null) return;
        killsSinceUltimate = 0;
        oldDamageMultiplier = combat.DamageMultiplier;
        oldUnlimitedAmmo = combat.UnlimitedAmmo;
        combat.DamageMultiplier = oldDamageMultiplier * 2f;
        combat.UnlimitedAmmo = true;
        ultimateUntil = Time.time + ultimateSeconds;
        stealthUntil = 0f;
    }
    void FinishUltimate(bool blast)
    {
        if (ultimateUntil <= 0f) return;
        ultimateUntil = 0f;
        if (combat != null)
        {
            combat.DamageMultiplier = oldDamageMultiplier;
            combat.UnlimitedAmmo = oldUnlimitedAmmo;
        }
        if (!blast) return;
        foreach (EnemyHealth enemy in FindObjectsByType<EnemyHealth>(FindObjectsSortMode.None))
        {
            if (enemy == null || !enemy.IsAlive || Vector3.Distance(transform.position, enemy.transform.position) > ultimateRadius) continue;
            if (enemy.TakeDamage(ultimateBlastDamage) && combat != null) combat.RegisterEnemyKill();
        }
    }
    void OnGUI()
    {
        if (!HasWings && !HasStealth && !HasUltimate) return;
        string message = "Night | ";
        if (HasWings) message += "Alas: " + (wingsVisual ? "ACTIVAS" : Time.time < wingsReady ? Mathf.CeilToInt(wingsReady-Time.time) + "s" : "listas") + " | ";
        if (HasStealth) message += "Sigilo: " + (IsStealthed ? "ACTIVO" : "listo") + " | ";
        if (HasUltimate) message += "Show's Over: " + (IsUltimateActive ? "ACTIVO" : killsSinceUltimate + "/5 bajas, G");
        GUI.Box(new Rect(Screen.width / 2 - 220, Screen.height - 48, 440, 35), message);
    }
}
