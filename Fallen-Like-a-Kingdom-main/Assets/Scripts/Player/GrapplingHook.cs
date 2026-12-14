using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

// Gancho seguro: evita anclajes bloqueados, cancela al atascarse y no deja el movimiento desactivado.
[RequireComponent(typeof(CharacterController))]
[DisallowMultipleComponent]
public class GrapplingHook : MonoBehaviour
{
    [Min(4f)] public float maxRange = 40f;
    [Min(1f)] public float travelSpeed = 25f;
    [Min(.05f)] public float arrivalDistance = .6f;
    public float maxPullSeconds = 2.8f;
    public float stalledSeconds = .45f;
    public float minimumProgressPerSecond = .4f;
    private CharacterController controller;
    private PlayerMovement movement;
    private readonly List<GrappleAnchor> candidates = new List<GrappleAnchor>();
    private GrappleAnchor activeAnchor;
    private bool pulling;
    public bool IsPulling => pulling;
    private float started, lastProgressTime, lastDistance;
    private int selected;
    private LineRenderer cable;
    private float nextScan;

    void Awake() { controller = GetComponent<CharacterController>(); movement = GetComponent<PlayerMovement>(); CreateCable(); }
    void Update()
    {
        if (Time.timeScale == 0f) return;
        Keyboard kb = Keyboard.current;
        if (pulling)
        {
            if (kb != null && (kb.qKey.wasPressedThisFrame || kb.escapeKey.wasPressedThisFrame)) { StopPull(); return; }
            PullTowardAnchor(); return;
        }
        if (Time.time >= nextScan) { RefreshCandidates(); nextScan = Time.time + .20f; }
        if (kb == null) return;
        if (kb.qKey.wasPressedThisFrame && candidates.Count > 0) selected = (selected + 1) % candidates.Count;
        if (kb.eKey.wasPressedThisFrame && candidates.Count > 0)
        {
            GrappleAnchor a = candidates[Mathf.Clamp(selected, 0, candidates.Count - 1)];
            if (a != null && ClearPath(a.Destination)) StartPull(a);
        }
    }
    void StartPull(GrappleAnchor a)
    {
        activeAnchor = a; pulling = true; started = lastProgressTime = Time.time;
        lastDistance = Vector3.Distance(transform.position, a.Destination);
        if (movement != null) movement.enabled = false;
        if (cable != null) cable.enabled = true;
    }
    void PullTowardAnchor()
    {
        if (activeAnchor == null || !activeAnchor.gameObject.activeInHierarchy || Time.time - started > maxPullSeconds)
        { StopPull(); return; }
        Vector3 delta = activeAnchor.Destination - transform.position;
        float distance = delta.magnitude;
        if (distance <= arrivalDistance) { StopPull(); return; }
        if (!ClearPath(activeAnchor.Destination)) { StopPull(); return; }
        controller.Move(delta.normalized * Mathf.Min(distance, travelSpeed * Time.deltaTime));
        float remaining = Vector3.Distance(transform.position, activeAnchor.Destination);
        if (remaining < lastDistance - minimumProgressPerSecond * Time.deltaTime)
        { lastProgressTime = Time.time; lastDistance = remaining; }
        else if (Time.time - lastProgressTime > stalledSeconds) StopPull();
    }
    bool ClearPath(Vector3 destination)
    {
        Vector3 start = transform.position + Vector3.up * .5f;
        Vector3 end = destination + Vector3.up * .5f;
        Vector3 dir = end - start;
        float distance = dir.magnitude;
        if (distance < .1f) return true;
        // Se inspeccionan todos los obstaculos excepto el jugador y los triggers.
        RaycastHit[] hits = Physics.SphereCastAll(start, .33f, dir.normalized, distance, ~0, QueryTriggerInteraction.Ignore);
        foreach (RaycastHit hit in hits)
        {
            Transform t = hit.collider.transform;
            if (t == transform || t.IsChildOf(transform)) continue;
            // El suelo de destino puede estar cerca del final, pero una pared intermedia no.
            if (hit.distance < distance - 1.5f) return false;
        }
        return true;
    }
    void RefreshCandidates()
    {
        candidates.Clear();
        foreach (GrappleAnchor a in FindObjectsByType<GrappleAnchor>(FindObjectsSortMode.None))
        {
            if (a == null || !a.gameObject.activeInHierarchy) continue;
            float d = Vector3.Distance(transform.position, a.Destination);
            if (d > 3f && d <= maxRange && ClearPath(a.Destination)) candidates.Add(a);
        }
        Camera camera = Camera.main;
        candidates.Sort((a,b) => Score(a,camera).CompareTo(Score(b,camera)));
        if (selected >= candidates.Count) selected = 0;
    }
    float Score(GrappleAnchor a, Camera cam)
    {
        float distance = Vector3.Distance(transform.position, a.Destination);
        if (cam == null) return distance;
        Vector3 screen = cam.WorldToViewportPoint(a.transform.position);
        if (screen.z <= 0f) return 10000f + distance;
        return Vector2.Distance(new Vector2(screen.x,screen.y),new Vector2(.5f,.5f)) * 30f + distance * .15f;
    }
    public void CancelGrapple() { StopPull(); }
    void StopPull()
    {
        pulling = false; activeAnchor = null;
        if (cable != null) cable.enabled = false;
        if (movement != null) { movement.ResetVelocity(); movement.enabled = true; }
    }
    void OnDisable() { StopPull(); }
    void LateUpdate()
    {
        if (!pulling || cable == null || activeAnchor == null) return;
        cable.SetPosition(0, transform.position + Vector3.up * .5f);
        cable.SetPosition(1, activeAnchor.transform.position);
    }
    void CreateCable()
    {
        GameObject line = new GameObject("Gancho_cable"); line.transform.SetParent(transform,false);
        cable = line.AddComponent<LineRenderer>(); cable.useWorldSpace = true; cable.positionCount = 2;
        cable.startWidth = .06f; cable.endWidth = .02f;
        Shader s = Shader.Find("Sprites/Default"); if (s != null) cable.material = new Material(s);
        cable.startColor = Color.cyan; cable.endColor = Color.white; cable.enabled = false;
    }
    void OnGUI()
    {
        if (PauseMenu.InTitle || PauseMenu.IsPaused) return;
        GUI.Box(new Rect(12, 124, 470, 30), pulling ? "Gancho: moviendo... (Q para cancelar)" :
            candidates.Count == 0 ? "Gancho: anclaje fuera de alcance u obstruido" :
            "Gancho: Q selecciona (" + (selected + 1) + "/" + candidates.Count + ") | E impulsa");
        if(!pulling && candidates.Count>0 && Camera.main!=null)
        {
            GrappleAnchor target=candidates[Mathf.Clamp(selected,0,candidates.Count-1)];
            if(target!=null)
            {
                Vector3 screen=Camera.main.WorldToScreenPoint(target.transform.position);
                if(screen.z>0f)
                {
                    float x=screen.x, y=Screen.height-screen.y;
                    // Indicador similar a un lock-on, pero original: cuatro esquinas y texto.
                    Color before=GUI.color;GUI.color=new Color(1f,.88f,.30f,.95f);
                    float size=48f,corner=14f,thick=3f;
                    for(int ix=0;ix<2;ix++)for(int iy=0;iy<2;iy++)
                    {
                        float cx=x+(ix==0?-size/2f:size/2f);
                        float cy=y+(iy==0?-size/2f:size/2f);
                        GUI.DrawTexture(new Rect(cx+(ix==0?0:-corner),cy,corner,thick),Texture2D.whiteTexture);
                        GUI.DrawTexture(new Rect(cx,cy+(iy==0?0:-corner),thick,corner),Texture2D.whiteTexture);
                    }
                    GUI.color=before;
                    GUI.Label(new Rect(x-82f,y+32f,164f,26f),"[E] GANCHO DISPONIBLE");
                }
            }
        }
    }
}
