using System.IO;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace WarsOfTheNomads.EditorTools
{
    // Run after re-exporting HorseArcher.fbx from Tools/blender: refreshes the clip list, controller and Resources prefab.
    public static class HorseArcherPrefab
    {
        const string Model = "Assets/WarsOfTheNomads/Art/Units/HorseArcher.fbx", Controller = "Assets/WarsOfTheNomads/Art/Units/HorseArcher.controller", Prefab = "Assets/WarsOfTheNomads/Art/Resources/HorseArcher.prefab";

        [MenuItem("Wars of the Nomads/Rebuild horse archer prefab")]
        public static void Build() => Build(Model, Controller, Prefab);

        // Shared with CommanderPrefab: sets looping clips, an Idle-first controller and a Resources prefab for one exported model.
        internal static void Build(string Model, string Controller, string Prefab)
        {
            var importer = (ModelImporter)AssetImporter.GetAtPath(Model);
            var clips = importer.defaultClipAnimations;
            foreach (var clip in clips) { clip.name = clip.name.Substring(clip.name.LastIndexOf('|') + 1); clip.loopTime = true; }
            importer.clipAnimations = clips;
            importer.SaveAndReimport();

            AssetDatabase.DeleteAsset(Controller);
            var controller = AnimatorController.CreateAnimatorControllerAtPath(Controller);
            foreach (var asset in AssetDatabase.LoadAllAssetsAtPath(Model))
                if (asset is AnimationClip clip && !clip.name.StartsWith("__preview")) controller.AddMotion(clip).name = clip.name;
            var idle = System.Array.Find(controller.layers[0].stateMachine.states, s => s.state.name == "Idle");
            controller.layers[0].stateMachine.defaultState = idle.state;

            Directory.CreateDirectory(Path.GetDirectoryName(Prefab));
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(Model));
            var animator = instance.GetComponent<Animator>();
            if (animator == null) animator = instance.AddComponent<Animator>();
            foreach (var asset in AssetDatabase.LoadAllAssetsAtPath(Model)) if (asset is Avatar avatar) animator.avatar = avatar;
            Debug.Log("PREFAB importer " + importer.animationType + " avatar " + animator.avatar + " clips " + clips.Length);
            animator.runtimeAnimatorController = controller;
            animator.applyRootMotion = false;
            foreach (var skin in instance.GetComponentsInChildren<SkinnedMeshRenderer>()) { skin.updateWhenOffscreen = false; skin.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; skin.receiveShadows = false; }
            PrefabUtility.SaveAsPrefabAsset(instance, Prefab);
            Object.DestroyImmediate(instance);
            AssetDatabase.SaveAssets();
            Debug.Log("PREFAB " + string.Join(",", System.Array.ConvertAll(controller.layers[0].stateMachine.states, s => s.state.name)));
        }
    }
}
