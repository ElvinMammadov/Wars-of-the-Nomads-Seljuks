using UnityEditor;

namespace WarsOfTheNomads.EditorTools
{
    // Run after re-exporting a commander from Tools/blender/commander.py: builds Art/Resources/Commander_<Name>.prefab for each model.
    public static class CommanderPrefab
    {
        static readonly string[] Names = { "Tughril" };

        [MenuItem("Wars of the Nomads/Rebuild commander prefabs")]
        public static void Build()
        {
            foreach (var name in Names)
                HorseArcherPrefab.Build($"Assets/WarsOfTheNomads/Art/Commanders/{name}.fbx", $"Assets/WarsOfTheNomads/Art/Commanders/{name}.controller", $"Assets/WarsOfTheNomads/Art/Resources/Commander_{name}.prefab");
        }
    }
}
