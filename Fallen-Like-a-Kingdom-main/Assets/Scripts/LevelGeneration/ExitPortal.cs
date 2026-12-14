using UnityEngine;
// Detecta al jugador tanto cuando entra como si permanece dentro al desbloquearlo.
public class ExitPortal : MonoBehaviour
{
    public ProceduralLevel level;
    float nextCheck;
    void OnTriggerEnter(Collider other) { TryEnter(other); }
    void OnTriggerStay(Collider other) { TryEnter(other); }
    void TryEnter(Collider other)
    {
        if (Time.time < nextCheck || PauseMenu.IsPaused || PauseMenu.InTitle || level==null) return;
        if (other.transform != level.player || other.GetComponent<CharacterController>()==null) return;
        nextCheck=Time.time+1.3f;
        level.ReachExit();
    }
}
