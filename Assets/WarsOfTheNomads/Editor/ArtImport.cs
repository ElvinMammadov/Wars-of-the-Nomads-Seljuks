using UnityEditor;
using UnityEngine;

namespace WarsOfTheNomads.EditorTools
{
    // Models under Art/ are exported from Tools/blender with per-face vertex colours: paint them with ValleyPaint and apply the shared material.
    sealed class ArtImport : AssetPostprocessor
    {
        const string Folder = "Assets/WarsOfTheNomads/Art/", Paint = Folder + "Materials/ValleyPaint.mat";

        void OnPreprocessModel()
        {
            if (!assetPath.StartsWith(Folder)) return;
            var importer = (ModelImporter)assetImporter;
            importer.importCameras = false;
            importer.importLights = false;
            importer.animationType = ModelImporterAnimationType.Generic;
            var material = AssetDatabase.LoadAssetAtPath<Material>(Paint);
            if (material != null) importer.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), "ValleyPaint"), material);
        }
    }
}
