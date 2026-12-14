using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

// Fallen Like a Kingdom 0.6: municion limitada, pistolas y combo de tres golpes.
// Compatible con PlayerMovement, CameraFollow, GrapplingHook y EnemyHealth 0.5.
[RequireComponent(typeof(CharacterController))]
[RequireComponent(typeof(PlayerHealth))]
public class PlayerCombat : MonoBehaviour
{
    [Header("Pistolas")]
    [Min(1)] public int bulletDamage = 1;
    [Min(1)] public int maxAmmo = 24;
    [Min(0.05f)] public float fireInterval = 0.26f;
    [Min(2f)] public float bulletRange = 26f;
    [Range(0.05f, 0.8f)] public float aimAssistViewportRadius = 0.27f;

    [Header("CQC: combo de tres golpes")]
    [Min(1)] public int meleeDamage = 1;
    [Min(0.5f)] public float meleeRange = 2.4f;
    [Min(0.05f)] public float meleeInterval = 0.32f;
    [Min(0.2f)] public float comboResetSeconds = 1.1f;
    [Min(0f)] public float finisherPush = 3f;

    public int Ammo { get; private set; }
    public bool UnlimitedAmmo { get; set; }
    public int Eliminations { get; private set; }
    public float DamageMultiplier { get; set; } = 1f;
    public float FireIntervalMultiplier { get; set; } = 1f;

    private float nextShot;
    private float nextMelee;
    private float lastMelee = -100f;
    private int comboStep;
    private int gunSide = 1;
    private Transform leftGun;
    private Transform rightGun;
    private bool gunsAttached;
    private PlayerHealth health;
    private RunCardManager cards;
    private NightAbilities abilities;
    private string feedback = "";
    private float feedbackUntil;

    void Awake()
    {
        health = GetComponent<PlayerHealth>();
        cards = GetComponent<RunCardManager>();
        abilities = GetComponent<NightAbilities>();
        Ammo = maxAmmo;
        if (GetComponent<FLAKPixelHUD>() == null)
            gameObject.AddComponent<FLAKPixelHUD>();
        leftGun = BuildGun("Pistola_izquierda", -0.5f);
        rightGun = BuildGun("Pistola_derecha", 0.5f);
    }

    void Update()
    {
        if (cards == null) cards = GetComponent<RunCardManager>();
        if (!gunsAttached) TryAttachGuns();
        if (Time.timeScale == 0f || PauseMenu.IsPaused || PauseMenu.InTitle || (cards != null && cards.IsChoosing)) return;

        Keyboard kb = Keyboard.current;
        Mouse mouse = Mouse.current;
        bool fire = (mouse != null && mouse.leftButton.isPressed) ||
                    (kb != null && kb.jKey.isPressed);
        bool melee = (mouse != null && mouse.rightButton.wasPressedThisFrame) ||
                     (kb != null && kb.fKey.wasPressedThisFrame);
        if (fire && Time.time >= nextShot) Shoot();
        if (melee && Time.time >= nextMelee) Melee();
    }

    Transform BuildGun(string name, float x)
    {
        GameObject pivot = new GameObject(name);
        pivot.transform.SetParent(transform,false);
        pivot.transform.localPosition=new Vector3(x,.6f,.28f);
        // Cuerpo reducido y canion definidos (no dos cajas gigantes en la cintura).
        GunPart(pivot.transform,"Armazon",PrimitiveType.Cube,new Vector3(0f,0f,.08f),new Vector3(.10f,.105f,.24f),new Color(.13f,.15f,.19f));
        GunPart(pivot.transform,"Canon",PrimitiveType.Cylinder,new Vector3(0f,0f,.24f),new Vector3(.028f,.10f,.028f),new Color(.27f,.28f,.31f)).transform.localRotation=Quaternion.Euler(90f,0,0);
        GunPart(pivot.transform,"Empunadura",PrimitiveType.Cube,new Vector3(0f,-.10f,-.01f),new Vector3(.075f,.16f,.08f),new Color(.29f,.20f,.19f));
        return pivot.transform;
    }
    GameObject GunPart(Transform parent,string name,PrimitiveType type,Vector3 pos,Vector3 scale,Color color)
    {
        GameObject part=GameObject.CreatePrimitive(type);
        part.name=name;part.transform.SetParent(parent,false);
        part.transform.localPosition=pos;part.transform.localScale=scale;
        Collider c=part.GetComponent<Collider>();if(c!=null)Destroy(c);
        Renderer r=part.GetComponent<Renderer>();
        if(r!=null){Shader shader=Shader.Find("Universal Render Pipeline/Lit");if(shader==null)shader=Shader.Find("Standard");
            if(shader!=null){Material mat=new Material(shader);mat.color=color;r.material=mat;}}
        return part;
    }
    void TryAttachGuns()
    {
        Transform model=transform.Find("Visual_Night");
        if(model==null)return;
        Transform l=FindBone(model,"HandL"),r=FindBone(model,"HandR");
        if(l==null||r==null)return;
        leftGun.SetParent(l,false);rightGun.SetParent(r,false);
        leftGun.localPosition=new Vector3(0f,-.025f,.055f);
        rightGun.localPosition=new Vector3(0f,-.025f,.055f);
        leftGun.localRotation=Quaternion.Euler(90f,0f,0f);
        rightGun.localRotation=Quaternion.Euler(90f,0f,0f);
        gunsAttached=true;
    }
    Transform FindBone(Transform root,string boneName)
    {
        foreach(Transform t in root.GetComponentsInChildren<Transform>(true))
            if(t.name==boneName)return t;
        return null;
    }

