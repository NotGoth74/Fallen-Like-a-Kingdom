using UnityEngine;
// Paleta por pieza: el atlas del modelo antiguo no comparte necesariamente UV con el GLB nuevo.
// No modifica el rig ni los 41 clips de animacion.
public class NightAppearance : MonoBehaviour
{
    public bool applyPalette = true;
    public bool useOldAtlas = false; // Solo para comprobar UV manualmente; predeterminado OFF.
    [ContextMenu("Reaplicar colores de Night")]
    public void Apply()
    {
        if (!applyPalette) return;
        Texture2D oldAtlas=Resources.Load<Texture2D>("NightMaterials/BaseColor");
        foreach(Renderer r in GetComponentsInChildren<Renderer>(true))
        {
            if(r is ParticleSystemRenderer) continue;
            string n=r.gameObject.name.ToLowerInvariant();
            if(n.Contains("gancho") || n.Contains("pistola") || n.Contains("arsene"))continue;
            Color col = new Color(.13f,.15f,.19f);
            if(n.Contains("hair"))col=new Color(.94f,.96f,.99f);
            else if(n.Contains("ear"))col=new Color(.49f,.66f,.85f);
            else if(n.Contains("tail"))col=new Color(.41f,.62f,.86f);
            else if(n.Contains("night_head") || n=="head")col=new Color(.91f,.94f,.96f);
            else if(n.Contains("mask"))col=new Color(.12f,.32f,.53f);
            else if(n.Contains("shirt"))col=new Color(.23f,.34f,.47f);
            else if(n.Contains("coat"))col=new Color(.14f,.15f,.17f);
            else if(n.Contains("body"))col=new Color(.11f,.23f,.38f);
            Shader shader=Shader.Find("Universal Render Pipeline/Lit");
            if(shader==null)shader=Shader.Find("Standard");
            if(shader==null)continue;
            Material mat=new Material(shader);
            mat.name="Night_Palette_"+r.gameObject.name;
            if(useOldAtlas && oldAtlas!=null) {mat.mainTexture=oldAtlas; col=Color.white;}
            if(mat.HasProperty("_BaseColor"))mat.SetColor("_BaseColor",col);
            if(mat.HasProperty("_Color"))mat.SetColor("_Color",col);
            if(mat.HasProperty("_Metallic"))mat.SetFloat("_Metallic",0f);
            if(mat.HasProperty("_Smoothness"))mat.SetFloat("_Smoothness",.24f);
            // Preservar la cantidad de sub-materiales de la malla.
            Material[] originals=r.sharedMaterials;
            Material[] replacement=new Material[Mathf.Max(1,originals.Length)];
            for(int i=0;i<replacement.Length;i++)replacement[i]=mat;
            r.materials=replacement;
        }
    }
    void Start(){Apply();}
}
