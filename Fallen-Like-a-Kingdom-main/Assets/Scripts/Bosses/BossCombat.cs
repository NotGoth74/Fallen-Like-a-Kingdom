using System.Collections;
using UnityEngine;

// Boss telegraphs are intentionally readable. Difficulty comes from fast patterns,
// changing phases, overlapping threat types and punishing greedy attacks.
[RequireComponent(typeof(EnemyHealth))]
public class BossCombat : MonoBehaviour
{
    public BossGauntlet.BossKind kind;
    public Transform player;
    public Vector3 center;
    public float maxArenaRadius = 17f;
    public float power = 1.35f;
    public float bossHeight=2.5f;
    private BossAnimationBridge anim;
    private bool movingLastFrame;
    private EnemyHealth hp;
    private float nextAttack;
    private float guardUntil;
    private int consecutiveShots;
    private float lastShot;
    private bool attacking;
    private int attacksPerformed;
    private bool secondPhase;
    private Color tint;
    private readonly System.Collections.Generic.List<GameObject> telegraphs = new System.Collections.Generic.List<GameObject>();

    void Awake() { hp = GetComponent<EnemyHealth>(); }
    void Start() { nextAttack = Time.time + 1.4f; anim=GetComponent<BossAnimationBridge>(); }
    void Update()
    {
        if (player == null || hp == null || !hp.IsAlive || PauseMenu.InTitle || Time.timeScale == 0f) return;
        if (!secondPhase && hp.CurrentHealth <= hp.maxHealth / 2) { secondPhase = true; nextAttack = Mathf.Min(nextAttack, Time.time + .3f); }
        Vector3 delta = player.position - transform.position; delta.y = 0f;
        if (delta.sqrMagnitude > .01f)
            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(delta), 10f * Time.deltaTime);
        if (!attacking)
        {
            float speed = (kind == BossGauntlet.BossKind.Ganon ? 7.8f : kind == BossGauntlet.BossKind.Shido ? 8.7f : 5.8f);
            if (secondPhase) speed *= 1.26f;
            float stop = kind == BossGauntlet.BossKind.Shido ? 6f : 3.4f;
            bool moving=delta.magnitude > stop;
            if(anim!=null && moving!=movingLastFrame) anim.Move(moving);
            movingLastFrame=moving;
            if (moving)
            {
                Vector3 target = Vector3.MoveTowards(transform.position, player.position, speed * Time.deltaTime);
                target.y = transform.position.y;
                Vector2 offset = new Vector2(target.x-center.x,target.z-center.z);
                if (offset.magnitude < maxArenaRadius - 1.2f) transform.position = target;
            }
            if (Time.time >= nextAttack)
            {
                attacking = true;
                StartCoroutine(AttackPattern());
            }
        }
    }
    // Kolossos develops temporary resistance to repeated gunfire; close-quarters hits interrupt it.
    public int FilterDamage(int raw, bool melee)
    {
        if (kind != BossGauntlet.BossKind.Kolossos) return raw;
        if (melee) { consecutiveShots = 0; guardUntil = 0; return Mathf.Max(1, raw * (secondPhase ? 2 : 1)); }
        if (Time.time - lastShot > 3f) consecutiveShots = 0;
        lastShot = Time.time; consecutiveShots++;
        if (consecutiveShots >= 5) guardUntil = Time.time + 2.2f;
        return Time.time < guardUntil ? Mathf.Max(1, Mathf.CeilToInt(raw * .45f)) : raw;
    }
    IEnumerator AttackPattern()
    {
        attacksPerformed++;
        switch (kind)
        {
            case BossGauntlet.BossKind.Kolossos:
                if (attacksPerformed % 5 == 0) yield return ApexPounce();
                else if (attacksPerformed % 3 == 0) yield return RootBarrage();
                else if (attacksPerformed % 2 == 0) yield return PiercingCharge();
                else yield return Slam();
                break;
            case BossGauntlet.BossKind.Ganon:
                if (attacksPerformed % 4 == 0 && secondPhase) yield return GloomStorm();
                else if (attacksPerformed % 3 == 0) yield return DarkProjectiles();
                else yield return DuelRush();
                break;
            case BossGauntlet.BossKind.Shido:
                if (attacksPerformed % 5 == 0) yield return GrabSlam();
                else if (attacksPerformed % 4 == 0) yield return TyrantsJudgement();
                else if (attacksPerformed % 2 == 0) yield return EnergyVolley();
                else yield return BrutalCombo();
                break;
        }
        attacking = false; movingLastFrame=false;
        if(anim!=null)anim.Play("Idle");
        nextAttack = Time.time + (secondPhase ? .55f : .95f) / Mathf.Max(1f,power);
    }
    IEnumerator Slam()
    {
        if(anim!=null)anim.Play("Attack");
        Vector3 point = player.position;
        yield return MarkCircle(point, secondPhase ? 5.5f : 4f, secondPhase ? .62f : .9f, new Color(.8f,.24f,.17f));
        DamageCircle(point, secondPhase ? 5.5f : 4f, 2);
        if (secondPhase) { yield return new WaitForSeconds(.25f); DamageCircle(transform.position, 3.5f, 1); }
    }
    IEnumerator RootBarrage()
    {
        if(anim!=null)anim.Play(secondPhase?"BlitzFrenzy":"ProgressiveAdapt");
        for (int i = 0; i < (secondPhase ? 6 : 4); i++)
        {
            Vector3 point = player.position + new Vector3(Random.Range(-2f,2f),0,Random.Range(-2f,2f));
            yield return MarkCircle(point, 2.4f, secondPhase ? .36f : .53f, new Color(.35f,.85f,.37f));
            DamageCircle(point, 2.4f, secondPhase ? 2 : 1);
        }
    }
    IEnumerator PiercingCharge()
    {
        if(anim!=null)anim.Play("SkewerSlam");
        Vector3 from = transform.position;
        Vector3 forward = player.position - from; forward.y = 0;
        forward = forward.sqrMagnitude > .1f ? forward.normalized : transform.forward;
        float length = 15f;
        yield return MarkLine(from, forward, length, 2.5f, secondPhase ? .5f : .75f, new Color(.87f,.33f,.18f));
        Vector3 to = from + forward * length;
        to = center + Vector3.ClampMagnitude(to-center,maxArenaRadius-2f);
        to.y = from.y;
        Vector3 start = transform.position;
        for (float t=0;t<.26f;t+=Time.deltaTime)
        {
            transform.position = Vector3.Lerp(start,to,t/.26f);
            DamageCircle(transform.position,2f,2);
            yield return null;
        }
        transform.position = to;
    }
    IEnumerator DuelRush()
    {
        if(anim!=null)anim.Play(secondPhase?"ParryCounter":"FeintSlash");
        // Feint + short, fast assault inspired by evasive duels.
        Vector3 playerPos = player.position;
        Vector3 dir = playerPos - transform.position; dir.y=0;
        dir = dir.sqrMagnitude > .01f ? dir.normalized : transform.forward;
        yield return MarkLine(transform.position, dir, 12f, 2.1f, secondPhase ? .42f : .65f, new Color(.76f,.14f,.57f));
        Vector3 end = center + Vector3.ClampMagnitude(transform.position + dir * 10f - center,maxArenaRadius-2f);
        end.y = transform.position.y;
        transform.position = end;
        DamageCircle(end, 4f, secondPhase ? 3 : 2);
        if (secondPhase) { yield return new WaitForSeconds(.17f); ShootAtPlayer(15f,1); }
    }
    IEnumerator DarkProjectiles()
    {
        if(anim!=null)anim.Play("DarkEnergyStrike");
        for (int i=0;i<(secondPhase?5:3);i++)
        {
            ShootAtPlayer(15f,secondPhase?2:1);
            yield return new WaitForSeconds(secondPhase?.2f:.34f);
        }
    }
    IEnumerator GloomStorm()
    {
        if(anim!=null)anim.Play("DarkEnergyStrike");
        // Multiple corruption waves; dodge gaps between marked circles.
        for (int i=0;i<5;i++)
        {
            Vector3 point = center + new Vector3(Random.Range(-10f,10f),0,Random.Range(-10f,10f));
            yield return MarkCircle(point,5.7f,.48f,new Color(.65f,.12f,.72f));
            DamageCircle(point,5.7f,2);
        }
    }
    IEnumerator BrutalCombo()
    {
        if(anim!=null)anim.Play("PhysicalCombo");
        for(int i=0;i<(secondPhase?4:3);i++)
        {
            Vector3 at = player.position;
            yield return MarkCircle(at,2.8f,secondPhase?.31f:.46f,new Color(.95f,.7f,.17f));
            DamageCircle(at,2.8f,i==3?3:1);
        }
    }
    IEnumerator EnergyVolley()
    {
        if(anim!=null)anim.Play("EnergyOnslaught");
        for(int i=0;i<(secondPhase?4:3);i++)
        {
            ShootAtPlayer(19f,secondPhase?2:1);
            ShootRadial(7 + (secondPhase?4:0), 10f, 1, i*11f);
            yield return new WaitForSeconds(.42f);
        }
    }
    IEnumerator TyrantsJudgement()
    {
        if(anim!=null)anim.Play("SeismicStomp");
        // Ultimate attack has a clearly visible long windup, but a harsh impact.
        yield return MarkCircle(player.position,secondPhase?10f:8f,secondPhase?.9f:1.2f,new Color(.93f,.12f,.16f));
        DamageCircle(player.position, secondPhase?10f:8f,secondPhase?4:3);
        ShootRadial(secondPhase?18:12,13f,2,8f);
    }
    IEnumerator ApexPounce()
    {
        if(anim!=null)anim.Play("ApexPounce");
        Vector3 landing=player.position;
        yield return MarkCircle(landing,4.3f,secondPhase?.52f:.82f,new Color(.29f,.92f,.33f));
        Vector3 start=transform.position; Vector3 to=center+Vector3.ClampMagnitude(landing-center,maxArenaRadius-2f);
        to.y=start.y;
        for(float elapsed=0;elapsed<.38f;elapsed+=Time.deltaTime)
        {
            float t=Mathf.Clamp01(elapsed/.38f);
            transform.position=Vector3.Lerp(start,to,t)+Vector3.up*(Mathf.Sin(t*Mathf.PI)*2.8f);
            yield return null;
        }
        transform.position=to;
        DamageCircle(to,4.3f,secondPhase?4:3);
    }
    IEnumerator GrabSlam()
    {
        if(anim!=null)anim.Play("GrabSlam");
        // Windup + contact check. A miss does not teleport the player into the attack.
        yield return MarkCircle(transform.position+transform.forward*1.4f,3.1f,secondPhase?.38f:.59f,new Color(.95f,.5f,.19f));
        if(player==null||Vector3.Distance(new Vector3(player.position.x,0,player.position.z),new Vector3(transform.position.x,0,transform.position.z))>3.1f)yield break;
        CharacterController controller=player.GetComponent<CharacterController>();
        PlayerMovement move=player.GetComponent<PlayerMovement>();
        // Scripted grip: short, bounded hold, always releases CharacterController.
        bool priorEnabled=controller!=null&&controller.enabled;
        if(move!=null)move.enabled=false;
        try
        {
            Vector3 hold=transform.position+transform.forward*1.2f+Vector3.up*1.5f;
            float elapsed=0f;
            while(elapsed<.33f && player!=null)
            {
                elapsed+=Time.deltaTime;
                if(controller!=null && controller.enabled)controller.Move((hold-player.position)*Mathf.Min(1f,Time.deltaTime*16f));
                yield return null;
            }
            if(player!=null)
            {
                PlayerHealth health=player.GetComponent<PlayerHealth>();
                if(health!=null) health.TakeDamage(Mathf.Max(2,Mathf.CeilToInt((secondPhase?4:3)*power)));
            }
        }
        finally
        {
            if(move!=null){move.enabled=true;move.ReceiveBossImpact(transform.forward,secondPhase?19f:15f,7f,.48f);}
            if(controller!=null && !controller.enabled && priorEnabled)controller.enabled=true;
        }
        yield return new WaitForSeconds(.23f);
    }
    IEnumerator MarkCircle(Vector3 world, float diameter, float seconds, Color color)
    {
        GameObject marker=GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        marker.name="TELEGRAFO_AOE";
        marker.transform.SetParent(transform.parent, true);
        marker.transform.position = new Vector3(world.x,center.y-.38f,world.z);
        marker.transform.localScale = new Vector3(diameter*2f,.035f,diameter*2f);
        Collider col=marker.GetComponent<Collider>(); if(col!=null) col.enabled=false;
        Renderer r=marker.GetComponent<Renderer>(); r.material.color=color;
        telegraphs.Add(marker);
        yield return new WaitForSeconds(seconds);
        telegraphs.Remove(marker);
        if(marker!=null) Destroy(marker);
    }
    IEnumerator MarkLine(Vector3 from, Vector3 forward, float length, float width, float seconds, Color color)
    {
        GameObject marker=GameObject.CreatePrimitive(PrimitiveType.Cube);
        marker.name="TELEGRAFO_CARGA";
        marker.transform.SetParent(transform.parent, true);
        marker.transform.position = new Vector3(from.x,center.y-.35f,from.z) + forward*length*.5f;
        marker.transform.rotation=Quaternion.LookRotation(forward);
        marker.transform.localScale=new Vector3(width,.08f,length);
        Collider col=marker.GetComponent<Collider>();if(col!=null)col.enabled=false;
        marker.GetComponent<Renderer>().material.color=color;
        telegraphs.Add(marker);
        yield return new WaitForSeconds(seconds);
        telegraphs.Remove(marker);
        if(marker!=null) Destroy(marker);
    }
    void DamageCircle(Vector3 world,float radius,int damage)
    {
        if (player == null) return;
        Vector2 p=new Vector2(player.position.x,player.position.z);
        Vector2 target=new Vector2(world.x,world.z);
        if (Vector2.Distance(p,target)<=radius && Mathf.Abs(player.position.y - world.y)<2.8f)
        {
            PlayerHealth h=player.GetComponent<PlayerHealth>();
            if(h!=null)h.TakeDamage(Mathf.Max(1,Mathf.CeilToInt(damage*power)));
            PlayerMovement move=player.GetComponent<PlayerMovement>();
            if(move!=null)move.ReceiveBossImpact(player.position-transform.position, kind==BossGauntlet.BossKind.Kolossos?12f:9f,kind==BossGauntlet.BossKind.Ganon?6f:4f,.22f);
        }
    }
    void ShootAtPlayer(float speed,int damage)
    {
        if(player == null)return;
        Vector3 origin=transform.position+Vector3.up*(bossHeight*.65f);
        Vector3 aim=(player.position+Vector3.up*.6f-origin).normalized;
        Bullet(origin,aim,speed,damage);
    }
    void ShootRadial(int count,float speed,int damage,float offset)
    {
        Vector3 origin=transform.position+Vector3.up*(bossHeight*.5f);
        for (int i=0;i<count;i++)
        {
            float a=(i/(float)count)*Mathf.PI*2+offset*Mathf.Deg2Rad;
            Bullet(origin,new Vector3(Mathf.Sin(a),0,Mathf.Cos(a)),speed,damage);
        }
    }
    void Bullet(Vector3 origin,Vector3 direction,float speed,int damage)
    {
        GameObject g=GameObject.CreatePrimitive(PrimitiveType.Sphere);
        g.name="Boss_Projectile_"+kind;
        g.transform.SetParent(transform.parent, true);
        g.transform.position=origin; g.transform.localScale=Vector3.one*.42f;
        g.GetComponent<Renderer>().material.color = kind==BossGauntlet.BossKind.Kolossos ? Color.green :
            kind==BossGauntlet.BossKind.Ganon ? Color.magenta : Color.yellow;
        Collider c=g.GetComponent<Collider>();c.isTrigger=true;
        Rigidbody body=g.AddComponent<Rigidbody>();body.useGravity=false;body.isKinematic=true;
        EnemyProjectile projectile=g.AddComponent<EnemyProjectile>();
        projectile.direction=direction;projectile.speed=speed;projectile.damage=Mathf.Max(1,Mathf.CeilToInt(damage*power));
        projectile.source=transform;projectile.lifetime=3f;
    }
    void OnDisable()
    {
        StopAllCoroutines();
        foreach(GameObject t in telegraphs)if(t!=null)Destroy(t);
        telegraphs.Clear();
    }
}