    public void ResetForNewRun()
    {
        Ammo = maxAmmo;
        Eliminations = 0;
        comboStep = 0;
        lastMelee = -100f;
        nextShot = nextMelee = 0f;
        DamageMultiplier = 1f;
        UnlimitedAmmo = false;
        FireIntervalMultiplier = 1f;
        feedback = "";
    }

    public void AddAmmo(int amount)
    {
        maxAmmo = Mathf.Max(1, maxAmmo + amount);
        Ammo = Mathf.Max(0, Ammo + amount);
    }

    void Shoot()
    {
        ModelPresentation presentation=GetComponentInChildren<ModelPresentation>();
        if(presentation!=null) presentation.PlayShoot();
        nextShot = Time.time + fireInterval * Mathf.Max(0.15f, FireIntervalMultiplier);
        if (Ammo <= 0 && !UnlimitedAmmo)
        {
            ShowFeedback("Sin municion: usa CQC (F)");
            return;
        }
        if (!UnlimitedAmmo) Ammo--;
        if (abilities == null) abilities = GetComponent<NightAbilities>();
        if (abilities != null) abilities.BreakStealth();
        Transform gun = gunSide > 0 ? rightGun : leftGun;
        gunSide *= -1;
        Vector3 muzzle = gun.position + transform.forward * 0.35f;
        EnemyHealth target = FindAimTarget();
        Vector3 aimDirection = Camera.main != null ? Camera.main.transform.forward : transform.forward;
        Vector3 end = (Camera.main != null ? Camera.main.transform.position : muzzle) + aimDirection * bulletRange;
        int damage = Mathf.Max(1, Mathf.CeilToInt(bulletDamage * DamageMultiplier));
        if (target != null)
        {
            end = target.transform.position + Vector3.up * 0.45f;
            if (target.TakeDamage(damage)) OnEnemyKilled();
            ShowFeedback("Disparo: -" + damage + " PV");
        }
        else
        {
            // Impacto sobre el escenario desde el centro de la camara.
            Camera cam = Camera.main;
            if (cam != null)
            {
                Ray ray = cam.ViewportPointToRay(new Vector3(.5f,.5f,0));
                RaycastHit hit;
                if (Physics.Raycast(ray, out hit, bulletRange, ~0, QueryTriggerInteraction.Ignore))
                    if (!hit.collider.transform.IsChildOf(transform)) end = hit.point;
            }
            ShowFeedback("Disparo sin objetivo");
        }
        DrawTracer(muzzle, end);
    }

