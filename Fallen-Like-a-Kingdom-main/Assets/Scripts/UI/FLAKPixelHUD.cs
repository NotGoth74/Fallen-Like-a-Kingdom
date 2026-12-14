using System;
using UnityEngine;
using UnityEngine.InputSystem;

// FLAK 0.8.7+ - HUD de corazones y estadisticas pixel art.
// Lee datos reales del jugador; NO modifica la logica de vida ni de combate.
public class FLAKPixelHUD : MonoBehaviour
{
    private PlayerHealth hp;
    private PlayerCombat combat;
    private PlayerMovement movement;
    private GrapplingHook grapple;
    private RunCardManager cards;
    private bool showStats;
    private Texture2D fullHeart, halfHeart, emptyHeart, panel, border, row, emblem;
    private Texture2D[] icons = new Texture2D[12];
    private Texture2D[] labels = new Texture2D[12];
    private Texture2D[] numbers = new Texture2D[10];
    private GUIStyle subLabel;

    private static readonly string[] keys = {
        "dano_melee", "dano_distancia", "municion", "recarga", "cadencia", "velocidad",
        "salto", "gancho", "defensa", "suerte", "prob_critica", "dano_critico"
    };

    private static Texture2D Load(string path) => Resources.Load<Texture2D>("FLAKHUD/" + path);

    void Awake()
    {
        hp = GetComponent<PlayerHealth>();
        combat = GetComponent<PlayerCombat>();
        movement = GetComponent<PlayerMovement>();
        grapple = GetComponent<GrapplingHook>();
        cards = GetComponent<RunCardManager>();
        fullHeart = Load("06_Corazones/corazon_completo");
        halfHeart = Load("06_Corazones/corazon_medio");
        emptyHeart = Load("06_Corazones/corazon_vacio");
        panel = Load("04_Marcos/panel_fondo");
        border = Load("04_Marcos/panel_contorno");
        row = Load("04_Marcos/fila_estadistica");
        emblem = Load("04_Marcos/emblema");
        for (int i = 0; i < keys.Length; i++)
        {
            icons[i] = Load("01_Iconos/" + keys[i]);
            labels[i] = Load("05_Etiquetas/" + keys[i]);
        }
        for (int i = 0; i < 10; i++) numbers[i] = Load("02_Numeros/" + i);
    }

    void Update()
    {
        if (PauseMenu.InTitle || PauseMenu.IsPaused) return;
        if (Keyboard.current != null && Keyboard.current.hKey.wasPressedThisFrame)
            showStats = !showStats;
    }

    private static void Draw(Texture2D texture, Rect rect)
    {
        if (texture != null) GUI.DrawTexture(rect, texture, ScaleMode.StretchToFill, true);
    }

    private void DrawPixelValue(string value, float right, float y, float scale)
    {
        float width = 0f;
        foreach (char ch in value)
            width += (ch >= '0' && ch <= '9' ? 7f : 5f) * scale;
        float x = right - width;
        foreach (char ch in value)
        {
            if (ch >= '0' && ch <= '9' && numbers[ch-'0'] != null)
                Draw(numbers[ch-'0'], new Rect(x,y,7f*scale,11f*scale));
            else
            {
                string suffix = ch == '/' ? "03_Simbolos/barra" : ch == '%' ? "03_Simbolos/porcentaje" :
                                ch == '.' ? "03_Simbolos/punto" : ch == '-' ? "03_Simbolos/menos" : "";
                Texture2D t = suffix.Length > 0 ? Load(suffix) : null;
                if (t != null) Draw(t,new Rect(x,y,5f*scale,11f*scale));
            }
            x += (ch >= '0' && ch <= '9' ? 7f : 5f)*scale;
        }
    }

    private string StatValue(int i)
    {
        switch(i)
        {
            case 0: return combat != null ? combat.meleeDamage.ToString() : "";
            case 1: return combat != null ? combat.bulletDamage.ToString() : "";
            case 2: return combat != null ? combat.Ammo + "/" + combat.maxAmmo : "";
            // La demo no tiene estadisticas de recarga/defensa/critico/suerte implementadas.
            case 4: return combat != null ? (1f / Mathf.Max(.05f, combat.fireInterval * combat.FireIntervalMultiplier)).ToString("0.0") : "";
            case 5: return movement != null ? movement.runSpeed.ToString("0.0") : "";
            case 6: return movement != null ? movement.jumpHeight.ToString("0.0") : "";
            case 7: return grapple != null ? grapple.maxRange.ToString("0.0") : "";
            default: return "";
        }
    }

    void OnGUI()
    {
        if (PauseMenu.InTitle || PauseMenu.IsPaused || hp == null || (cards != null && cards.IsChoosing)) return;
        GUI.depth = -8;
        float scale = Mathf.Clamp(Screen.height / 900f, .85f, 1.6f);
        float x = 12f;
        float y = 12f;
        // Cada punto de vida equivale a un corazon entero. Sprites de medio corazon
        // disponibles para una futura ampliacion con vida fraccionaria.
        int max = Mathf.Clamp(hp.maxHealth,1,48);
        int life = Mathf.Clamp(hp.CurrentHealth,0,max);
        float sz = 24f * scale, space = 2f * scale;
        for(int i=0; i<max; i++)
        {
            int r = i / 12, c = i % 12;
            Draw(i < life ? fullHeart : emptyHeart,
                 new Rect(x + c*(sz+space), y+r*(sz+space),sz,sz));
        }
        int rows = (max + 11)/12;
        if (subLabel == null)
        {
            subLabel = new GUIStyle(GUI.skin.label);
            subLabel.fontSize = Mathf.RoundToInt(12f*scale);
            subLabel.fontStyle = FontStyle.Bold;
            subLabel.normal.textColor = new Color(.99f,.90f,.75f);
        }
        float infoY = y + rows*(sz+space) + 4f;
        string info = "PV " + hp.CurrentHealth + "/" + hp.maxHealth;
        if(combat != null) info += "     MUNICION " + combat.Ammo + "/" + combat.maxAmmo;
        GUI.Label(new Rect(x,infoY,520f*scale,22f*scale),info,subLabel);
        GUI.Label(new Rect(x,infoY+18*scale,400f*scale,19f*scale),"H: ESTADISTICAS",subLabel);
        if (!showStats) return;

        float top = infoY + 41f*scale;
        float pw=240f*scale, ph=364f*scale;
        if (top+ph > Screen.height-8f) top = Mathf.Max(4f,Screen.height-ph-8f);
        Draw(panel,new Rect(x,top,pw,ph));
        for(int i=0;i<keys.Length;i++)
        {
            float rowY=top+(12f+i*28f)*scale;
            Draw(row,new Rect(x+7*scale,rowY,226*scale,28*scale));
            Draw(icons[i],new Rect(x+9*scale,rowY+2*scale,24*scale,24*scale));
            if(labels[i]!=null)
                Draw(labels[i],new Rect(x+38*scale,rowY+8*scale,labels[i].width*scale,11*scale));
            DrawPixelValue(StatValue(i),x+(226f)*scale,rowY+8f*scale,scale);
        }
        Draw(border,new Rect(x,top,pw,ph));
        Draw(emblem,new Rect(x+(240f-36f)*.5f*scale,top-11f*scale,36f*scale,22f*scale));
    }
}
