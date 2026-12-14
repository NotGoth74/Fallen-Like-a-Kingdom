using UnityEngine;
using UnityEngine.InputSystem;

// Control inspirado en plataformas 3D: aceleracion, control aereo, salto tolerante y camara relativa.
[RequireComponent(typeof(CharacterController))]
public class PlayerMovement : MonoBehaviour
{
    [Header("Desplazamiento")]
    public float moveSpeed = 5f;
    public float runSpeed = 8f;
    public float acceleration = 24f;
    public float airAcceleration = 11f;
    public float turnSpeed = 14f;
    [Header("Salto")]
    public float jumpHeight = 2f;
    public float gravity = -23f;
    public float coyoteTime = .12f;
    public float jumpBuffer = .13f;
    public float jumpCut = .55f;

    private CharacterController controller;
    private Vector3 horizontalVelocity;
    private Vector3 impactVelocity;
    private float staggerUntil;
    private float verticalVelocity;
    private float lastGrounded = -10f;
    private float lastJumpPressed = -10f;
    private bool jumpedSinceGround;
    private bool airJumpConsumed;
    private bool wasGrounded;
    public bool IsGrounded { get { return controller != null && controller.isGrounded; } }
    public Vector3 CurrentVelocity { get { return horizontalVelocity + Vector3.up * verticalVelocity; } }

    void Awake() { controller = GetComponent<CharacterController>(); }

    void Update()
    {
        if (Time.timeScale == 0f) return;
        if (Time.time < staggerUntil)
        {
            // Boss knockback must not suspend gravity or leave Night floating.
            if (controller.isGrounded && verticalVelocity < 0f) verticalVelocity = -2f;
            verticalVelocity += gravity * Time.deltaTime;
            CollisionFlags hit = controller.Move((impactVelocity + Vector3.up * verticalVelocity) * Time.deltaTime);
            if ((hit & CollisionFlags.Above) != 0 && verticalVelocity > 0f) verticalVelocity = 0f;
            impactVelocity = Vector3.MoveTowards(impactVelocity, Vector3.zero, 15f * Time.deltaTime);
            return;
        }
        Keyboard kb = Keyboard.current;
        bool grounded = controller.isGrounded;
        if (grounded)
        {
            lastGrounded = Time.time;
            if (!wasGrounded) { jumpedSinceGround = false; airJumpConsumed = false; }
            if (verticalVelocity < 0f) verticalVelocity = -2f;
        }
        wasGrounded = grounded;
        if (kb != null && kb.spaceKey.wasPressedThisFrame) lastJumpPressed = Time.time;

        Vector2 input = Vector2.zero;
        if (kb != null)
        {
            if (kb.wKey.isPressed) input.y++;
            if (kb.sKey.isPressed) input.y--;
            if (kb.dKey.isPressed) input.x++;
            if (kb.aKey.isPressed) input.x--;
        }

        // Integración de controles táctiles móviles (FLAK 0.9.1)
        MobileTouchController touch = GetComponent<MobileTouchController>();
        if (touch != null && touch.GetTouchInput().sqrMagnitude > 0.01f)
        {
            input = touch.GetTouchInput();
        }
        input = Vector2.ClampMagnitude(input, 1f);
        Transform cam = Camera.main != null ? Camera.main.transform : null;
        Vector3 forward = cam != null ? cam.forward : Vector3.forward;
        Vector3 right = cam != null ? cam.right : Vector3.right;
        forward.y = 0f; right.y = 0f; forward.Normalize(); right.Normalize();
        Vector3 desired = (forward * input.y + right * input.x).normalized;
        bool running = kb.leftShiftKey.isPressed || kb.rightShiftKey.isPressed;
        float speed = running ? runSpeed : moveSpeed;
        horizontalVelocity = Vector3.MoveTowards(horizontalVelocity, desired * (speed * input.magnitude),
            (grounded ? acceleration : airAcceleration) * Time.deltaTime);

        // En combate se apunta hacia la direccion de la camara; fuera de combate gira al moverse.
        bool aiming = Mouse.current != null && Mouse.current.leftButton.isPressed;
        Vector3 facing = aiming && cam != null ? forward : desired;
        if (facing.sqrMagnitude > .02f)
            transform.rotation = Quaternion.Slerp(transform.rotation,
                Quaternion.LookRotation(facing, Vector3.up), turnSpeed * Time.deltaTime);

        if (Time.time - lastJumpPressed < jumpBuffer &&
            (grounded || (!jumpedSinceGround && Time.time - lastGrounded < coyoteTime)))
        {
            verticalVelocity = Mathf.Sqrt(Mathf.Max(.1f, jumpHeight) * -2f * gravity);
            jumpedSinceGround = true;
            lastJumpPressed = -10f;
        }
        else if (Time.time - lastJumpPressed < jumpBuffer && !grounded)
        {
            NightAbilities night = GetComponent<NightAbilities>();
            if (night != null && night.TryAirJump())
            {
                verticalVelocity = Mathf.Sqrt(Mathf.Max(.1f, jumpHeight) * -2f * gravity);
                airJumpConsumed = true;
                lastJumpPressed = -10f;
            }
        }
        if (kb.spaceKey.wasReleasedThisFrame && verticalVelocity > 0f)
            verticalVelocity *= jumpCut;
        verticalVelocity += gravity * Time.deltaTime;
        CollisionFlags flags = controller.Move((horizontalVelocity + Vector3.up * verticalVelocity + impactVelocity) * Time.deltaTime);
        impactVelocity=Vector3.MoveTowards(impactVelocity,Vector3.zero,14f*Time.deltaTime);
        if ((flags & CollisionFlags.Above) != 0 && verticalVelocity > 0) verticalVelocity = 0;
    }

    public void ReceiveBossImpact(Vector3 direction, float force, float lift, float staggerSeconds)
    {
        direction.y=0f; if(direction.sqrMagnitude<.0001f) direction=transform.forward;
        impactVelocity=direction.normalized*force+Vector3.up*lift;
        staggerUntil=Mathf.Max(staggerUntil,Time.time+staggerSeconds);
    }
    public void ResetVelocity() { impactVelocity=Vector3.zero; staggerUntil=0f; horizontalVelocity = Vector3.zero; verticalVelocity = -2f; jumpedSinceGround = false; airJumpConsumed = false; lastJumpPressed = -10f; }
    public void SetVerticalVelocity(float velocity) { verticalVelocity = velocity; }
    public void TriggerJump() { lastJumpPressed = Time.time; }
}
