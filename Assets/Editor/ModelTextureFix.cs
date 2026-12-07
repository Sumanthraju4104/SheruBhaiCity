using System.IO;
using UnityEditor;
using UnityEngine;

namespace SheruBhai.EditorTools
{
    /// <summary>
    /// FBX files from Mixamo carry their textures inside the file. Unity only shows them after they are extracted.
    /// This does it automatically for every model in Assets/Resources/Models, and via the menu on demand.
    /// </summary>
    public class ModelTextureFix : AssetPostprocessor
    {
        const string Folder = "Assets/Resources/Models";

        [MenuItem("Sheru Bhai/Fix Model Textures (extract from FBX)")]
        static void Menu()
        {
            int n = 0;
            foreach (var guid in AssetDatabase.FindAssets("t:Model", new[] { Folder }))
                if (Extract(AssetDatabase.GUIDToAssetPath(guid), true)) n++;
            Debug.Log("ModelTextureFix: processed " + n + " model(s). If a model is still white, check the Console for messages.");
        }

        /// <summary>The colour map of an imported model must be readable so the suit can be recoloured in game.</summary>
        void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith(Folder) || !Path.GetFileNameWithoutExtension(assetPath).EndsWith("_basecolor")) return;
            var ti = (TextureImporter)assetImporter;
            ti.isReadable = true;
            ti.textureCompression = TextureImporterCompression.Uncompressed;
            ti.maxTextureSize = 1024;
            ti.mipmapEnabled = true;
        }

        /// <summary>The model's mesh must be readable so ProceduralPaint can classify its vertices at runtime.</summary>
        void OnPreprocessModel()
        {
            if (!assetPath.StartsWith(Folder)) return;
            var mi = (ModelImporter)assetImporter;
            if (!mi.isReadable) mi.isReadable = true;
        }

        static void OnPostprocessAllAssets(string[] imported, string[] deleted, string[] moved, string[] movedFrom)
        {
            foreach (var path in imported)
            {
                if (!path.StartsWith(Folder) || !path.ToLowerInvariant().EndsWith(".fbx")) continue;
                string tex = TexDir(path);
                if (Directory.Exists(tex) && Directory.GetFiles(tex).Length > 0) continue; // already done
                EditorApplication.delayCall += () => Extract(path, false);
            }
        }

        static string TexDir(string fbxPath)
            => Path.GetDirectoryName(fbxPath).Replace('\\', '/') + "/" + Path.GetFileNameWithoutExtension(fbxPath) + "_Textures";

        static bool Extract(string path, bool force)
        {
            var imp = AssetImporter.GetAtPath(path) as ModelImporter;
            if (imp == null) return false;

            // the Blender/Mixamo file may carry lights and cameras; never import them
            imp.importLights = false;
            imp.importCameras = false;
            imp.importBlendShapes = false;

            string dir = TexDir(path);
            if (!AssetDatabase.IsValidFolder(dir))
                AssetDatabase.CreateFolder(Path.GetDirectoryName(path).Replace('\\', '/'), Path.GetFileNameWithoutExtension(path) + "_Textures");

            bool ok = imp.ExtractTextures(dir);
            AssetDatabase.Refresh();
            imp.SaveAndReimport();
            // link the extracted textures to the FBX's materials
            imp.SearchAndRemapMaterials(ModelImporterMaterialName.BasedOnMaterialName, ModelImporterMaterialSearch.Local);
            imp.SaveAndReimport();
            Debug.Log("ModelTextureFix: " + path + " -> textures extracted to " + dir + " (" + (ok ? "ok" : "nothing to extract / failed") + ")");
            return true;
        }
    }
}
