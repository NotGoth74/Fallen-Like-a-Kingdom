using UnityEngine;

// Activado al pisar el area central; tres oleadas y recompensa especial al sobrevivir.
public class WaveArenaManager : MonoBehaviour
{
    public Transform player;
    public ProceduralLevel level;
    public float triggerRadius = 10f;
    public float yTolerance = 6f;
    private bool active, completed;
    public bool Completed { get { return completed; } }
    public bool Active { get { return active; } }
    private int wave, aliveInWave;
    private float nextWave;
    private readonly System.Collections.Generic.List<EnemyHealth> spawned = new System.Collections.Generic.List<EnemyHealth>();
    private string status = "ARENA: entra para iniciar";

    void Update()
    {
        if (player == null || Time.timeScale == 0f || completed) return;
        if (!active)
        {
            Vector3 a = player.position - transform.position;
            if (new Vector2(a.x,a.z).magnitude <= triggerRadius && Mathf.Abs(a.y) < yTolerance)
            { active = true; nextWave = Time.time + 1f; status = "ARENA ACTIVADA"; }
            return;
        }
        if (wave > 0)
        {
            aliveInWave = 0;
            for (int i=spawned.Count-1;i>=0;i--)
            {
                if (spawned[i] != null && spawned[i].IsAlive) aliveInWave++;
                else spawned.RemoveAt(i);
            }
            if (aliveInWave == 0 && nextWave < 0f) nextWave = Time.time + 2f;
        }
        if (nextWave >= 0f && Time.time >= nextWave)
        {
            nextWave = -1f;
            if (wave >= 3)
            {
                completed = true; status = "ARENA SUPERADA: RECOMPENSA";
                if(level!=null) level.ShowArenaCompleteTutorial();
                RunCardManager cards = player.GetComponent<RunCardManager>();
                if (cards != null) cards.OpenArenaReward();
            }
            else StartWave(++wave);
        }
    }
    void StartWave(int index)
    {
        status = "OLEADA " + index + " / 3";
        int count = index == 1 ? 3 : index == 2 ? 4 : 5;
        for (int i=0;i<count;i++)
        {
            float angle = (i / (float)count) * Mathf.PI*2f;
            Vector3 spawn = transform.position + new Vector3(Mathf.Cos(angle)*7f,1f,Mathf.Sin(angle)*7f);
            EnemyHealth e = level.SpawnArenaEnemy(spawn, index == 3 && i == count - 1);
            if (e != null) spawned.Add(e);
        }
        if (index >= 2)
        {
            EnemyHealth flyer = level.SpawnFlyingEnemy(transform.position + Vector3.up * 7f, true);
            if (flyer != null) spawned.Add(flyer);
        }
    }
    void OnGUI()
    {
        if (!active || completed || PauseMenu.InTitle) return;
        GUI.Box(new Rect(Screen.width/2f-190,105,380,35),status + " | HOSTILES: " + aliveInWave);
    }
}
