#if UNITY_EDITOR
using System;
using System.IO;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

[InitializeOnLoad]
public sealed class MoleCricketMaterialSetup : AssetPostprocessor
{
    const string ModelName = "MoleCricket_Rigged.fbx";
    static bool queued, busy;
    static MoleCricketMaterialSetup() { Queue(); }

    static void OnPostprocessAllAssets(string[] imported, string[] deleted, string[] moved, string[] movedFrom)
    {
        foreach (string p in imported)
            if (p.EndsWith("/" + ModelName, StringComparison.OrdinalIgnoreCase) ||
                p.EndsWith("/MoleCricket_BaseColor.png", StringComparison.OrdinalIgnoreCase))
            { Queue(); break; }
    }
    static void Queue()
    {
        if (queued || busy) return;
        queued = true;
        EditorApplication.delayCall += () => {
            queued = false;
            if (EditorApplication.isCompiling || EditorApplication.isUpdating) { Queue(); return; }
            RepairAll(false);
        };
    }

    [MenuItem("Tools/Ant Colony/Repair Mole Cricket Materials")]
    static void ManualRepair() { RepairAll(true); }

    static void RepairAll(bool report)
    {
        if (busy) return;
        busy = true;
        int count = 0;
        try
        {
            foreach (string guid in AssetDatabase.FindAssets("MoleCricket_Rigged"))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (!path.EndsWith("/" + ModelName, StringComparison.OrdinalIgnoreCase)) continue;
                string folder = Path.GetDirectoryName(path).Replace('\\', '/');
                if (!folder.EndsWith("/MoleCricket", StringComparison.OrdinalIgnoreCase)) continue;
                if (!AssetDatabase.LoadAssetAtPath<Texture2D>(folder + "/MoleCricket_BaseColor.png")) continue;
                if (Repair(path, folder)) count++;
            }
            if (report) Debug.Log("Mole Cricket: materials assigned to " + count + " model(s).");
        }
        catch (Exception ex) { Debug.LogException(ex); }
        finally { busy = false; }
    }
    static bool Repair(string path, string folder)
    {
        var importer = AssetImporter.GetAtPath(path) as ModelImporter;
        if (!importer) return false;
        bool urp = GraphicsSettings.currentRenderPipeline != null;
        Shader shader = urp ? Shader.Find("Universal Render Pipeline/Lit") : Shader.Find("Standard");
        if (!shader) shader = Shader.Find("Standard");
        if (!shader) { Debug.LogWarning("Mole Cricket: supported Lit shader not found."); return false; }
        string normalPath = folder + "/MoleCricket_Normal.png";
        var normalImporter = AssetImporter.GetAtPath(normalPath) as TextureImporter;
        if (normalImporter && normalImporter.textureType != TextureImporterType.NormalMap)
        {
            normalImporter.textureType = TextureImporterType.NormalMap;
            normalImporter.SaveAndReimport();
        }
        var normal = AssetDatabase.LoadAssetAtPath<Texture2D>(normalPath);
        if (!AssetDatabase.IsValidFolder(folder + "/Materials")) AssetDatabase.CreateFolder(folder, "Materials");
        string[] names = { "MoleCricket_Chitin" };
        string[] tex = { "MoleCricket_BaseColor.png" };
        var previous = importer.GetExternalObjectMap();
        bool changed = false;
        for (int i = 0; i < names.Length; i++)
        {
            Texture2D albedo = AssetDatabase.LoadAssetAtPath<Texture2D>(folder + "/" + tex[i]);
            if (!albedo) { Debug.LogError("Mole Cricket missing texture: " + tex[i]); return false; }
            string matPath = folder + "/Materials/" + names[i] + ".mat";
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            if (!mat)
            {
                mat = new Material(shader) { name = names[i] };
                AssetDatabase.CreateAsset(mat, matPath);
            }
            else if (mat.shader != shader) mat.shader = shader;
            if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", albedo);
            if (mat.HasProperty("_MainTex")) mat.SetTexture("_MainTex", albedo);
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", Color.white);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", Color.white);
            if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", 0f);
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", i == 2 ? .38f : .42f);
            if (mat.HasProperty("_Glossiness")) mat.SetFloat("_Glossiness", i == 2 ? .38f : .42f);
            if (i == 0 && normal && mat.HasProperty("_BumpMap"))
            {
                mat.SetTexture("_BumpMap", normal);
                mat.SetFloat("_BumpScale", .65f);
                mat.EnableKeyword("_NORMALMAP");
            }
            EditorUtility.SetDirty(mat);
            var id = new AssetImporter.SourceAssetIdentifier(typeof(Material), names[i]);
            if (!previous.TryGetValue(id, out var current) || current != mat)
            { importer.AddRemap(id, mat); changed = true; }
        }
        if (importer.animationType != ModelImporterAnimationType.Generic)
        { importer.animationType = ModelImporterAnimationType.Generic; changed = true; }
        if (!importer.importAnimation) { importer.importAnimation = true; changed = true; }
        var clips = new List<ModelImporterClipAnimation>(importer.clipAnimations);
        foreach (var take in importer.defaultClipAnimations)
        {
            if (!clips.Exists(c => c.takeName == take.takeName))
            { clips.Add(take); changed = true; }
        }
        foreach (var clip in clips)
        {
            string n = (clip.name + "|" + clip.takeName).ToUpperInvariant();
            string target = n.EndsWith("IDLE") ? "IDLE" : n.EndsWith("WALK") ? "WALK" :
                n.EndsWith("ATTACK") ? "ATTACK" : n.EndsWith("DEATH") ? "DEATH" : clip.name;
            bool loop = target == "IDLE" || target == "WALK";
            if (clip.name != target || clip.loopTime != loop)
            { clip.name = target; clip.loopTime = loop; changed = true; }
            if (target == "DEATH" && (!clip.lockRootRotation || !clip.lockRootHeightY || !clip.lockRootPositionXZ))
            { clip.lockRootRotation = true; clip.lockRootHeightY = true; clip.lockRootPositionXZ = true; changed = true; }
        }
        if (changed && clips.Count > 0) importer.clipAnimations = clips.ToArray();
        if (changed) importer.SaveAndReimport();
        AssetDatabase.SaveAssets();
        return true;
    }
}
#endif


