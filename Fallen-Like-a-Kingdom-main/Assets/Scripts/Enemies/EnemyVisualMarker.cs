using UnityEngine;
public class EnemyVisualMarker : MonoBehaviour
{
    public string label;
    public bool elite;
    EnemyHealth health;
    static GUIStyle textStyle;
    public static void Show(GameObject go,string label,bool elite)
    {
        var marker=go.AddComponent<EnemyVisualMarker>();marker.label=label;marker.elite=elite;
    }
    void Awake(){health=GetComponent<EnemyHealth>();}
    void OnGUI()
    {
        if(PauseMenu.InTitle || Camera.main==null || health==null || !health.IsAlive) return;
        Vector3 p=Camera.main.WorldToScreenPoint(transform.position+Vector3.up*(elite?2.6f:1.6f));
        if(p.z<=0 || p.z>35f) return;
        float x=p.x-42f,y=Screen.height-p.y;
        GUI.color=new Color(.10f,.10f,.13f,.9f);GUI.DrawTexture(new Rect(x,y,84f,6f),Texture2D.whiteTexture);
        GUI.color=elite?new Color(.82f,.26f,.93f):new Color(.93f,.30f,.35f);
        GUI.DrawTexture(new Rect(x,y,84f*Mathf.Clamp01((float)health.CurrentHealth/Mathf.Max(1,health.maxHealth)),6f),Texture2D.whiteTexture);
        GUI.color=Color.white;
    }
}
