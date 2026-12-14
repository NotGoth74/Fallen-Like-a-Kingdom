#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

// The GLB is imported as a Unity prefab by Unity glTFast.
// This utility finds actual imported AnimationClip subassets and creates a controller
// for the existing ModelPresentation on Night's visual root.
public static class NightAnimatedSetup
{
    private const string ModelPath = "Assets/Resources/FallenModels/Night3d.glb";
    private const string ControllerPath = "Assets/Resources/FallenModels/Animators/Night3d.controller";

    [MenuItem("Tools/Fallen Like a Kingdom/02 Preparar Night animado")]
    public static void Prepare()
    {
        AssetDatabase.Refresh();
        var model = AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath);
        if (model == null)
        {
            EditorUtility.DisplayDialog("Night GLB", "No se importo Night3d.glb. Instala com.unity.cloud.gltfast desde Package Manager y revisa Console.", "OK");
            return;
        }
        AnimationClip[] clips = AssetDatabase.LoadAllAssetsAtPath(ModelPath)
            .OfType<AnimationClip>()
            .Where(c => c != null && !c.name.StartsWith("__preview__") && !c.name.StartsWith("preview_"))
            .GroupBy(c => c.name).Select(g => g.First()).ToArray();
        if (clips.Length == 0)
        {
            EditorUtility.DisplayDialog("Night GLB", "El GLB se importo pero Unity no expuso clips de animacion. Revisa el inspector del GLB y su importador. No se han creado animaciones falsas.", "OK");
            Debug.LogWarning("Night: no se encontraron sub-assets AnimationClip del GLB.");
            return;
        }
        var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath);
        if (controller == null) controller = AnimatorController.CreateAnimatorControllerAtPath(ControllerPath);
        var machine = controller.layers[0].stateMachine;
        foreach (var old in machine.states) machine.RemoveState(old.state);
        var mapping = new [] {
            new []{"Idle","Night_Idle_Breathing"},new []{"Walk","Night_Walk_InPlace"},
            new []{"Run","Night_Run_InPlace"},new []{"Sprint","Night_Sprint_InPlace"},
            new []{"Jump","Night_Jump_Standing"},new []{"Fall","Night_Fall_Loop"},
            new []{"Land","Night_Land_Recovery"},new []{"DoubleJump","Night_DoubleJump_Wings"},
            new []{"Grapple","Night_Grapple_Pull_Loop"},new []{"Shoot","Night_Pistol_Shoot_Stand"},
            new []{"ShootRun","Night_Pistol_Shoot_RunBlend"},new []{"ShootJump","Night_Pistol_Shoot_Jump"},
            new []{"CQC1","Night_CQC_Combo_3Hit"},new []{"CQC2","Night_CQC_FastStrikes"},
            new []{"CQC3","Night_CQC_Combo_3Hit"},new []{"Hit","Night_Hit_Damage"},
            new []{"Climb","Night_WallClimb_Loop"},new []{"Stealth","Night_Special_PhantomStealth"},
            new []{"Ultimate","Night_Special_PersonaUltimate"}
        };
        AnimatorState idle = null;
        int count = 0;
        foreach(var pair in mapping)
        {
            var clip = clips.FirstOrDefault(c => c.name == pair[1]);
            if(clip == null) { Debug.LogWarning("Night no tiene clip: "+pair[1]); continue; }
            var state = machine.AddState(pair[0]); state.motion=clip;
            state.writeDefaultValues = true;
            if(pair[0]=="Idle") idle=state;
            count++;
        }
        if(idle!=null) machine.defaultState=idle;
        EditorUtility.SetDirty(controller);
        AssetDatabase.SaveAssets();
        Debug.Log($"Night: {clips.Length} clips importados, {count} estados del controlador vinculados. Root motion se desactiva al instanciar.");
        EditorUtility.DisplayDialog("Night 0.8.2",$"FBX original preservado en Assets/OriginalModelReference.\nGLB: {clips.Length} clips encontrados.\nAnimator: {count} estados creados.\n\nAbre la escena demo, pulsa Play y comprueba el modelo, materiales y transiciones.","OK");
    }
}
#endif
