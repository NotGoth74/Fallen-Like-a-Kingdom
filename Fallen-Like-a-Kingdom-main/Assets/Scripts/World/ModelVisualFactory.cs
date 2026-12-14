using UnityEngine;
// Carga FBX desde Resources y conserva colliders/IA en sus objetos logicos existentes.
public static class ModelVisualFactory
{
    public static bool Attach(string resourceName,Transform actor,string displayName,bool night=false,bool flying=false,float desiredHeight=0f)
    {
        GameObject model=Resources.Load<GameObject>("FallenModels/"+resourceName);
        if(model==null) {Debug.LogWarning("Modelo FBX no disponible: "+resourceName);return false;}
        GameObject visual=Object.Instantiate(model,actor);
        visual.name=displayName;
        visual.transform.localPosition=Vector3.zero;
        visual.transform.localRotation=Quaternion.identity;
        visual.transform.localScale=Vector3.one;
        foreach (Collider c in visual.GetComponentsInChildren<Collider>(true)) c.enabled=false;
        foreach (Rigidbody body in visual.GetComponentsInChildren<Rigidbody>(true)) {body.isKinematic=true;body.useGravity=false;}
        foreach (Camera cam in visual.GetComponentsInChildren<Camera>(true)) cam.enabled=false;
        foreach (AudioListener listener in visual.GetComponentsInChildren<AudioListener>(true)) listener.enabled=false;
        // El modelo queda aproximadamente a escala humana, con los pies al suelo.
        Renderer[] renderers=visual.GetComponentsInChildren<Renderer>(true);
        Bounds bounds=new Bounds(actor.position,Vector3.zero);
        bool any=false;
        foreach(Renderer r in renderers)
        {
            if(!r.enabled) continue;
            if (!any){bounds=r.bounds;any=true;} else bounds.Encapsulate(r.bounds);
        }
        if(any && bounds.size.y>.0001f)
        {
            float desired=desiredHeight>0f?desiredHeight:(flying?1.65f:(night?1.20f:1.85f));
            float ratio=Mathf.Clamp(desired/bounds.size.y,.025f,30f);
            visual.transform.localScale=Vector3.one*ratio;
            // Recalcular despues de escalar, con actor a rotacion normal.
            bounds=new Bounds(actor.position,Vector3.zero);any=false;
            foreach(Renderer r in renderers)
            {
                if(!r.enabled) continue;
                if(!any){bounds=r.bounds;any=true;} else bounds.Encapsulate(r.bounds);
            }
            if (any)
            {
                float offset=flying? -bounds.center.y+actor.position.y : actor.position.y - bounds.min.y - (night ? .12f : 0f);
                visual.transform.position+=Vector3.up*offset;
            }
        }
        ModelPresentation presentation=visual.AddComponent<ModelPresentation>();
        presentation.Configure(resourceName,actor,night,flying);
        return true;
    }
}
