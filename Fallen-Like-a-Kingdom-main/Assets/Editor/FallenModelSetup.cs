#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

// Configuracion reproducible: menu Tools > Fallen Like a Kingdom > Preparar FBX.
public static class FallenModelSetup
{
    const string FbxFolder="Assets/Resources/FallenModels";
    const string AnimatorFolder="Assets/Resources/FallenModels/Animators";

    [MenuItem("Tools/Fallen Like a Kingdom/Preparar modelos y animaciones FBX")]
    public static void Prepare()
    {
        Directory.CreateDirectory(AnimatorFolder);
        AssetDatabase.Refresh();
        string[] paths=Directory.GetFiles(FbxFolder,"*.fbx");
        int processed=0, clipsTotal=0;
        foreach(string windowsPath in paths)
        {
            string path=windowsPath.Replace('\\','/');
            string model=Path.GetFileNameWithoutExtension(path);
            ModelImporter importer=AssetImporter.GetAtPath(path) as ModelImporter;
            if(importer==null) {Debug.LogWarning("No se pudo importar: "+path);continue;}
            bool hasClips = model!="Night3d";
            bool dirty=false;
            // Generic es tolerante con esqueletos no-humanos de monstruos y conserva curvas propias.
            if(importer.animationType!=ModelImporterAnimationType.Generic) {importer.animationType=ModelImporterAnimationType.Generic;dirty=true;}
            if(importer.importAnimation!=hasClips) {importer.importAnimation=hasClips;dirty=true;}
            if(dirty) importer.SaveAndReimport();
            AnimationClip[] clips=AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>()
                .Where(c=>c!=null && !c.name.StartsWith("__preview__") && !c.name.StartsWith("Take "))
                .GroupBy(c=>c.name).Select(g=>g.First()).ToArray();
            if(hasClips && clips.Length==0)
            {
                // Algunos FBX usan Take 001; no filtramos esos si son los unicos disponibles.
                clips=AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>()
                    .Where(c=>c!=null && !c.name.StartsWith("__preview__"))
                    .GroupBy(c=>c.name).Select(g=>g.First()).ToArray();
            }
            if(!hasClips) {processed++;Debug.Log("Night importado: sin clips incrustados; requiere animaciones externas para locomocion articulada.");continue;}
            string controllerPath=AnimatorFolder+"/"+model+".controller";
            AnimatorController controller=AssetDatabase.LoadAssetAtPath<AnimatorController>(controllerPath);
            if(controller==null) controller=AnimatorController.CreateAnimatorControllerAtPath(controllerPath);
            AnimatorStateMachine machine=controller.layers[0].stateMachine;
            foreach(var state in machine.states) machine.RemoveState(state.state);
            AnimatorState idle=null;
            foreach(AnimationClip clip in clips)
            {
                string lower=clip.name.ToLowerInvariant();
                string label = lower.Contains("grabs lam") ? "GrabSlam" :
                    lower.Contains("grabslam") ? "GrabSlam" :
                    lower.Contains("physicalcombo") ? "PhysicalCombo" :
                    lower.Contains("energyonslaught") ? "EnergyOnslaught" :
                    lower.Contains("seismicstomp") ? "SeismicStomp" :
                    lower.Contains("blitzfrenzy") ? "BlitzFrenzy" :
                    lower.Contains("progressiveadapt") ? "ProgressiveAdapt" :
                    lower.Contains("skewerslam") ? "SkewerSlam" :
                    lower.Contains("apexpounce") ? "ApexPounce" :
                    lower.Contains("feintslash") ? "FeintSlash" :
                    lower.Contains("quickstepdodge") ? "QuickstepDodge" :
                    lower.Contains("parrycounter") ? "ParryCounter" :
                    lower.Contains("darkenergystrike") ? "DarkEnergyStrike" :
                    lower.Contains("phaseshift") ? "PhaseShift" :
                    lower.Contains("defeat") ? "Defeat" :
                    lower.Contains("idle") ? "Idle" :
                    lower.Contains("fly") ? "Fly" :
                    (lower.Contains("walk") || lower.Contains("run")) ? "Walk" :
                    (lower.Contains("attack") || lower.Contains("strike")) ? "Attack" :
                    (lower.Contains("hit") || lower.Contains("hurt")) ? "Hit" : clip.name;
                // Evitar estados duplicados para nombres diferentes de la misma categoria.
                if(machine.states.Any(s=>s.state.name==label))continue;
                AnimatorState state=machine.AddState(label);
                state.motion=clip;
                if(label=="Idle")idle=state;
                // Si una toma debe repetirse, marca Loop Time en el FBX (Animation tab).
                clipsTotal++;
            }
            if(idle!=null)machine.defaultState=idle;
            else if(machine.states.Length>0)machine.defaultState=machine.states[0].state;
            EditorUtility.SetDirty(controller);processed++;
        }
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log($"FLAK modelos: {processed} FBX preparados, {clipsTotal} clips asignados. Abre la escena de demo y pulsa Play.");
        EditorUtility.DisplayDialog("Fallen Like a Kingdom",$"FBX procesados: {processed}\nClips asignados: {clipsTotal}\n\nNight no incluye clips. Las anomalías usarán los clips importados cuando estén presentes.","OK");
    }
}
#endif
