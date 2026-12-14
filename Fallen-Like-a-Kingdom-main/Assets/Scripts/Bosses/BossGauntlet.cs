using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// 0.8.3 - Tres jefes diferentes, permutados por partida; sin repeticiones.
// Los FBX de los tres jefes originales se asignan opcionalmente en el Inspector.
// Usa modelos provisionales del roster de AnomaliForge cuando no hay FBX definitivo.
public class BossGauntlet : MonoBehaviour
{
    [Header("References")]
    public ProceduralLevel level;
    public Transform player;
    [Header("Boss prefabs - optional final art")]
    public GameObject kolossosPrefab;
    public GameObject ganonPrefab;
    public GameObject shidoPrefab;
    [Header("Tuning")]
    [Range(1f, 3f)] public float difficultyMultiplier = 1.35f;
    public float intermissionSeconds = 4f;
    public float arenaRadius = 38f;
    [Header("Escala real: Night = 1.20 m")]
    public float kolossosHeight=2.75f;
    public float ganonHeight=3.80f;
    public float shidoHeight=2.25f;
    [Header("Verificacion visual de jefes")]
    [Tooltip("Mantener las capsulas de respaldo hasta confirmar visualmente cada FBX en Unity.")]
    public bool showBossFallback = true;
    public bool IsRunning { get; private set; }
    public bool IsFinished { get; private set; }
    public int DefeatedCount { get; private set; }
    public int DamageTaken { get; private set; }
    public int Score { get; private set; }
    public float ElapsedSeconds { get; private set; }
    public string CurrentBossName { get { return boss != null && DefeatedCount < order.Count ? BossName(order[DefeatedCount]) : ""; } }
    // Audio uses boss identity, not the display name, so renaming cannot break soundtrack.
    public string CurrentBossTrack
    {
        get
        {
            if (!IsRunning || boss == null || DefeatedCount >= order.Count) return "Arena";
            switch (order[DefeatedCount])
            {
                case BossKind.Kolossos: return "Kolossos";
                case BossKind.Ganon: return "Ganon";
                default: return "Shido";
            }
        }
    }
    private float lastArenaRescue = -10f;

    private readonly List<BossKind> order = new List<BossKind>();
    private Transform arena;
    private GameObject boss;
    private EnemyHealth bossHP;
    private Coroutine sequence;
    private float startedAt;
    private bool bossWasSpawned;
    private string banner = "";
    private string results = "";
    private GUIStyle heading, body;
    public enum BossKind { Kolossos, Ganon, Shido }

    void Awake()
    {
        if (level == null) level = GetComponent<ProceduralLevel>();
        if (player == null && level != null) player = level.player;
    }
    public void ResetGauntlet()
    {
        if (sequence != null) { StopCoroutine(sequence); sequence = null; }
        if (arena != null) { arena.gameObject.SetActive(false); Destroy(arena.gameObject); arena = null; }
        IsRunning = false; IsFinished = false; DefeatedCount = 0;
        DamageTaken = 0; Score = 0; ElapsedSeconds = 0;
        boss = null; bossHP = null; bossWasSpawned = false;
        banner = ""; results = "";
        lastArenaRescue = -10f;
        order.Clear();
        order.Add(BossKind.Kolossos); order.Add(BossKind.Ganon); order.Add(BossKind.Shido);
        // Fisher-Yates: every run includes all three bosses in unpredictable order.
        for (int i = order.Count - 1; i > 0; --i)
        {
            int j = UnityEngine.Random.Range(0, i + 1);
            BossKind tmp = order[i]; order[i] = order[j]; order[j] = tmp;
        }
    }
    public void BeginGauntlet()
    {
        if (IsRunning || IsFinished || level == null || player == null) return;
        if (order.Count != 3) ResetGauntlet();
        // Stop any grapple pull before changing areas.
        GrapplingHook hook = player.GetComponent<GrapplingHook>();
        if (hook != null) hook.CancelGrapple();
        BuildArena();
        level.TeleportTo(ArenaPlayerSpawn());
        Debug.Log("[FLAK Arena] Player spawn=" + player.position + " floor height=" + arena.position.y);
        IsRunning = true;
        startedAt = Time.time;
        sequence = StartCoroutine(BossSequence());
    }
    // World-space center is at the TOP of the arena's solid box floor.
    private Vector3 ArenaPlayerSpawn()
    {
        return arena.position + new Vector3(0f, 1.6f, -14f);
    }

