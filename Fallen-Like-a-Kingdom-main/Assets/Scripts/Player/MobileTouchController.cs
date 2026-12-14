using UnityEngine;
using UnityEngine.InputSystem;

// FLAK 0.9.4 - Controlador Táctil Universal (Compatible con New Input System + Emulación Táctil)
[RequireComponent(typeof(PlayerMovement))]
public class MobileTouchController : MonoBehaviour
{
    private PlayerMovement movement;
    private Vector2 touchInput = Vector2.zero;

    void Awake()
    {
        movement = GetComponent<PlayerMovement>();
    }

    void OnGUI()
    {
        if (PauseMenu.InTitle || PauseMenu.IsPaused) return;

        float sw = Screen.width;
        float sh = Screen.height;
        float scale = Mathf.Clamp(sh / 900f, 0.8f, 1.5f);

        GUI.skin.button.fontSize = Mathf.RoundToInt(16f * scale);

        Color oldColor = GUI.color;
        GUI.color = new Color(1f, 1f, 1f, 0.9f);

        touchInput = Vector2.zero;

        // --- CONTROLES DE MOVIMIENTO (Izquierda) ---
        float btnSize = 85f * scale;
        float startX = 40f * scale;
        float startY = sh - (270f * scale);

        Rect rUp = new Rect(startX + btnSize, startY, btnSize, btnSize);
        Rect rDown = new Rect(startX + btnSize, startY + btnSize * 2f, btnSize, btnSize);
        Rect rLeft = new Rect(startX, startY + btnSize, btnSize, btnSize);
        Rect rRight = new Rect(startX + btnSize * 2f, startY + btnSize, btnSize, btnSize);
        Rect rJump = new Rect(sw - (190f * scale), sh - (220f * scale), 95f * scale, 95f * scale);

        // Detectar toques usando tanto GUI.RepeatButton (gracias a la emulación táctil activada) como toque directo
        if (GUI.RepeatButton(rUp, "▲") || IsPressed(rUp)) touchInput.y = 1f;
        if (GUI.RepeatButton(rDown, "▼") || IsPressed(rDown)) touchInput.y = -1f;
        if (GUI.RepeatButton(rLeft, "◄") || IsPressed(rLeft)) touchInput.x = -1f;
        if (GUI.RepeatButton(rRight, "►") || IsPressed(rRight)) touchInput.x = 1f;

        if (GUI.Button(rJump, "SALTAR") || IsPressed(rJump))
        {
            if (movement != null) movement.TriggerJump();
        }

        GUI.color = oldColor;
    }

    bool IsPressed(Rect rect)
    {
        // Comprobar toques de pantalla táctil directa
        if (Touchscreen.current != null)
        {
            foreach (var t in Touchscreen.current.touches)
            {
                if (t.press.isPressed)
                {
                    Vector2 p = t.position.ReadValue();
                    Vector2 guiP = new Vector2(p.x, Screen.height - p.y);
                    if (rect.Contains(guiP)) return true;
                }
            }
        }
        #pragma warning disable 0618
        if (Input.touchCount > 0)
        {
            for (int i = 0; i < Input.touchCount; i++)
            {
                Vector2 p = Input.GetTouch(i).position;
                Vector2 guiP = new Vector2(p.x, Screen.height - p.y);
                if (rect.Contains(guiP)) return true;
            }
        }
        if (Input.GetMouseButton(0))
        {
            Vector2 p = Input.mousePosition;
            Vector2 guiP = new Vector2(p.x, Screen.height - p.y);
            if (rect.Contains(guiP)) return true;
        }
        #pragma warning restore 0618

        return false;
    }

    public Vector2 GetTouchInput()
    {
        return touchInput;
    }
}
