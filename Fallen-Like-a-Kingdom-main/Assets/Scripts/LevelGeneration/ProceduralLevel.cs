using UnityEngine;
using UnityEngine.InputSystem;

// Demo jugable: ciudadelas verticales con caminos de piedra, patios, ruinas, desvíos,
// vegetacion y arena de oleadas. Generacion parametrica reproducible con semilla.
public class ProceduralLevel : MonoBehaviour
{
    [Header("Referencia de escena")] public Transform player;
    [Header("Generacion")] [Range(4,10)] public int roomCount=6;
    public int seed=0;
    [Header("Modelos opcionales (arrastrar FBX o prefabs desde Assets)")]
    public GameObject nightVisualPrefab;
    public GameObject sentinelVisualPrefab;
    public GameObject flyingVisualPrefab;
    [Header("Reglas")] public int relicsRequired=2;
    public float fallLimit=-12f;
    public int Relics { get; private set; }
    public int Deaths { get; private set; }
    public bool Won { get; private set; }
    public float RunStartedAt { get; private set; }
    private BossGauntlet bossGauntlet;
    public BossGauntlet Bosses { get { return bossGauntlet; } }
    private Transform root;
    private CharacterController controller;
    private PlayerMovement movement;
    private Material stone,darkStone,moss,purple,gold,red,cyan,wood,leaf,blue;
    private int currentSeed;
    public int CurrentSeed { get { return currentSeed; } }
    public void SetSeedForNextRun(int value) { seed=value; }
    public void ResumeCheckpoint(int savedSeed,int savedRelics, Vector3 savedPosition)
    {
        seed=savedSeed; BuildRun();
        Relics=Mathf.Clamp(savedRelics,0,relicsRequired);
        TeleportTo(savedPosition);
        notice="CONTINUAR: punto de exploracion restaurado. Arena y mejoras de combate se reinician";
    }
    private float startRunSpeed,startJumpHeight;
    private string notice="Recorre las ruinas";
    private readonly float[] xOffset={0f,4f,-7f,8f,-4f,5f,0f,-7f,5f,0f};
    private readonly float[] elevation={0f,2f,4f,1f,5f,3f,7f,5f,8f,6f};
    private const float LENGTH=28f;
    private int groundModelIndex;
    private int flyingModelIndex;
    private static readonly string[] GroundModels={
        "shard_sentinel_rigged","halberd_anomaly_rigged","spine_reaver_rigged",
        "obelisk_warden_rigged","prism_wraith_rigged"};
    private static readonly string[] BossModels={
        "abyssal_minotaur_rigged","crimson_remnant_rigged","blight_abomination_rigged"};