    EnemyHealth FindAimTarget()
    {
        Camera cam = Camera.main;
        EnemyHealth[] enemies = FindObjectsByType<EnemyHealth>(FindObjectsSortMode.None);
        EnemyHealth best = null;
        float bestScore = float.MaxValue;
        Vector3 origin = transform.position + Vector3.up * 0.5f;
        foreach (EnemyHealth enemy in enemies)
        {
            if (enemy == null || !enemy.IsAlive) continue;
            Vector3 aim = enemy.transform.position + Vector3.up * 0.4f;
            float dist = Vector3.Distance(origin, aim);
            if (dist > bulletRange) continue;
            float score = dist;
            if (cam != null)
            {
                Vector3 view = cam.WorldToViewportPoint(aim);
                if (view.z <= 0) continue;
                float offset = Vector2.Distance(new Vector2(view.x, view.y), new Vector2(0.5f, 0.5f));
                if (offset > aimAssistViewportRadius) continue;
                score = offset * 20f + dist * 0.1f;
            }
            else if (Vector3.Dot(transform.forward, (aim - origin).normalized) < 0.25f) continue;

            RaycastHit[] hits = Physics.RaycastAll(origin, (aim - origin).normalized,
                dist + 0.2f, ~0, QueryTriggerInteraction.Collide);
            Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));
            bool visible = false;
            foreach (RaycastHit hit in hits)
            {
                if (hit.collider.transform == transform || hit.collider.transform.IsChildOf(transform)) continue;
                visible = hit.collider.GetComponentInParent<EnemyHealth>() == enemy;
                break;
            }
            if (visible && score < bestScore) { best = enemy; bestScore = score; }
        }
        return best;
    }

    void Melee()
    {
        ModelPresentation presentation=GetComponentInChildren<ModelPresentation>();
        if(presentation!=null) presentation.PlayMelee(comboStep % 3 + 1);
        nextMelee = Time.time + meleeInterval;
        if (abilities == null) abilities = GetComponent<NightAbilities>();
        if (abilities != null) abilities.BreakStealth();
        if (Time.time - lastMelee > comboResetSeconds) comboStep = 0;
        comboStep = comboStep % 3 + 1;
        lastMelee = Time.time;
        int damage = Mathf.Max(1, Mathf.CeilToInt(meleeDamage * DamageMultiplier));
        if (comboStep == 3) damage *= 2;

        Vector3 center = transform.position + Vector3.up * 0.4f + transform.forward * 0.85f;
        Collider[] hits = Physics.OverlapSphere(center, meleeRange, ~0, QueryTriggerInteraction.Collide);
        HashSet<EnemyHealth> processed = new HashSet<EnemyHealth>();
        int count = 0;
        foreach (Collider hit in hits)
        {
            EnemyHealth enemy = hit.GetComponentInParent<EnemyHealth>();
            if (enemy == null || !enemy.IsAlive || !processed.Add(enemy)) continue;
            Vector3 towards = enemy.transform.position - transform.position;
            towards.y = 0f;
            if (towards.sqrMagnitude > 0.01f && Vector3.Dot(transform.forward, towards.normalized) < 0.05f)
                continue;
            if (enemy.TakeDamage(damage, true)) OnEnemyKilled();
            else if (comboStep == 3 && towards.sqrMagnitude > 0.01f)
                enemy.transform.position += towards.normalized * finisherPush * 0.3f;
            count++;
        }
        ShowFeedback("CQC " + comboStep + "/3: " + count + " impacto(s), " + damage + " dano");
    }

    void OnEnemyKilled() { RegisterEnemyKill(); }

    public void RegisterEnemyKill()
    {
        Eliminations++;
        if (abilities == null) abilities = GetComponent<NightAbilities>();
        if (abilities != null) abilities.OnEnemyDefeated();
        if (cards != null) cards.NotifyEnemyDefeated(Eliminations);
    }

    void DrawTracer(Vector3 start, Vector3 end)
    {
        GameObject fx = new GameObject("Disparo_visual");
        LineRenderer line = fx.AddComponent<LineRenderer>();
        line.positionCount = 2;
        line.SetPosition(0, start);
        line.SetPosition(1, end);
        line.startWidth = 0.08f;
        line.endWidth = 0.025f;
        Shader shader = Shader.Find("Sprites/Default");
        if (shader != null) line.material = new Material(shader);
        line.startColor = new Color(1f, 0.9f, 0.4f);
        line.endColor = new Color(1f, 0.45f, 0.3f);
        Destroy(fx, 0.09f);
    }

    void ShowFeedback(string msg) { feedback = msg; feedbackUntil = Time.time + 0.75f; }

    void OnGUI()
    {
        if (PauseMenu.InTitle) return;
        // Vida, municion y estadisticas se muestran mediante FLAKPixelHUD.
        if (Time.time < feedbackUntil)
            GUI.Box(new Rect(Screen.width / 2f - 155, 65, 310, 30), feedback);
        if (!PauseMenu.InTitle) GUI.Label(new Rect(Screen.width / 2f - 7, Screen.height / 2f - 12, 20, 25), "+");
    }
}
