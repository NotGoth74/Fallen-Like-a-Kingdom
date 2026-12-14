using UnityEngine;
using UnityEngine.InputSystem;

// Menu inicial de cinco personajes, pausa e interfaz de prototipo estilo retro.
public class PauseMenu : MonoBehaviour
{
    public static bool IsPaused { get; private set; }
    public static bool InTitle { get; private set; }
    private RunCardManager cards;
    private ProceduralLevel level;
    private GUIStyle headline, sub, button, cell, small;
    private Texture2D surface, hover;
    private bool optionsOpen;
    private float master=.75f,music=.75f,sfx=.8f,brightness=.6f;
    private bool nightMode;
    private float nextCheckpoint;
    private Light daylight;
    private Color originalAmbient;
    const float W = 1280f, H = 720f;

    void Awake()
    {
        IsPaused = false; InTitle = true;
        cards = GetComponent<RunCardManager>();
        surface = Solid(new Color(.18f,.14f,.28f));
        hover = Solid(new Color(.36f,.24f,.55f));
        master=PlayerPrefs.GetFloat("FLAK_Master",.75f);music=PlayerPrefs.GetFloat("FLAK_Music",.75f);sfx=PlayerPrefs.GetFloat("FLAK_SFX",.8f);
        brightness=PlayerPrefs.GetFloat("FLAK_Brightness",.6f);nightMode=PlayerPrefs.GetInt("FLAK_Night",0)==1;
    }
    void Start() { Time.timeScale = 0f; Cursor.lockState = CursorLockMode.None; Cursor.visible = true; ApplyVisualOptions(); }
    void Update()
    {
        if(!InTitle && !IsPaused && Time.time>=nextCheckpoint)
        {
            nextCheckpoint=Time.time+10f;
            if(level==null)level=FindFirstObjectByType<ProceduralLevel>();
            if(level!=null && !level.Won)
            {
                PlayerPrefs.SetInt("FLAK_SaveExists",1);PlayerPrefs.SetInt("FLAK_SaveSeed",level.CurrentSeed);
                PlayerPrefs.SetInt("FLAK_SaveRelics",level.Relics);
                Vector3 p=transform.position;
                PlayerPrefs.SetFloat("FLAK_PosX",p.x);PlayerPrefs.SetFloat("FLAK_PosY",p.y);PlayerPrefs.SetFloat("FLAK_PosZ",p.z);
                PlayerPrefs.Save();
            }
        }
        Keyboard kb = Keyboard.current;
        if (kb == null || InTitle || (cards != null && cards.IsChoosing)) return;
        // Tab libera/captura el cursor para poder usar CARTAS (PRUEBA) sin abrir pausa.
        if (kb.tabKey.wasPressedThisFrame && !IsPaused)
        {
            bool locked = Cursor.lockState == CursorLockMode.Locked;
            Cursor.lockState = locked ? CursorLockMode.None : CursorLockMode.Locked;
            Cursor.visible = locked;
        }
        if (kb.escapeKey.wasPressedThisFrame || kb.pKey.wasPressedThisFrame)
        { if (IsPaused) Resume(); else Pause(); }
    }
    void Pause()
    {
        if (InTitle || cards != null && cards.IsChoosing) return;
        IsPaused = true; Time.timeScale = 0f;
        Cursor.lockState = CursorLockMode.None; Cursor.visible = true;
    }
    void Resume()
    {
        IsPaused = false; Time.timeScale = 1f;
        Cursor.lockState = CursorLockMode.Locked; Cursor.visible = false;
    }
    void Play()
    {
        optionsOpen=false;
        InTitle = false; Resume();
        if (level == null) level = FindFirstObjectByType<ProceduralLevel>();
        if (level != null) level.BuildRun();
    }
    void Restart()
    {
        optionsOpen=false;
        Resume();
        if (level == null) level = FindFirstObjectByType<ProceduralLevel>();
        if (level != null) level.BuildRun();
    }
    void Title()
    {
        optionsOpen=false;
        IsPaused = false; InTitle = true; Time.timeScale = 0f;
        Cursor.lockState = CursorLockMode.None; Cursor.visible = true;
    }
    void ContinueSaved()
    {
        if(PlayerPrefs.GetInt("FLAK_SaveExists",0)!=1) return;
        optionsOpen=false;InTitle=false;Resume();
        if(level==null) level=FindFirstObjectByType<ProceduralLevel>();
        if(level!=null)
            level.ResumeCheckpoint(PlayerPrefs.GetInt("FLAK_SaveSeed",0),PlayerPrefs.GetInt("FLAK_SaveRelics",0),
                new Vector3(PlayerPrefs.GetFloat("FLAK_PosX"),PlayerPrefs.GetFloat("FLAK_PosY"),PlayerPrefs.GetFloat("FLAK_PosZ")));
    }
    void ApplyVisualOptions()
    {
        daylight=FindFirstObjectByType<Light>();
        if(daylight!=null && daylight.type==LightType.Directional)
        {
            daylight.transform.rotation=nightMode?Quaternion.Euler(15f,180f,0f):Quaternion.Euler(45f,-25f,0f);
            daylight.intensity=(nightMode?.28f:1.05f)*Mathf.Lerp(.65f,1.35f,brightness);
        }
        RenderSettings.ambientLight=(nightMode?new Color(.12f,.18f,.34f):new Color(.62f,.65f,.73f))*Mathf.Lerp(.6f,1.3f,brightness);
        PlayerPrefs.SetFloat("FLAK_Master",master);PlayerPrefs.SetFloat("FLAK_Music",music);
        PlayerPrefs.SetFloat("FLAK_SFX",sfx);PlayerPrefs.SetFloat("FLAK_Brightness",brightness);
        PlayerPrefs.SetInt("FLAK_Night",nightMode?1:0);PlayerPrefs.Save();
        AudioListener.volume=Mathf.Clamp01(master); // SFX será multiplicador de futuros efectos; música se controla por separado
    }
    void DrawOptions()
    {
        Fill(new Rect(0,0,W,H),new Color(.035f,.045f,.085f,.98f));
        GUI.Label(new Rect(170,55,940,75),"OPCIONES",headline);
        GUI.Label(new Rect(285,170,300,35),"VOLUMEN GENERAL",cell);
        master=GUI.HorizontalSlider(new Rect(610,188,360,22),master,0f,1f);
        GUI.Label(new Rect(285,240,300,35),"MUSICA",cell);
        music=GUI.HorizontalSlider(new Rect(610,258,360,22),music,0f,1f);
        GUI.Label(new Rect(285,310,300,35),"EFECTOS",cell);
        sfx=GUI.HorizontalSlider(new Rect(610,328,360,22),sfx,0f,1f);
        GUI.Label(new Rect(285,380,300,35),"BRILLO",cell);
        brightness=GUI.HorizontalSlider(new Rect(610,398,360,22),brightness,.2f,1f);
        bool choice=GUI.Toggle(new Rect(480,457,450,40),nightMode,"MODO NOCTURNO (desmarcado = DIA)");
        if(choice!=nightMode)nightMode=choice;
        if(GUI.changed)ApplyVisualOptions();
        if(GUI.Button(new Rect(450,540,380,69),"VOLVER",button)) {ApplyVisualOptions();optionsOpen=false;}
    }
    void OnDisable() { IsPaused = false; InTitle = false; Time.timeScale = 1f; Cursor.lockState = CursorLockMode.None; Cursor.visible = true; }
    void OnDestroy() { if (surface != null) Destroy(surface); if (hover != null) Destroy(hover); }
    static Texture2D Solid(Color color) { Texture2D t = new Texture2D(1,1); t.SetPixel(0,0,color); t.Apply(); return t; }
    static void Fill(Rect r, Color c) { Color prior=GUI.color; GUI.color=c; GUI.DrawTexture(r,Texture2D.whiteTexture); GUI.color=prior; }
    void Styles()
    {
        headline = new GUIStyle(GUI.skin.label); headline.alignment=TextAnchor.MiddleCenter;
        headline.fontSize=45; headline.fontStyle=FontStyle.Bold; headline.normal.textColor=new Color(1,.87f,.55f);
        sub=new GUIStyle(headline); sub.fontSize=20; sub.fontStyle=FontStyle.Normal; sub.normal.textColor=Color.white;
        cell=new GUIStyle(sub); cell.fontSize=18; cell.wordWrap=true;
        button=new GUIStyle(GUI.skin.button); button.fontSize=22; button.fontStyle=FontStyle.Bold;
        button.normal.background=surface; button.hover.background=hover; button.active.background=hover;
        button.normal.textColor=Color.white; button.hover.textColor=Color.white; button.active.textColor=Color.white;
        small=new GUIStyle(button); small.fontSize=17;
    }
    void OnGUI()
    {
        if (cards != null && cards.IsChoosing) return;
        if (headline == null) Styles();
        Matrix4x4 prior=GUI.matrix;
        GUI.matrix=Matrix4x4.Scale(new Vector3(Screen.width/W,Screen.height/H,1));
        if (optionsOpen) DrawOptions();
        else if (InTitle)
        {
            Fill(new Rect(0,0,W,H),new Color(.045f,.055f,.105f,.97f));
            Fill(new Rect(0,0,W,13),new Color(.67f,.36f,.83f));
            GUI.Label(new Rect(100,44,1080,88),"FALLEN LIKE A KINGDOM",headline);
            GUI.Label(new Rect(100,132,1080,39),"SELECT YOUR CHARACTER  /  DEMO EDITION",sub);
            string[] names={"THE PHANTOM THIEF", "JIN", "GUNSLINGER", "???", "???"};
            for (int i=0;i<5;i++)
            {
                float x=53+i*243f;
                Fill(new Rect(x,212,226,250),i==0?new Color(.34f,.22f,.49f):new Color(.13f,.14f,.21f));
                Fill(new Rect(x+9,221,208,9),i==0?new Color(.85f,.67f,1f):new Color(.3f,.32f,.39f));
                GUI.Label(new Rect(x+7,275,212,58),i==0?"NIGHT":"LOCKED",sub);
                GUI.Label(new Rect(x+9,348,208,65),names[i],cell);
            }
            if (GUI.Button(new Rect(65,505,355,62),"NUEVA PARTIDA",button)) Play();
            GUI.enabled=PlayerPrefs.GetInt("FLAK_SaveExists",0)==1;
            if (GUI.Button(new Rect(460,505,355,62),"CONTINUAR",button)) ContinueSaved();
            GUI.enabled=true;
            if (GUI.Button(new Rect(855,505,355,62),"OPCIONES",button)) optionsOpen=true;
            GUI.Label(new Rect(130,600,1020,66),"WASD  MOVER  |  MOUSE  CAMARA  |  ESPACIO  SALTO  |  Q/E  GANCHO  |  CLICK  DISPARAR  |  F  CQC",cell);
        }
        else if (IsPaused)
        {
            Fill(new Rect(0,0,W,H),new Color(.03f,.03f,.07f,.94f));
            Fill(new Rect(337,132,606,477),new Color(.12f,.13f,.23f));
            GUI.Label(new Rect(360,175,560,80),"PAUSA",headline);
            if (GUI.Button(new Rect(441,296,398,66),"REANUDAR",button)) Resume();
            if (GUI.Button(new Rect(441,385,398,66),"NUEVA PARTIDA",button)) Restart();
            if (GUI.Button(new Rect(441,469,398,62),"MENU PRINCIPAL",button)) Title();
            if (GUI.Button(new Rect(441,541,398,54),"OPCIONES",button)) optionsOpen=true;
        }
        else if (GUI.Button(new Rect(W-167,14,150,47),"II  PAUSA",small)) Pause();
        GUI.matrix=prior;
    }
}
