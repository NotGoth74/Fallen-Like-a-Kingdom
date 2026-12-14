using UnityEngine;
// Solo controla la presentacion, nunca las colisiones o el movimiento principal.
public class ModelPresentation : MonoBehaviour
{
    public Transform actor;
    public bool isNight;
    public bool isFlying;
    public bool proceduralFallback=true;
    private Animator animator;
    private Vector3 lastPosition;
    private Quaternion baseRotation;
    private float lastAttack=-10f, lastHit=-10f;
    private string state="";
    private float timeSinceStart;
    private float smoothSpeed;
    private float airborneSince = -1f;
    void Start()
    {
        if (actor==null) actor=transform.parent;
        animator=GetComponentInChildren<Animator>(true);
        if (animator!=null)
        {
            string key=gameObject.name.Replace("Modelo_", "").Replace("Visual_", "");
            // El nombre de prefab puede tener (Clone); la asignacion explicita ocurre al instanciar.
            if (animator.runtimeAnimatorController==null)
            {
                RuntimeAnimatorController controller=Resources.Load<RuntimeAnimatorController>("FallenModels/Animators/"+key);
                if (controller!=null) animator.runtimeAnimatorController=controller;
            }
            animator.applyRootMotion=false;
        }
        lastPosition=actor!=null?actor.position:transform.position;
        baseRotation=transform.localRotation;
        Play("Idle");
    }
    public void Configure(string resourceName,Transform controlled,bool player,bool flying)
    {
        actor=controlled;isNight=player;isFlying=flying;
        Animator a=GetComponentInChildren<Animator>(true);
        if (a==null) a=gameObject.AddComponent<Animator>();
        if (a!=null)
        {
            RuntimeAnimatorController ctrl=Resources.Load<RuntimeAnimatorController>("FallenModels/Animators/"+resourceName);
            if (ctrl!=null) a.runtimeAnimatorController=ctrl;
            a.applyRootMotion=false;
        }
    }
    void Update()
    {
        if (actor==null || Time.timeScale==0f) return;
        timeSinceStart+=Time.deltaTime;
        Vector3 change=actor.position-lastPosition;lastPosition=actor.position;
        float rawSpeed=new Vector2(change.x,change.z).magnitude / Mathf.Max(Time.deltaTime,.0001f);
        smoothSpeed=Mathf.Lerp(smoothSpeed,rawSpeed,1f-Mathf.Exp(-10f*Time.deltaTime));
        float speed=smoothSpeed;
        if (isNight) UpdateNight(speed);
        else if (Time.time-lastHit<.45f) Play("Hit");
        else if (Time.time-lastAttack<.48f) Play("Attack");
        else Play(speed>.45f?(isFlying?"Fly":"Walk"):"Idle");
        // Night no tiene clips en su FBX: animacion de presentacion sutil, sin alterar su esqueleto.
        if (proceduralFallback && (animator==null || animator.runtimeAnimatorController==null))
        {
            float bob=speed>.45f?Mathf.Sin(timeSinceStart*11f)*.025f:Mathf.Sin(timeSinceStart*2f)*.012f;
            transform.localRotation=baseRotation*Quaternion.Euler(bob*70f,0f, Mathf.Sin(timeSinceStart*3f)*1.2f);
        }
    }
    private string action = "";
    private float actionUntil = 0f;
    private bool previouslyGrounded = true;

    void UpdateNight(float speed)
    {
        if (animator==null || animator.runtimeAnimatorController==null) return;
        if (Time.time-lastHit < .46f) { Play("Hit"); return; }
        if (Time.time < actionUntil) { Play(action); return; }
        if (actor == null) return;
        GrapplingHook hook = actor.GetComponent<GrapplingHook>();
        if (hook != null && hook.IsPulling) { Play("Grapple"); return; }
        CharacterController cc = actor.GetComponent<CharacterController>();
        if (cc != null)
        {
            if (!cc.isGrounded)
            {
                if (previouslyGrounded) airborneSince=Time.time;
                Play(cc.velocity.y > .3f ? "Jump" : "Fall");
                previouslyGrounded=false;
                return;
            }
            if (!previouslyGrounded)
            {
                previouslyGrounded=true;
                // Evita disparar la animacion de aterrizaje por minimos desniveles del suelo.
                if (airborneSince>=0f && Time.time-airborneSince>.35f)
                {
                    QueueAction("Land",.15f);
                    Play("Land");
                    return;
                }
            }
        }
        if (speed > 6.5f) Play("Sprint");
        else if (speed > 3.5f) Play("Run");
        else if (speed > .35f) Play("Walk");
        else Play("Idle");
    }
    void QueueAction(string requested, float seconds)
    {
        action=requested;
        actionUntil=Time.time+seconds;
        state="";
    }
    public void PlayShoot()
    {
        CharacterController cc=actor!=null?actor.GetComponent<CharacterController>():null;
        string requested=cc!=null && !cc.isGrounded?"ShootJump":"Shoot";
        QueueAction(requested,.19f);
    }
    public void PlayMelee(int comboStep)
    {
        QueueAction("CQC"+Mathf.Clamp(comboStep,1,3),.25f);
    }
    void Play(string requested)
    {
        if (state==requested) return;
        if (animator==null || animator.runtimeAnimatorController==null) return;
        if (!animator.HasState(0,Animator.StringToHash(requested)))
        {
            if (requested=="Fly" && animator.HasState(0,Animator.StringToHash("Walk"))) requested="Walk";
            else return;
        }
        state=requested;
        animator.CrossFadeInFixedTime(requested,.13f);
    }
    public void Attack() {if(isNight) QueueAction("Shoot",.2f);else {lastAttack=Time.time;state="";}}
    public void Hit() {lastHit=Time.time;state="";}
}
