using UnityEngine;

// Centinela: campo de vision limitado, linea de vision, persecucion sostenida,
// saltos entre plataformas cercanas y retirada si el jugador es inalcanzable.
[RequireComponent(typeof(EnemyHealth))]
public class CombatEnemy : MonoBehaviour
{
    public Transform player;
    public float detectRange = 15f;
    public float viewAngle = 115f;
    public float moveSpeed = 4.6f;
    public float homeRadius = 30f;
    public float attackRange = 1.7f;
    public float attackCooldown = .95f;
    public int contactDamage = 1;
    public float maxChaseHeight = 6.5f;
    public float jumpDistance = 6.5f;
    private Vector3 home;
    private EnemyHealth health;
    private float nextAttack, nextSight, lastSeen;
    private bool chasing, jumping;
    private Vector3 jumpStart, jumpEnd;
    private float jumpStartTime;
    private float originalSpeed, originalCooldown;
    private int originalDamage;
    private float scaleFactor = 1f;
    private Vector3 heading = Vector3.forward;

    void Awake()
    {
        home = transform.position;
        health = GetComponent<EnemyHealth>();
        originalSpeed = moveSpeed; originalCooldown = attackCooldown; originalDamage = contactDamage;
    }
    public void SetDifficulty(float multiplier)
    {
        scaleFactor = Mathf.Max(1f,multiplier);
        moveSpeed = originalSpeed * scaleFactor;
        attackCooldown = Mathf.Max(.4f, originalCooldown / scaleFactor);
        contactDamage = Mathf.Max(1,Mathf.FloorToInt(originalDamage * scaleFactor));
        if (health == null) health = GetComponent<EnemyHealth>();
        if (health != null) health.SetHealthMultiplier(scaleFactor);
    }
    void Update()
    {
        if (player == null || health == null || !health.IsAlive || Time.timeScale == 0f) return;
        float heightGap = player.position.y - transform.position.y;
        float d = Vector3.Distance(player.position, transform.position);
        NightAbilities night = player.GetComponent<NightAbilities>();
        bool hidden = night != null && night.IsStealthed;
        bool reachable = Mathf.Abs(heightGap) <= maxChaseHeight;
        if (Time.time >= nextSight)
        {
            nextSight = Time.time + .18f;
            if (!hidden && reachable && d < detectRange && SeesPlayer())
            { chasing = true; lastSeen = Time.time; }
        }
        if (hidden || !reachable || d > homeRadius * 1.75f || Time.time - lastSeen > 6f) chasing = false;
        if (jumping)
        {
            float t = (Time.time - jumpStartTime) * (moveSpeed / Mathf.Max(3f, Vector3.Distance(jumpStart, jumpEnd)));
            transform.position = Vector3.Lerp(jumpStart,jumpEnd,Mathf.Clamp01(t)) + Vector3.up * Mathf.Sin(Mathf.Clamp01(t)*Mathf.PI)*2.5f;
            if (t >= 1f) jumping = false;
            return;
        }
        if (chasing)
        {
            Vector3 to = player.position - transform.position;
            to.y = 0f;
            if (to.magnitude > attackRange*.9f)
            {
                Vector3 toward = to.normalized;
                Vector3 next = transform.position + toward * moveSpeed * Time.deltaTime;
                if (GroundAhead(next))
                {
                    Vector3 obstacleStart = transform.position + Vector3.up *.6f;
                    if (Physics.Raycast(obstacleStart,toward,1f,~0,QueryTriggerInteraction.Ignore))
                    {
                        Vector3 sideways = Vector3.Cross(Vector3.up,toward);
                        Vector3 candidate = transform.position + sideways * moveSpeed * Time.deltaTime;
                        if (GroundAhead(candidate)) next=candidate;
                    }
                    transform.position = new Vector3(next.x,GroundHeight(next),next.z);
                }
                else TryJumpAcross(to.normalized);
                heading = toward;
            }
            if (d <= attackRange && Time.time >= nextAttack)
            {
                ModelPresentation visual=GetComponentInChildren<ModelPresentation>();
                if(visual!=null) visual.Attack();
                PlayerHealth hp = player.GetComponent<PlayerHealth>();
                if (hp != null) hp.TakeDamage(contactDamage);
                nextAttack = Time.time + attackCooldown;
            }
        }
        else
        {
            Vector3 back = home-transform.position;
            if (back.magnitude > .6f)
            {
                Vector3 p = Vector3.MoveTowards(transform.position,home,moveSpeed*.6f*Time.deltaTime);
                if (GroundAhead(p)) transform.position=new Vector3(p.x,GroundHeight(p),p.z);
            }
        }
        if (heading.sqrMagnitude>.01f) transform.rotation=Quaternion.Slerp(transform.rotation,Quaternion.LookRotation(heading),8f*Time.deltaTime);
    }
    bool SeesPlayer()
    {
        Vector3 eye = transform.position + Vector3.up*.7f;
        Vector3 target = player.position + Vector3.up*.45f;
        Vector3 delta = target-eye;
        Vector3 flat=delta; flat.y=0;
        if (Vector3.Angle(transform.forward,flat)>viewAngle*.5f && Vector3.Distance(player.position,transform.position)>3f) return false;
        RaycastHit[] hits=Physics.RaycastAll(eye,delta.normalized,delta.magnitude,~0,QueryTriggerInteraction.Ignore);
        foreach (RaycastHit h in hits)
        {
            if (h.collider.transform==transform || h.collider.transform.IsChildOf(transform) || h.collider.transform==player || h.collider.transform.IsChildOf(player)) continue;
            if (h.distance < delta.magnitude-.6f) return false;
        }
        return true;
    }
    bool GroundAhead(Vector3 p) { return Physics.Raycast(p+Vector3.up*3f,Vector3.down,5f,~0,QueryTriggerInteraction.Ignore); }
    float GroundHeight(Vector3 p)
    {
        RaycastHit hit;
        if (Physics.Raycast(p+Vector3.up*3f,Vector3.down,out hit,5f,~0,QueryTriggerInteraction.Ignore)) return hit.point.y+1f;
        return p.y;
    }
    void TryJumpAcross(Vector3 heading)
    {
        // Busca suelo en saltos de 2 a 6.5 unidades, sin teletransporte.
        for (float distance=2f;distance<=jumpDistance;distance+=1f)
        {
            Vector3 pos=transform.position+heading*distance;
            RaycastHit hit;
            if (!Physics.Raycast(pos+Vector3.up*maxChaseHeight,Vector3.down,out hit,maxChaseHeight+4f,~0,QueryTriggerInteraction.Ignore)) continue;
            if (Mathf.Abs(hit.point.y-(transform.position.y-1f))>3f) continue;
            jumpStart=transform.position; jumpEnd=new Vector3(pos.x,hit.point.y+1f,pos.z);
            jumpStartTime=Time.time; jumping=true; return;
        }
    }
    void OnGUI()
    {
        if (player==null || health==null || !health.IsAlive || PauseMenu.InTitle) return;
        Camera cam=Camera.main;
        if (cam==null || Vector3.Distance(cam.transform.position,transform.position)>40f) return;
        Vector3 p=cam.WorldToScreenPoint(transform.position+Vector3.up*1.8f);
        if (p.z<=0) return;
        Rect bar=new Rect(p.x-28f,Screen.height-p.y,56f,9f);
        GUI.Box(bar,"");
        GUI.DrawTexture(new Rect(bar.x+2,bar.y+2,52f*health.CurrentHealth/Mathf.Max(1,health.maxHealth),5),Texture2D.whiteTexture,ScaleMode.StretchToFill,true,0,new Color(.94f,.27f,.29f),0,0);
    }
}
