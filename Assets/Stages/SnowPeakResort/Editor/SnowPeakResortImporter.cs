#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>Builds the collision-ready stage prefab without modifying an open scene.</summary>
public static class SnowPeakResortImporter
{
    private const string Folder = "Assets/Stages/SnowPeakResort";
    [Serializable] private class Manifest { public MaterialInfo[] materials; public ObjectInfo[] objects; }
    [Serializable] private class MaterialInfo { public string name; public float[] color; public float roughness; public float emission; }
    [Serializable] private class ObjectInfo { public string name; public string collider; public string tag; public bool isStatic; }

    [MenuItem("Tools/Snow Peak Resort/Build Stage Prefab")]
    public static void Build()
    {
        var manifestAsset = AssetDatabase.LoadAssetAtPath<TextAsset>(Folder + "/import_manifest.json");
        if (manifestAsset == null) throw new InvalidOperationException("Snow Peak import_manifest.json is missing.");
        var manifest = JsonUtility.FromJson<Manifest>(manifestAsset.text);
        var importer = AssetImporter.GetAtPath(Folder + "/SnowPeakResort.fbx") as ModelImporter;
        if (importer == null) throw new InvalidOperationException("SnowPeakResort.fbx has not been imported.");
        importer.globalScale = 1;
        importer.importCameras = false;
        importer.importLights = false;
        importer.importAnimation = false;
        importer.generateSecondaryUV = true;
        importer.SaveAndReimport();
        var shader = Shader.Find("Standard");
        if (shader == null) throw new InvalidOperationException("This stage is configured for the project's Built-in Standard shader.");
        if (!AssetDatabase.IsValidFolder(Folder + "/Materials")) AssetDatabase.CreateFolder(Folder, "Materials");
        var materials = new Dictionary<string, Material>();
        foreach (var entry in manifest.materials)
        {
            string path = Folder + "/Materials/" + entry.name + ".mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(shader);
                AssetDatabase.CreateAsset(material, path);
            }
            material.shader = shader;
            // Manifest colors are Blender scene-linear values; Unity's Standard color is sRGB.
            Color linear = new Color(entry.color[0], entry.color[1], entry.color[2], 1);
            material.color = linear.gamma;
            material.SetFloat("_Glossiness", 1f - entry.roughness);
            if (entry.emission > 0)
            {
                material.EnableKeyword("_EMISSION");
                material.SetColor("_EmissionColor", linear * entry.emission);
            }
            else
            {
                material.DisableKeyword("_EMISSION");
                material.SetColor("_EmissionColor", Color.black);
            }
            EditorUtility.SetDirty(material);
            materials[entry.name] = material;
        }

        var scene = EditorSceneManager.NewPreviewScene();
        GameObject root = null;
        try
        {
            root = new GameObject("SnowPeakResort_Stage");
            SceneManager.MoveGameObjectToScene(root, scene);
            var modelAsset = AssetDatabase.LoadAssetAtPath<GameObject>(Folder + "/SnowPeakResort.fbx");
            var model = (GameObject)PrefabUtility.InstantiatePrefab(modelAsset, scene);
            PrefabUtility.UnpackPrefabInstance(model, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            model.transform.SetParent(root.transform, false);
            model.name = "ModelAxisCorrection";
            var transforms = model.GetComponentsInChildren<Transform>(true);
            var spawn = transforms.Single(t => t.name == "EX_PlayerSpawn");
            Vector3 expected = new Vector3(-51.6489f, 17.5426f, -45.6491f);
            Vector3 actual = root.transform.InverseTransformPoint(spawn.position);
            if (Vector3.Distance(Quaternion.Euler(0, 180, 0) * actual, expected) < Vector3.Distance(actual, expected))
                model.transform.localRotation = Quaternion.Euler(0, 180, 0) * model.transform.localRotation;
            actual = root.transform.InverseTransformPoint(spawn.position);
            if (Vector3.Distance(actual, expected) > 0.05f)
                throw new InvalidOperationException("FBX axis verification failed: PlayerSpawn=" + actual + "; expected=" + expected);

            var objects = manifest.objects.ToDictionary(e => e.name);
            var tags = new HashSet<string>(UnityEditorInternal.InternalEditorUtility.tags);
            foreach (var transform in transforms)
            {
                var obj = transform.gameObject;
                if (objects.TryGetValue(obj.name, out var entry))
                {
                    if (!string.IsNullOrEmpty(entry.tag))
                    {
                        if (!tags.Contains(entry.tag)) throw new InvalidOperationException("Required project tag is missing: " + entry.tag);
                        obj.tag = entry.tag;
                    }
                    var filter = obj.GetComponent<MeshFilter>();
                    if (entry.collider == "BoxCollider" && filter != null)
                    {
                        var box = obj.AddComponent<BoxCollider>();
                        box.center = filter.sharedMesh.bounds.center;
                        box.size = filter.sharedMesh.bounds.size;
                    }
                    else if (entry.collider == "MeshCollider non-convex" && filter != null)
                        obj.AddComponent<MeshCollider>().sharedMesh = filter.sharedMesh;
                    if (entry.isStatic)
                        GameObjectUtility.SetStaticEditorFlags(obj, StaticEditorFlags.BatchingStatic | StaticEditorFlags.OccluderStatic | StaticEditorFlags.OccludeeStatic);
                    else GameObjectUtility.SetStaticEditorFlags(obj, 0);
                }
                var renderer = obj.GetComponent<MeshRenderer>();
                if (renderer != null)
                {
                    renderer.sharedMaterials = renderer.sharedMaterials.Select(m => m != null && materials.TryGetValue(m.name, out var replacement) ? replacement : m).ToArray();
                    if (renderer.sharedMaterials.Any(m => m == null)) throw new InvalidOperationException("Missing material on " + obj.name);
                }
                if (obj.name.StartsWith("EX_", StringComparison.Ordinal)) obj.name = obj.name.Substring(3);
            }
            if (transforms.Count(t => t.name.StartsWith("GoalSocket_", StringComparison.Ordinal)) != 126)
                throw new InvalidOperationException("Expected exactly 126 GoalSockets.");
            root.transform.position = new Vector3(714.5f, 0, 88.5f);
            PrefabUtility.SaveAsPrefabAsset(root, Folder + "/SnowPeakResort_Stage.prefab");
            AssetDatabase.SaveAssets();
            Debug.Log("Snow Peak Resort: collision-ready prefab created; 126 sockets and 42 cargo models. Connect the existing game's delivery/player systems per README_JA.md.");
        }
        finally
        {
            if (root != null) UnityEngine.Object.DestroyImmediate(root);
            EditorSceneManager.ClosePreviewScene(scene);
        }
    }
}
#endif
