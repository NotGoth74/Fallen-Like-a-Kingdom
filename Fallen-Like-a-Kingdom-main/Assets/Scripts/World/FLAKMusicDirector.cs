using UnityEngine;
// Música contextual, un AudioSource 2D y fade entre exploración/arena/jefes/victoria.
public class FLAKMusicDirector : MonoBehaviour
{
    public static FLAKMusicDirector Instance { get; private set; }
    AudioSource source;
    ProceduralLevel level;
    string playing="";
    string target="";
    public static float MasterVolume { get {return PlayerPrefs.GetFloat("FLAK_Master",.75f);} }
    public static float MusicVolume { get {return PlayerPrefs.GetFloat("FLAK_Music",.75f);} }
    public static float SfxVolume { get {return PlayerPrefs.GetFloat("FLAK_SFX",.8f);} }
    void Awake()
    {
        if(Instance!=null && Instance!=this){Destroy(this);return;}
        Instance=this;
        source=gameObject.AddComponent<AudioSource>();source.playOnAwake=false;source.loop=true;source.spatialBlend=0f;
        source.ignoreListenerPause=true;
    }
    void Start() {level=GetComponent<ProceduralLevel>();}
    void Update()
    {
        if(level==null)return;
        string wanted="";
        if(level.Won)wanted="Victory";
        else if(PauseMenu.InTitle)wanted="";
        else if(level.Bosses!=null && level.Bosses.IsRunning)
        {
            // No string matching on localized/display boss names.
            // During intermissions, Life Will Change remains as the arena track.
            wanted = level.Bosses.CurrentBossTrack;
        }
        else
        {
            WaveArenaManager wave=FindFirstObjectByType<WaveArenaManager>();
            wanted=wave!=null && wave.Active && !wave.Completed ? "Arena":"TheSky";
        }
        if(wanted!=target) target=wanted;
        float volume=MusicVolume; // master volume applied through AudioListener
        if(playing!=target)
        {
            source.volume=Mathf.MoveTowards(source.volume,0f,Time.unscaledDeltaTime*0.7f);
            if(source.volume<=.015f)
            {
                source.Stop();playing=target;
                if(playing!="")
                {
                    source.clip=Resources.Load<AudioClip>("FLAKMusic/"+playing);
                    if(source.clip!=null){source.Play();source.volume=0f;}
                    else Debug.LogWarning("Musica no encontrada: "+playing);
                }
            }
        }
        else if(source.isPlaying)source.volume=Mathf.MoveTowards(source.volume,volume*(PauseMenu.IsPaused?.4f:1f),Time.unscaledDeltaTime*.65f);
    }
}