    void Start()
    {
        if (player==null) { Debug.LogError("ProceduralLevel: asigna Player en Inspector"); enabled=false; return; }
        controller=player.GetComponent<CharacterController>();
        movement=player.GetComponent<PlayerMovement>();
        if (controller==null) { Debug.LogError("Falta CharacterController en Player"); enabled=false; return; }
        // Night mide 1.20 m: colision coherente con el modelo y los ataques de jefes.
        controller.height=1.20f; controller.radius=.33f; controller.center=Vector3.up*.60f;
        if (player.GetComponent<NightAbilities>()==null) player.gameObject.AddComponent<NightAbilities>();
        // Prioriza el FBX de Night incluido en Resources; conserva el prefab opcional como respaldo.
        bool attachedNight = ModelVisualFactory.Attach("Night3d",player,"Visual_Night",true);
        if (!attachedNight && nightVisualPrefab != null)
        {
            AttachVisual(nightVisualPrefab,player,"Visual_Night",Vector3.zero);
            attachedNight=true;
        }
        if(attachedNight)
        {
            Transform nightModel=player.Find("Visual_Night");
            if(nightModel!=null && nightModel.GetComponent<NightAppearance>()==null) nightModel.gameObject.AddComponent<NightAppearance>();
            Renderer placeholder=player.GetComponent<Renderer>();
            if(placeholder!=null) placeholder.enabled=false;
        }
        if (movement!=null) { startRunSpeed=movement.runSpeed; startJumpHeight=movement.jumpHeight; }
        bossGauntlet = GetComponent<BossGauntlet>();
        if (bossGauntlet == null) bossGauntlet = gameObject.AddComponent<BossGauntlet>();
        bossGauntlet.level = this; bossGauntlet.player = player;
        if(GetComponent<FLAKMusicDirector>()==null)gameObject.AddComponent<FLAKMusicDirector>();
        BuildRun();
    }
    void Update()
    {
        if (Time.timeScale==0f || PauseMenu.IsPaused || PauseMenu.InTitle) return;
        if (player!=null && player.position.y<fallLimit) ResetPlayer();
        Keyboard kb=Keyboard.current;
        if (kb!=null && kb.rKey.wasPressedThisFrame) BuildRun();
    }
    Vector3 Center(int index) { return new Vector3(xOffset[index],elevation[index],index*LENGTH); }
    public void BuildRun()
    {
        if (player==null) return;
        GrapplingHook hook=player.GetComponent<GrapplingHook>();
        if (hook!=null) hook.CancelGrapple();
        if (root!=null) { root.gameObject.SetActive(false); Destroy(root.gameObject); }
        if (movement!=null) { movement.runSpeed=startRunSpeed; movement.jumpHeight=startJumpHeight; movement.ResetVelocity(); }
        RunCardManager cards=player.GetComponent<RunCardManager>();
        if (cards!=null) cards.BeginNewRun();
        NightAbilities night=player.GetComponent<NightAbilities>();
        if (night!=null) night.ResetForNewRun();
        Relics=0; Won=false; RunStartedAt=Time.time; groundModelIndex=0; flyingModelIndex=0;
        if (bossGauntlet == null) bossGauntlet = GetComponent<BossGauntlet>();
        // Reset gauntlet before destroying the old procedural stage.
        if (bossGauntlet != null) bossGauntlet.ResetGauntlet();
        notice="TUTORIAL: recoge 2 reliquias y supera 3 oleadas para activar el portal";
        currentSeed=seed==0?System.Environment.TickCount:seed;
        Random.InitState(currentSeed);
        Materials();
        root=new GameObject("MUNDO_GENERADO__SEMILLA_"+currentSeed).transform;
        root.SetParent(transform,false);
        for (int i=0;i<roomCount;i++)
        {
            Vector3 center=Center(i);
            Transform district=NewGroup("Distrito_"+(i+1)+"_"+ (i%3==0?"Patio":"Ruinas"),root,center);
            bool arena=(i==3);
            float width=arena?26f:(i%2==0?24f:21f);
            float length=arena?26f:22f;
            Cube("Patio_rocoso",district,new Vector3(0,-.7f,0),new Vector3(width,1.4f,length),stone);
            Cube("Capa_musgo",district,new Vector3(-width*.2f,.015f,2f),new Vector3(width*.42f,.025f,length*.52f),moss);
            Decorate(district,width,length,i);
            Anchor(district,new Vector3(1,3f,-3f),new Vector3(1,1.1f,-3f),"Anclaje_distrito_"+i);
            if (i==0)
            {
                Cube("Altar_partida",district,new Vector3(-6,.35f,-6f),new Vector3(3,.7f,3),purple);
                notice="TUTORIAL: C para escalar; Q/E gancho. Busca 2 reliquias";
            }
            else if (i==roomCount-1) Portal(district);
            else if (arena)
            {
                Cube("Anillo_arena_1",district,new Vector3(-11f,.7f,0),new Vector3(2f,1.4f,16f),darkStone);
                Cube("Anillo_arena_2",district,new Vector3(11f,.7f,0),new Vector3(2f,1.4f,16f),darkStone);
                GameObject arenaObj=new GameObject("Arena_de_oleadas");
                arenaObj.transform.SetParent(district,false);
                WaveArenaManager arenaManager=arenaObj.AddComponent<WaveArenaManager>();
                arenaManager.player=player; arenaManager.level=this; arenaManager.triggerRadius=10f;
            }
            else
            {
                // Multiples tipos de desafio en una misma ciudadela, sin pasillo lineal.
                if (i%2==0) Tower(district,i);
                else RuinedCourtyard(district,i);
                if (i%2==1) SpawnGroundEnemy(district.TransformPoint(new Vector3(4f,1f,3f)),false);
                if (i%3==1) SpawnFlyingEnemy(district.TransformPoint(new Vector3(-4f,5f,1f)),i%2==0);
                CreateXp(district,new Vector3(-3,1.1f,2f));
                if (i%2==1) CreateRelic(district,new Vector3(4,1.25f,-2f));
            }
            if (i>0 && i<roomCount-1) Branch(district,i);
            if (i<roomCount-1) Connect(center,Center(i+1),i);
        }
        DecorateSky();
        RenderSettings.fog=true;
        RenderSettings.fogColor=new Color(.22f,.20f,.33f);
        RenderSettings.fogMode=FogMode.Linear;
        RenderSettings.fogStartDistance=52f;
        RenderSettings.fogEndDistance=190f;
        Teleport(Center(0)+new Vector3(0,1f,-3f));
        Debug.Log("FLAK DEMO: ciudadelas y rutas verticales. Semilla " + currentSeed);
    }
    Transform NewGroup(string label,Transform parent,Vector3 position)
    {
        GameObject go=new GameObject(label); go.transform.SetParent(parent,false); go.transform.localPosition=position; return go.transform;
    }
    void Connect(Vector3 a,Vector3 b,int index)
    {
        Transform route=NewGroup("Ruta_entre_ciudadelas_"+index,root,Vector3.zero);
        // Travesia de dos opciones: piedras centrales y lateral mas exigente con anclajes.
        for (int i=1;i<=3;i++)
        {
            float t=i/4f;
            Vector3 v=Vector3.Lerp(a,b,t);
            v.x+=(i==2 ? (index%2==0?2.2f:-2.2f):0f);
            Cube("Paso_derrumbado_"+i,route,v+Vector3.down*.35f,new Vector3(6.6f,.7f,6.2f),i==2?moss:stone);
            if (i==2)
            {
                Anchor(route,v+Vector3.up*2.8f,v+Vector3.up*1.1f,"Anclaje_entre_pasos_"+index);
                Cube("Muro_bajo_para_saltar",route,v+new Vector3(-2f,.55f,1.7f),new Vector3(1.8f,1.1f,.8f),darkStone);
            }
        }
        // Segundo camino lateral: puentes de ruina en distintos niveles.
        float sign=index%2==0?-1f:1f;
        for (int i=1;i<=2;i++)
        {
            float t=i/3f;
            Vector3 v=Vector3.Lerp(a,b,t)+Vector3.right*(sign*10f);
            v.y+=i==1?1.4f:.9f;
            Cube("Desvio_puente_"+i,route,v+Vector3.down*.3f,new Vector3(7f,.6f,8f),darkStone);
            Anchor(route,v+Vector3.up*3f,v+Vector3.up*1.1f,"Anclaje_puente_"+index+"_"+i);
        }
    }
    void Branch(Transform main,int index)
    {
        int side=index%2==0?-1:1;
        Transform branch=NewGroup("Templo_lateral_"+index,root,main.position+new Vector3(side*19f,2f,4f));
        Cube("Suelo_templo_oculto",branch,new Vector3(0,-.6f,0),new Vector3(11f,1.2f,12f),stone);
        for(int i=0;i<4;i++)
        {
            Vector3 p=new Vector3(i%2==0?-4f:4f,2f,i<2?-4f:4f);
            Column(branch,p,4f);
        }
        CreateRelic(branch,new Vector3(0,1.2f,0));
        CreateXp(branch,new Vector3(2f,1.1f,2f));
        Anchor(branch,new Vector3(0,3f,-3f),new Vector3(0,1f,-3f),"Anclaje_santuario_"+index);
        if(index%2==0) SpawnFlyingEnemy(branch.TransformPoint(new Vector3(0,4f,0)),true);
    }
    void Tower(Transform group,int index)
    {
        Vector3 side=new Vector3(-6f,0,3f);
        Cube("Terraza_inferior",group,side+new Vector3(0,.9f,0),new Vector3(7f,1.8f,8f),moss);
        Cube("Bastion_superior",group,side+new Vector3(3f,3.2f,3.5f),new Vector3(6f,.8f,6f),stone);
        Climb(group,side+new Vector3(2f,1.7f,2f),new Vector3(0,4f,2f));
        Anchor(group,new Vector3(-3f,6f,5f),new Vector3(-3f,4.65f,5f),"Anclaje_torre_"+index);
        CreateXp(group,new Vector3(-3f,5f,5f));
    }
    void RuinedCourtyard(Transform group,int index)
    {
        Cube("Arco_roto_pilar_1",group,new Vector3(-6,2f,5),new Vector3(1.2f,4f,1.2f),darkStone);
        Cube("Arco_roto_pilar_2",group,new Vector3(6,2f,5),new Vector3(1.2f,4f,1.2f),darkStone);
        Cube("Pasarela_elevada",group,new Vector3(0,4.3f,5),new Vector3(14f,.8f,4f),stone);
        Cube("Escalinata_1",group,new Vector3(-7f,.4f,0),new Vector3(3f,.8f,3f),moss);
        Cube("Escalinata_2",group,new Vector3(-7f,1.2f,2.5f),new Vector3(3f,.8f,3f),moss);
        Climb(group,new Vector3(6f,1.4f,4f),new Vector3(0,4.4f,2f));
        Anchor(group,new Vector3(0,7.3f,5f),new Vector3(0,5.3f,5f),"Anclaje_pasarela_"+index);
        CreateXp(group,new Vector3(0,5.5f,5f));
    }
    void Climb(Transform group,Vector3 location,Vector3 localTop)
    {
        GameObject ladder=new GameObject("Grieta_escalable_C");
        ladder.transform.SetParent(group,false); ladder.transform.localPosition=location;
        BoxCollider box=ladder.AddComponent<BoxCollider>(); box.isTrigger=true; box.size=new Vector3(3.5f,5f,3.5f);
        ClimbableSurface climb=ladder.AddComponent<ClimbableSurface>(); climb.topDestination=localTop;
        for(int i=0;i<5;i++) Cube("Peldaño_piedra_"+i,group,location+new Vector3(0,-1.1f+i*.62f,.5f),new Vector3(1.3f,.15f,.3f),wood);
    }
    void Decorate(Transform d,float width,float length,int index)
    {
        // Arquitectura irregular, sin cerrar el corredor central para no bloquear al jugador.
        int columns=Random.Range(5,10);
        for(int i=0;i<columns;i++)
        {
            float x=(i%2==0?-1f:1f)*Random.Range(width*.31f,width*.46f);
            float z=Random.Range(-length*.45f,length*.45f);
            float h=Random.Range(2.2f,7.5f);
            Column(d,new Vector3(x,h*.5f,z),h);
            if(i%2==0) Cube("Capitel_tallado",d,new Vector3(x,h+.1f,z),new Vector3(1.7f,.3f,1.7f),moss);
        }
        for(int i=0;i<8;i++)
        {
            float x=Random.Range(-width*.44f,width*.44f), z=Random.Range(-length*.44f,length*.44f);
            if(Mathf.Abs(x)<3f && Mathf.Abs(z)<5f) continue;
            Vegetation(d,new Vector3(x,.05f,z),i);
        }
        if(index%3==0)
        {
            Cube("Muro_ruinoso_izquierdo",d,new Vector3(-width*.48f,1.6f,0),new Vector3(.6f,3.2f,8f),darkStone);
            Cube("Muro_ruinoso_derecho",d,new Vector3(width*.48f,1.25f,2),new Vector3(.6f,2.5f,6f),darkStone);
        }
    }
    void Column(Transform parent,Vector3 pos,float h)
    {
        GameObject p=Primitive("Columna_quebrada",PrimitiveType.Cylinder,parent,pos,new Vector3(.75f,h*.5f,.75f),darkStone);
        p.transform.localRotation=Quaternion.Euler(0,Random.Range(0,180),Random.Range(-5f,5f));
    }
    void Vegetation(Transform p,Vector3 pos,int number)
    {
        GameObject root1=Primitive("Raiz_enredadera_"+number,PrimitiveType.Cylinder,p,pos+Vector3.up*.35f,new Vector3(.15f,.55f,.15f),wood);
        root1.transform.localRotation=Quaternion.Euler(Random.Range(-30,30),0,Random.Range(-30,30));
        GameObject leaves=Primitive("Musgo_y_hojas",PrimitiveType.Sphere,p,pos+new Vector3(0,.65f,0),
            new Vector3(Random.Range(.6f,1.4f),Random.Range(.4f,.9f),Random.Range(.6f,1.4f)),leaf);
        Collider c=leaves.GetComponent<Collider>(); if(c!=null) c.enabled=false;
        Collider r=root1.GetComponent<Collider>(); if(r!=null) r.enabled=false;
    }
    void Anchor(Transform parent,Vector3 localVisual,Vector3 localLanding,string name)
    {
        GameObject go=Primitive(name,PrimitiveType.Sphere,parent,localVisual,new Vector3(.75f,.75f,.75f),cyan);
        Destroy(go.GetComponent<Collider>());
        Transform landing=NewGroup("Destino_gancho",parent,localLanding);
        go.AddComponent<GrappleAnchor>().landingPoint=landing;
    }
    EnemyHealth SpawnGroundEnemy(Vector3 world,bool elite)
    {
        GameObject go=Primitive("Centinela"+(elite?"_ELITE":""),PrimitiveType.Capsule,root,Vector3.zero,new Vector3(.9f,1f,.9f),elite?purple:red);
        go.transform.position=world;
        go.GetComponent<Collider>().isTrigger=true;
        Rigidbody rb=go.AddComponent<Rigidbody>(); rb.isKinematic=true; rb.useGravity=false;
        EnemyHealth hp=go.AddComponent<EnemyHealth>();
        string archetype=elite?BossModels[(groundModelIndex/5)%BossModels.Length]
            :GroundModels[groundModelIndex++%GroundModels.Length];
        // Demo estable: cápsulas visibles. Los FBX defectuosos no se instancian.
        // Mantiene intactos IA, combate, puntuación y colisiones.
        Renderer bodyRenderer=go.GetComponent<Renderer>();
        bodyRenderer.enabled=true;
        Color[] palette={new Color(.92f,.25f,.34f),new Color(.87f,.55f,.18f),new Color(.72f,.25f,.78f),new Color(.22f,.67f,.69f),new Color(.82f,.35f,.52f)};
        bodyRenderer.material=Mat(elite?new Color(.65f,.20f,.82f):palette[(groundModelIndex-1+palette.Length)%palette.Length]);
        EnemyVisualMarker.Show(go,elite?"ELITE":"CENTINELA",elite);
        CombatEnemy ai=go.AddComponent<CombatEnemy>(); ai.player=player;
        ai.moveSpeed=elite?6.4f:4.6f;
        ai.detectRange=elite?22f:15f;
        ai.homeRadius=elite?42f:30f;
        RunCardManager cards=player.GetComponent<RunCardManager>();
        if(cards!=null) ai.SetDifficulty((elite?1.8f:1f)*cards.EnemyMultiplier);
        return hp;
    }
    public EnemyHealth SpawnArenaEnemy(Vector3 world,bool elite) { return SpawnGroundEnemy(world,elite); }
    public EnemyHealth SpawnFlyingEnemy(Vector3 world,bool ranged)
    {
        GameObject go=Primitive(ranged?"Volador_arrojador":"Volador_embestidor",PrimitiveType.Sphere,root,Vector3.zero,
            new Vector3(1.15f,.65f,1.15f),ranged?purple:red);
        go.transform.position=world;
        go.GetComponent<Collider>().isTrigger=true;
        Rigidbody rb=go.AddComponent<Rigidbody>(); rb.isKinematic=true; rb.useGravity=false;
        EnemyHealth hp=go.AddComponent<EnemyHealth>();
        string archetype=ranged?"prism_moth_rigged":"shrike_wyvern_rigged";
        // Vuela en rombo (cubo rotado), sin depender del FBX que falla al importar.
        Renderer bodyRenderer=go.GetComponent<Renderer>();
        bodyRenderer.enabled=false;
        GameObject diamond=GameObject.CreatePrimitive(PrimitiveType.Cube);
        diamond.name=ranged?"Rombo_proyectiles":"Rombo_embestida";
        diamond.transform.SetParent(go.transform,false);
        diamond.transform.localPosition=Vector3.zero;
        diamond.transform.localScale=new Vector3(.8f,1.0f,.8f);
        diamond.transform.localRotation=Quaternion.Euler(25f,0f,45f);
        diamond.GetComponent<Renderer>().material=Mat(ranged?new Color(.62f,.26f,.98f):new Color(.95f,.32f,.28f));
        Collider diamondCollider=diamond.GetComponent<Collider>();if(diamondCollider!=null) Destroy(diamondCollider);
        EnemyVisualMarker.Show(go,ranged?"ARTILLERO AEREO":"VOLADOR",false);
        FlyingEnemy ai=go.AddComponent<FlyingEnemy>(); ai.player=player; ai.ranged=ranged;
        RunCardManager cards=player.GetComponent<RunCardManager>();
        if(cards!=null) ai.SetDifficulty(cards.EnemyMultiplier);
        return hp;
    }
    void AttachVisual(GameObject prefab,Transform target,string name,Vector3 position)
    {
        GameObject instance=Instantiate(prefab,target);
        instance.name=name;
        instance.transform.localPosition=position;
        instance.transform.localRotation=Quaternion.identity;
        // El controlador y la capsula original conservan las colisiones del juego.
        foreach(Collider col in instance.GetComponentsInChildren<Collider>()) col.enabled=false;
        foreach(Rigidbody body in instance.GetComponentsInChildren<Rigidbody>()) body.isKinematic=true;
    }
    void DecorateSky()
    {
        // Horizonte volumetrico lejano y anomalia; son decorativos, nunca suelo jugable.
        GameObject valley=Cube("VALLE_DEL_ABISMO",root,new Vector3(0,-27f,(roomCount-1)*LENGTH*.5f),
            new Vector3(220,14,roomCount*LENGTH+110),darkStone);
        Collider floor=valley.GetComponent<Collider>(); if(floor!=null) floor.enabled=false;
        for (int i=0;i<15;i++)
        {
            Vector3 at=new Vector3(Random.value>.5f?Random.Range(36f,100f):Random.Range(-100f,-36f),
                Random.Range(-17f,-5f),Random.Range(-10f,roomCount*LENGTH+20f));
            float height=Random.Range(16f,55f);
            GameObject ruins=Cube("TORRE_LEJANA",root,at+Vector3.up*(height*.5f),new Vector3(Random.Range(4f,11f),height,Random.Range(4f,11f)),stone);
            Collider col=ruins.GetComponent<Collider>(); if(col!=null) col.enabled=false;
        }
        GameObject eclipse=Primitive("ANOMALIA_EN_EL_CIELO",PrimitiveType.Sphere,root,
            new Vector3(-135f,100f,roomCount*LENGTH*.6f),new Vector3(38f,38f,38f),darkStone);
        eclipse.GetComponent<Collider>().enabled=false;
        GameObject ring=Primitive("ANILLO_DE_LA_ANOMALIA",PrimitiveType.Cylinder,root,
            eclipse.transform.localPosition,new Vector3(57f,.7f,57f),purple);
        ring.transform.localRotation=Quaternion.Euler(74f,20f,25f);
        ring.GetComponent<Collider>().enabled=false;
    }
    void CreateXp(Transform parent,Vector3 pos)
    {
        GameObject go=Primitive("Orbe_XP",PrimitiveType.Sphere,parent,pos,new Vector3(.65f,.65f,.65f),cyan);
        go.GetComponent<Collider>().isTrigger=true;
        Rigidbody rb=go.AddComponent<Rigidbody>(); rb.isKinematic=true; rb.useGravity=false;
        go.AddComponent<ExperienceOrb>().experience=2;
    }
    void CreateRelic(Transform parent,Vector3 pos)
    {
        GameObject go=Primitive("Reliquia",PrimitiveType.Sphere,parent,pos,new Vector3(.8f,.8f,.8f),gold);
        go.GetComponent<Collider>().isTrigger=true;
        Rigidbody rb=go.AddComponent<Rigidbody>(); rb.isKinematic=true; rb.useGravity=false;
        go.AddComponent<RelicPickup>().level=this;
    }
    void Portal(Transform parent)
    {
        // Marco vertical + superficie translúcida: nada de cilindro almohadado.
        Transform portalRoot=NewGroup("Portal_final",parent,new Vector3(0f,0f,5f));
        Cube("Marco_izquierdo",portalRoot,new Vector3(-1.25f,1.75f,0),new Vector3(.35f,3.5f,.45f),darkStone);
        Cube("Marco_derecho",portalRoot,new Vector3(1.25f,1.75f,0),new Vector3(.35f,3.5f,.45f),darkStone);
        Cube("Dintel",portalRoot,new Vector3(0,3.5f,0),new Vector3(2.85f,.38f,.45f),gold);
        GameObject veil=Cube("Velo_de_energia",portalRoot,new Vector3(0,1.8f,0),new Vector3(2.16f,3.1f,.1f),purple);
        Destroy(veil.GetComponent<Collider>());
        GameObject trigger=new GameObject("Zona_de_activacion");
        trigger.transform.SetParent(portalRoot,false);
        trigger.transform.localPosition=new Vector3(0,1.6f,0);
        BoxCollider box=trigger.AddComponent<BoxCollider>();box.isTrigger=true;box.size=new Vector3(2.5f,3.2f,2.5f);
        Rigidbody rb=trigger.AddComponent<Rigidbody>();rb.isKinematic=true;rb.useGravity=false;
        trigger.AddComponent<ExitPortal>().level=this;
    }
    GameObject Cube(string name,Transform parent,Vector3 pos,Vector3 scale,Material mat)
    { return Primitive(name,PrimitiveType.Cube,parent,pos,scale,mat); }
    GameObject Primitive(string name,PrimitiveType primitive,Transform parent,Vector3 pos,Vector3 scale,Material mat)
    {
        GameObject go=GameObject.CreatePrimitive(primitive); go.name=name;
        go.transform.SetParent(parent,false); go.transform.localPosition=pos; go.transform.localScale=scale;
        Renderer r=go.GetComponent<Renderer>(); if(r!=null) r.sharedMaterial=mat;
        return go;
    }
    void Materials()
    {
        if(stone!=null) return;
        stone=Mat(new Color(.54f,.52f,.60f));
        darkStone=Mat(new Color(.25f,.24f,.34f));
        moss=Mat(new Color(.32f,.49f,.39f));
        purple=Mat(new Color(.62f,.28f,.90f));
        gold=Mat(new Color(1f,.78f,.22f));
        red=Mat(new Color(.9f,.22f,.3f));
        cyan=Mat(new Color(.16f,.88f,.96f));
        wood=Mat(new Color(.32f,.22f,.19f));
        leaf=Mat(new Color(.2f,.43f,.28f));
        blue=Mat(new Color(.19f,.34f,.52f));
    }
    Material Mat(Color color)
    {
        Shader shader=Shader.Find("Universal Render Pipeline/Lit");
        if(shader==null) shader=Shader.Find("Standard");
        Material mat=new Material(shader);
        if(mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor",color); else mat.color=color;
        return mat;
    }
    public void TeleportTo(Vector3 to) { Teleport(to); }
    void Teleport(Vector3 to)
    {
        if(controller!=null) controller.enabled=false;
        player.position=to;
        if(controller!=null) controller.enabled=true;
        if(movement!=null) movement.ResetVelocity();
    }
    public void ResetPlayer()
    {
        if(Won) return;
        if (bossGauntlet != null) bossGauntlet.PlayerDefeated();
        int old=Deaths+1; BuildRun(); Deaths=old;
        notice="Derrota: nueva partida sin mejoras";
    }
    public void ShowArenaCompleteTutorial()
    {
        notice="TUTORIAL: oleadas completadas. Ve al portal final (necesitas 2 reliquias)";
    }
    public void AddRelic()
    {
        Relics++;
        RunCardManager cards=player.GetComponent<RunCardManager>();
        if(cards!=null) cards.AddExperience(2);
        notice=Relics<relicsRequired?"TUTORIAL: falta "+(relicsRequired-Relics)+" reliquia(s) para el portal":"TUTORIAL: 2 reliquias listas. Supera las 3 oleadas de la arena";
    }
    public void ReachExit()
    {
        if(Won) return;
        if(Relics<relicsRequired) { notice="PORTAL BLOQUEADO: reliquias " + Relics + "/" + relicsRequired; return; }
        WaveArenaManager arena=FindFirstObjectByType<WaveArenaManager>();
        if (arena!=null && !arena.Completed) { notice="PORTAL BLOQUEADO: derrota las 3 oleadas de la arena"; return; }
        if (bossGauntlet == null) bossGauntlet = GetComponent<BossGauntlet>();
        if (bossGauntlet != null && !bossGauntlet.IsFinished)
        {
            if (!bossGauntlet.IsRunning)
            {
                notice="TUTORIAL: derrota a 3 jefes sin repetir para conseguir la victoria";
                bossGauntlet.BeginGauntlet();
            }
            return;
        }
        CompleteBossVictory();
    }
    public void CompleteBossVictory()
    {
        if (Won) return;
        Won=true; PlayerPrefs.DeleteKey("FLAK_SaveExists");PlayerPrefs.Save();Time.timeScale=0f;
        Cursor.lockState=CursorLockMode.None; Cursor.visible=true;
        notice="VICTORIA: TRES JEFES DERROTADOS";
    }
    void OnGUI()
    {
        if(player==null || PauseMenu.InTitle) return;
        GUI.Box(new Rect(12,12,475,105),"FALLEN LIKE A KINGDOM / DEMO");
        GUI.Label(new Rect(23,38,450,24),"Reliquias " + Relics + "/" + relicsRequired + " | Caidas " + Deaths + " | Semilla " + currentSeed);
        GUI.Label(new Rect(23,63,450,24),notice);
        GUI.Label(new Rect(23,88,450,23),"Ratón: cámara | C: escalar | Q/E: gancho | G: poder | ESC: pausa");
        // BossGauntlet renders the detailed results and retry button.
    }
}