    void Update()
    {
        if (!IsRunning || arena == null || player == null) return;
        Vector3 delta = player.position - arena.position;
        bool droppedBelowFloor = delta.y < -1.75f;
        bool outsidePlatform = Mathf.Abs(delta.x) > arenaRadius - 1f || Mathf.Abs(delta.z) > arenaRadius - 1f;
        if ((droppedBelowFloor || outsidePlatform) && Time.time - lastArenaRescue > 1.0f)
        {
            lastArenaRescue = Time.time;
            GrapplingHook hook = player.GetComponent<GrapplingHook>();
            if (hook != null) hook.CancelGrapple();
            level.TeleportTo(ArenaPlayerSpawn());
            Debug.LogWarning("[FLAK Arena] Repositioned player after leaving combat platform.");
        }
    }

    IEnumerator BossSequence()
    {
        for (int index = 0; index < 3; ++index)
        {
            banner = "JEFE " + (index + 1) + "/3  -  " + BossName(order[index]);
            yield return new WaitForSeconds(index == 0 ? 3f : intermissionSeconds);
            if (!IsRunning) yield break;
            SpawnBoss(order[index]);
            bossWasSpawned = true;
            while (IsRunning && bossWasSpawned && boss != null && bossHP != null && bossHP.IsAlive)
            { yield return null; }
            if (!IsRunning) yield break;
            DefeatedCount++;
            banner = BossName(order[index]) + " DERROTADO  (" + DefeatedCount + "/3)";
            boss = null; bossHP = null;
            // Small recovery, not a full heal. All three fights form one endurance challenge.
            PlayerHealth ph = player.GetComponent<PlayerHealth>();
            if (ph != null && index < 2) ph.Heal(2);
            yield return new WaitForSeconds(2f);
        }
        Complete();
    }
    public void RegisterDamageTaken(int amount)
    {
        if (IsRunning && amount > 0) DamageTaken += amount;
    }
    public void PlayerDefeated()
    {
        if (!IsRunning) return;
        ResetGauntlet();
    }
    private void Complete()
    {
        IsRunning = false; IsFinished = true;
        ElapsedSeconds = Mathf.Max(1f, Time.time - (level != null ? level.RunStartedAt : startedAt));
        PlayerCombat combat = player.GetComponent<PlayerCombat>();
        int kills = combat != null ? combat.Eliminations : 0;
        int relics = level != null ? level.Relics : 0;
        int deaths = level != null ? level.Deaths : 0;
        int speedBonus = Mathf.Max(0, 6500 - Mathf.FloorToInt(ElapsedSeconds * 12f));
        Score = Mathf.Max(0, 3 * 3000 + kills * 110 + relics * 400 + speedBonus - DamageTaken * 200 - deaths * 950);
        string grade = Score >= 17500 ? "S" : Score >= 13500 ? "A" : Score >= 10000 ? "B" : "C";
        results = "RANGO " + grade + "    PUNTOS " + Score + "\n" +
                  "JEFES VENCIDOS 3/3  |  BAJAS " + kills + "  |  RELIQUIAS " + relics + "\n" +
                  "TIEMPO " + Mathf.FloorToInt(ElapsedSeconds / 60f) + "m " + Mathf.FloorToInt(ElapsedSeconds % 60f) + "s" +
                  "  |  DAÑO RECIBIDO " + DamageTaken + "  |  MUERTES " + deaths;
        if (level != null) level.CompleteBossVictory();
    }
    private static string BossName(BossKind kind)
    {
        switch (kind)
        {
            case BossKind.Kolossos: return "KOLOSSOS / EL INQUISIDOR";
            case BossKind.Ganon: return "GANON / REY DE LA OSCURIDAD";
            default: return "SAMAEL / SHIDO";
        }
    }
    private void SpawnBoss(BossKind kind)
    {
        Vector3 at = arena.position + new Vector3(0, 0f, 10f);
        float bossHeight = kind == BossKind.Kolossos ? kolossosHeight : kind == BossKind.Ganon ? ganonHeight : shidoHeight;
        boss = GameObject.CreatePrimitive(PrimitiveType.Capsule);
        boss.name = "BOSS_" + kind;
        boss.transform.SetParent(arena, true);
        boss.transform.position = at;
        // Visual cápsula proporcional al jefe, colisión independiente.
        boss.transform.localScale = Vector3.one;
        Renderer capsuleRender=boss.GetComponent<Renderer>();
        capsuleRender.material=MakeMat(kind==BossKind.Ganon?new Color(.33f,.15f,.52f):kind==BossKind.Kolossos?new Color(.18f,.44f,.28f):new Color(.67f,.12f,.22f));
        // La malla Capsule de Unity mide 2 unidades de alto.
        GameObject fallback=GameObject.CreatePrimitive(PrimitiveType.Capsule);
        fallback.name="Visual_respaldo_boss";
        fallback.transform.SetParent(boss.transform,false);
        fallback.transform.localScale=new Vector3(bossHeight*.35f,bossHeight*.5f,bossHeight*.35f);
        fallback.transform.localPosition=new Vector3(0,bossHeight*.5f,0);
        fallback.GetComponent<Renderer>().material=capsuleRender.material;
        GameObject crest=GameObject.CreatePrimitive(PrimitiveType.Sphere);
        crest.name="Marcador_visible_del_jefe";
        crest.transform.SetParent(boss.transform,false);
        crest.transform.localScale=Vector3.one*.34f;
        crest.transform.localPosition=new Vector3(0,bossHeight+.4f,0);
        crest.GetComponent<Renderer>().material=MakeMat(Color.yellow);
        Destroy(crest.GetComponent<Collider>());
        Destroy(fallback.GetComponent<Collider>());
        capsuleRender.enabled=false;
        CapsuleCollider capsule=boss.GetComponent<CapsuleCollider>();
        capsule.height=bossHeight; capsule.radius=Mathf.Max(.48f,bossHeight*.24f); capsule.center=Vector3.up*(bossHeight*.5f);
        Collider c = boss.GetComponent<Collider>(); c.isTrigger = true;
        Rigidbody rb = boss.AddComponent<Rigidbody>(); rb.isKinematic = true; rb.useGravity = false;
        EnemyHealth hp = boss.AddComponent<EnemyHealth>();
        int baseHP = kind == BossKind.Kolossos ? 86 : kind == BossKind.Ganon ? 100 : 76;
        hp.ConfigureMaxHealth(Mathf.RoundToInt(baseHP * difficultyMultiplier));
        bossHP = hp;
        string modelStem=kind==BossKind.Kolossos?"blight_abomination_rigged":
                         kind==BossKind.Ganon?"abyssal_minotaur_rigged":"crimson_remnant_rigged";
        GameObject prefab = kind == BossKind.Kolossos ? kolossosPrefab :
                            kind == BossKind.Ganon ? ganonPrefab : shidoPrefab;
        // Always prefer explicit prefab; otherwise instantiate the dedicated FBX via Resources.
        if(prefab==null) prefab=Resources.Load<GameObject>("FallenModels/"+modelStem);
        if(prefab!=null)
        {
            GameObject visual=Instantiate(prefab,boss.transform);
            visual.name="Rig_"+modelStem;
            visual.transform.localPosition=Vector3.zero;
            visual.transform.localRotation=Quaternion.identity;
            visual.transform.localScale=Vector3.one;
            foreach(Collider col in visual.GetComponentsInChildren<Collider>(true)) col.enabled=false;
            foreach(Rigidbody body in visual.GetComponentsInChildren<Rigidbody>(true)) {body.isKinematic=true;body.useGravity=false;}
            Renderer[] renderers=visual.GetComponentsInChildren<Renderer>(true);
            if(renderers.Length>0)
            {
                Bounds bounds=renderers[0].bounds;
                for(int i=1;i<renderers.Length;i++)bounds.Encapsulate(renderers[i].bounds);
                if(bounds.size.y>.00001f)
                {
                    float ratio=Mathf.Clamp(bossHeight/bounds.size.y,.001f,100f);
                    visual.transform.localScale=Vector3.one*ratio;
                    bounds=renderers[0].bounds;
                    for(int i=1;i<renderers.Length;i++)bounds.Encapsulate(renderers[i].bounds);
                    visual.transform.position+=Vector3.up*(boss.transform.position.y-bounds.min.y);
                }
            }
            // Renderizar FBX solamente si contiene geometria visible real.
            bool hasMeshes=false;
            foreach(Renderer r in renderers) if(r!=null && r.enabled && r.bounds.size.sqrMagnitude>.0001f) {hasMeshes=true;break;}
            if (hasMeshes) fallback.SetActive(showBossFallback);
            else { Destroy(visual); Debug.LogWarning("FBX sin malla visible, se mantiene cápsula para "+kind); }
            if (hasMeshes)
            {
            var bridge=boss.AddComponent<BossAnimationBridge>();
            bridge.Bind(visual,modelStem);
            }
        }
        else Debug.LogWarning("FBX no disponible para "+kind+": cápsula de respaldo activa.");
        BossCombat ai = boss.AddComponent<BossCombat>();
        ai.player = player; ai.kind = kind; ai.maxArenaRadius = arenaRadius - 2f;
        ai.center = arena.position; ai.power = difficultyMultiplier; ai.bossHeight=bossHeight;
        banner = BossName(kind) + " - FASE 1";
    }
    private void BuildArena()
    {
        // Plain, generous square plateau: robust BoxCollider, no cylinder/concave floor issues.
        GameObject g = new GameObject("EXPLANADA_ROCOSA_JEFES");
        arena = g.transform;
        arena.SetParent(transform, true);
        arena.position = new Vector3(0f, 34f, 320f);
        arena.rotation = Quaternion.identity;
        arena.localScale = Vector3.one;

        Material rock = MakeMat(new Color(.34f, .33f, .37f));
        Material border = MakeMat(new Color(.19f, .19f, .23f));
        Material sigil = MakeMat(new Color(.47f, .31f, .61f));

        // Unity Cube is 1 unit tall before scaling. Center -2 + half height 2 = top Y 0.
        GameObject ground = Piece("SUELO_PRINCIPAL_SOLIDO", PrimitiveType.Cube,
            new Vector3(0f, -2f, 0f),
            new Vector3(arenaRadius * 2f, 4f, arenaRadius * 2f), rock);
        BoxCollider groundCollider = ground.GetComponent<BoxCollider>();
        groundCollider.enabled = true;
        groundCollider.isTrigger = false;

        // Four walls entirely at the border; no gaps between segments.
        float edge = arenaRadius - 1.25f;
        float span = arenaRadius * 2f;
        Piece("LIMITE_NORTE", PrimitiveType.Cube,
            new Vector3(0f, 3f, edge), new Vector3(span, 6f, 2.5f), border);
        Piece("LIMITE_SUR", PrimitiveType.Cube,
            new Vector3(0f, 3f, -edge), new Vector3(span, 6f, 2.5f), border);
        Piece("LIMITE_ESTE", PrimitiveType.Cube,
            new Vector3(edge, 3f, 0f), new Vector3(2.5f, 6f, span), border);
        Piece("LIMITE_OESTE", PrimitiveType.Cube,
            new Vector3(-edge, 3f, 0f), new Vector3(2.5f, 6f, span), border);

        // A flat marking that cannot obstruct or bounce the character.
        GameObject mark = Piece("MARCA_CENTRAL", PrimitiveType.Cylinder,
            new Vector3(0f, .025f, 0f), new Vector3(9f, .025f, 9f), sigil);
        Collider markCollider = mark.GetComponent<Collider>();
        if (markCollider != null) markCollider.enabled = false;
        Debug.Log("[FLAK Arena] Solid 76m plateau created at Y=" + arena.position.y);
    }
    private GameObject Piece(string n, PrimitiveType primitive, Vector3 position, Vector3 scale, Material m)
    {
        GameObject g = GameObject.CreatePrimitive(primitive); g.name = n; g.transform.SetParent(arena, false);
        g.transform.localPosition = position; g.transform.localScale = scale;
        g.GetComponent<Renderer>().sharedMaterial = m;
        return g;
    }
    private Material MakeMat(Color color)
    {
        Shader shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null) shader = Shader.Find("Standard");
        Material m = new Material(shader); m.color = color; return m;
    }
    void OnGUI()
    {
        if (PauseMenu.InTitle || (!IsRunning && !IsFinished)) return;
        if (heading == null)
        {
            heading = new GUIStyle(GUI.skin.label) { fontSize = 22, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
            heading.normal.textColor = new Color(1f, .85f, .58f);
            body = new GUIStyle(GUI.skin.label) { fontSize = 17, alignment = TextAnchor.MiddleCenter, wordWrap = true };
            body.normal.textColor = Color.white;
        }
        if (IsRunning)
        {
            Rect panel = new Rect(Screen.width / 2f - 260, 10, 520, 102);
            GUI.Box(panel, "");
            GUI.Label(new Rect(panel.x + 10, panel.y + 5, 500, 32), banner, heading);
            if (bossHP != null)
            {
                float ratio = Mathf.Clamp01(bossHP.CurrentHealth / (float)Mathf.Max(1, bossHP.maxHealth));
                GUI.color = new Color(.16f,.16f,.20f); GUI.DrawTexture(new Rect(panel.x+25,panel.y+50,470,22), Texture2D.whiteTexture);
                GUI.color = ratio <= .5f ? new Color(.93f,.22f,.21f) : new Color(.78f,.23f,.70f);
                GUI.DrawTexture(new Rect(panel.x+25,panel.y+50,470 * ratio,22), Texture2D.whiteTexture);
                GUI.color = Color.white;
                GUI.Label(new Rect(panel.x+10,panel.y+75,500,24), "PV " + bossHP.CurrentHealth + "/" + bossHP.maxHealth + "  |  " + (bossHP.CurrentHealth <= bossHP.maxHealth/2 ? "FASE 2" : "FASE 1"), body);
            }
            else GUI.Label(new Rect(panel.x+10,panel.y+57,500,30), "PREPARATE PARA EL SIGUIENTE COMBATE", body);
        }
        if (IsFinished)
        {
            float w = Mathf.Min(750f, Screen.width - 30f);
            Rect panel = new Rect((Screen.width-w)/2, Screen.height/2f-150f,w,300f);
            GUI.Box(panel, "");
            GUI.Label(new Rect(panel.x+12,panel.y+20,w-24,65), "¡VICTORIA!  /  LOS TRES JEFES DERROTADOS", heading);
            GUI.Label(new Rect(panel.x+25,panel.y+88,w-50,116), results.Replace("\\n", "\n"), body);
            if (GUI.Button(new Rect(panel.x+125,panel.y+222,w-250,55),"NUEVA PARTIDA"))
            {
                Time.timeScale = 1f;
                if (level != null) level.BuildRun();
                Cursor.lockState = CursorLockMode.Locked; Cursor.visible = false;
            }
        }
    }
}
