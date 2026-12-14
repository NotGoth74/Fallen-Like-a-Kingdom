using UnityEngine;
using UnityEngine.InputSystem;

// Las grietas/escaleras permiten subir sin gancho. Collider de trigger grande y destino arriba.
[RequireComponent(typeof(BoxCollider))]
public class ClimbableSurface : MonoBehaviour
{
    public Vector3 topDestination;
    public float ascentSpeed = 5f;
    private CharacterController climber;
    private PlayerMovement movement;
    private bool climbing;
    void Reset() { GetComponent<BoxCollider>().isTrigger = true; }
    void Update()
    {
        if (Time.timeScale == 0f) return;
        if (climber == null) return;
        Keyboard kb = Keyboard.current;
        if (!climbing && kb != null && kb.cKey.wasPressedThisFrame)
        { climbing = true; movement = climber.GetComponent<PlayerMovement>(); if (movement != null) movement.enabled = false; }
        if (!climbing) return;
        if (kb != null && kb.spaceKey.wasPressedThisFrame) { Finish(); return; }
        Vector3 destination = transform.TransformPoint(topDestination);
        climber.Move((destination - climber.transform.position).normalized * Mathf.Min(ascentSpeed * Time.deltaTime, Vector3.Distance(destination, climber.transform.position)));
        if (Vector3.Distance(climber.transform.position, destination) < .4f) Finish();
    }
    void Finish() { climbing = false; if (movement != null) { movement.ResetVelocity(); movement.enabled = true; } }
    void OnTriggerEnter(Collider other) { CharacterController c=other.GetComponent<CharacterController>(); if (c!=null) climber=c; }
    void OnTriggerExit(Collider other) { if (other.GetComponent<CharacterController>() == climber) { Finish(); climber=null; } }
    void OnDisable() { Finish(); }
    void OnGUI() { if (climber != null && !climbing && !PauseMenu.InTitle) GUI.Box(new Rect(Screen.width/2f-145,Screen.height-185,290,35),"C: escalar grieta/escalera"); }
}
