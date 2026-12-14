using UnityEngine;

// Bridges gameplay attack windows to real FBX animation states.
// Physics/health stay on the logical boss object; visual rig is independent.
public class BossAnimationBridge : MonoBehaviour
{
    private Animator animator;
    public void Bind(GameObject model, string resourceStem)
    {
        animator=model.GetComponentInChildren<Animator>(true);
        if (animator==null) animator=model.AddComponent<Animator>();
        RuntimeAnimatorController controller=Resources.Load<RuntimeAnimatorController>("FallenModels/Animators/"+resourceStem);
        if(controller!=null) { animator.runtimeAnimatorController=controller; animator.applyRootMotion=false; Play("Idle"); }
        else Debug.LogWarning("Animator not generated for "+resourceStem+". Run Tools > Fallen Like a Kingdom > Preparar modelos y animaciones FBX.");
    }
    public void Play(string name, float fade=.10f)
    {
        if(animator!=null && animator.runtimeAnimatorController!=null && animator.HasState(0,Animator.StringToHash(name)))
            animator.CrossFade(name,fade,0);
    }
    public void Move(bool moving) { Play(moving?"Walk":"Idle",.18f); }
}
