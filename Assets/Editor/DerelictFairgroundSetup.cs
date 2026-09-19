using UnityEngine;
using UnityEditor;
using System.Collections.Generic;

public static class DerelictFairgroundSetup
{
    const string FBX_PATH = "Assets/Stages/DerelictFairground/DerelictFairground.fbx";
    const string PREFAB_PATH = "Assets/Stages/DerelictFairground/DerelictFairground_Stage.prefab";
    const string MAT_DIR = "Assets/Stages/DerelictFairground/Materials";

    // Recovery volume mesh in the FBX is 200 x 4 x 170 m (Blender X, Z, Y), centred 8 m above the prefab origin.
    static readonly Vector3 RecoverySize = new Vector3(200f, 4f, 170f);
    static readonly Vector3 RecoveryCenter = new Vector3(0f, 8f, 0f);

    struct MatSpec
    {
        public Color color; public float smooth; public float metal;
        public MatSpec(float r, float g, float b, float smooth = 0.1f, float metal = 0f) { color = new Color(r, g, b); this.smooth = smooth; this.metal = metal; }
    }

    static readonly Dictionary<string, MatSpec> MatSpecs = new Dictionary<string, MatSpec>()
    {
        {"DF_Asphalt",     new MatSpec(0.16f, 0.16f, 0.17f, 0.08f)},
        {"DF_Concrete",    new MatSpec(0.50f, 0.48f, 0.45f, 0.10f)},
        {"DF_Dirt",        new MatSpec(0.30f, 0.25f, 0.18f, 0.05f)},
        {"DF_Grass",       new MatSpec(0.26f, 0.34f, 0.15f, 0.05f)},
        {"DF_Mud",         new MatSpec(0.12f, 0.11f, 0.09f, 0.55f)},
        {"DF_MetalDark",   new MatSpec(0.20f, 0.20f, 0.22f, 0.45f, 0.6f)},
        {"DF_Rust",        new MatSpec(0.48f, 0.22f, 0.09f, 0.20f, 0.2f)},
        {"DF_RustDark",    new MatSpec(0.28f, 0.13f, 0.07f, 0.15f, 0.15f)},
        {"DF_Wood",        new MatSpec(0.42f, 0.28f, 0.15f, 0.15f)},
        {"DF_WoodOld",     new MatSpec(0.32f, 0.24f, 0.16f, 0.10f)},
        {"DF_Bark",        new MatSpec(0.24f, 0.17f, 0.11f, 0.05f)},
        {"DF_CanvasRed",   new MatSpec(0.62f, 0.13f, 0.12f, 0.20f)},
        {"DF_CanvasWhite", new MatSpec(0.80f, 0.78f, 0.72f, 0.20f)},
        {"DF_CanvasBlue",  new MatSpec(0.16f, 0.30f, 0.48f, 0.20f)},
        {"DF_PaintYellow", new MatSpec(0.75f, 0.60f, 0.12f, 0.35f)},
        {"DF_PaintTeal",   new MatSpec(0.15f, 0.45f, 0.45f, 0.35f)},
        {"DF_Moss",        new MatSpec(0.22f, 0.38f, 0.16f, 0.05f)},
        {"DF_Weed",        new MatSpec(0.30f, 0.42f, 0.16f, 0.05f)},
        {"DF_GlassBroken", new MatSpec(0.55f, 0.70f, 0.75f, 0.75f)},
    };

    static string CargoTag(string n)
    {
        if (n.StartsWith("CARGO_Gondola_") || n.StartsWith("CARGO_BumperCar_")) return "Bigthings";
        if (n.StartsWith("CARGO_DeadTree_")) return "Tree";
        return "Smallthings";
    }

    public static string Build()
    {
        var model = AssetDatabase.LoadAssetAtPath<GameObject>(FBX_PATH);
        if (model == null) return "ERR: FBX not found";
        if (!System.IO.Directory.Exists(MAT_DIR)) System.IO.Directory.CreateDirectory(MAT_DIR);

        var matMap = new Dictionary<string, Material>();
        foreach (var kv in MatSpecs)
        {
            string mp = MAT_DIR + "/" + kv.Key + ".mat";
            Material m = AssetDatabase.LoadAssetAtPath<Material>(mp);
            if (m == null)
            {
                m = new Material(Shader.Find("Standard"));
                AssetDatabase.CreateAsset(m, mp);
            }
            if (m.shader == null || m.shader.name != "Standard") m.shader = Shader.Find("Standard");
            m.color = kv.Value.color;
            m.SetFloat("_Glossiness", kv.Value.smooth);
            m.SetFloat("_Metallic", kv.Value.metal);
            EditorUtility.SetDirty(m);
            matMap[kv.Key] = m;
        }
        AssetDatabase.SaveAssets();

        var root = new GameObject("DerelictFairground_Stage");
        root.transform.position = new Vector3(714.5f, 0f, 88.5f);
        root.transform.rotation = Quaternion.identity;
        var corr = new GameObject("ModelAxisCorrection");
        corr.transform.SetParent(root.transform, false);
        corr.transform.localPosition = Vector3.zero;
        corr.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);

        var inst = (GameObject)PrefabUtility.InstantiatePrefab(model, corr.transform);
        inst.transform.localPosition = Vector3.zero;
        inst.transform.localRotation = Quaternion.identity;
        inst.transform.localScale = Vector3.one;
        inst.name = "DerelictFairground_Model";

        int safe = 0, obst = 0, decor = 0, cargo = 0, sock = 0;
        var all = inst.GetComponentsInChildren<Transform>(true);
        foreach (var t in all)
        {
            string n = t.name;
            GameObject g = t.gameObject;
            if (n.StartsWith("SAFE_"))
            {
                g.tag = "safe";
                AddMeshCollider(g);
                g.isStatic = true;
                safe++;
            }
            else if (n.StartsWith("OBSTACLE_"))
            {
                g.tag = "Untagged";
                AddMeshCollider(g);
                g.isStatic = true;
                obst++;
            }
            else if (n.StartsWith("DECOR_"))
            {
                g.tag = "Untagged";
                foreach (var c in g.GetComponents<Collider>()) Object.DestroyImmediate(c);
                g.isStatic = true;
                decor++;
            }
            else if (n.StartsWith("CARGO_"))
            {
                g.tag = CargoTag(n);
                foreach (var c in g.GetComponents<MeshCollider>()) Object.DestroyImmediate(c);
                var bc = g.GetComponent<BoxCollider>();
                if (bc == null) bc = g.AddComponent<BoxCollider>();
                var mf = g.GetComponent<MeshFilter>();
                if (mf != null && mf.sharedMesh != null)
                {
                    bc.center = mf.sharedMesh.bounds.center;
                    bc.size = mf.sharedMesh.bounds.size;
                }
                bc.isTrigger = false;
                g.isStatic = false;
                cargo++;
            }
            else if (n.StartsWith("GoalSocket_"))
            {
                foreach (var r in g.GetComponents<Renderer>()) Object.DestroyImmediate(r);
                foreach (var c in g.GetComponents<Collider>()) Object.DestroyImmediate(c);
                sock++;
            }
            else if (n == "RecoveryVolume")
            {
                foreach (var c in g.GetComponents<Collider>()) Object.DestroyImmediate(c);
                var mr = g.GetComponent<MeshRenderer>();
                if (mr != null) Object.DestroyImmediate(mr);
                var mf = g.GetComponent<MeshFilter>();
                // the FBX node carries an axis-conversion rotation, so the collider must be defined from the
                // mesh's local bounds rather than from world-space numbers
                Bounds lb = (mf != null && mf.sharedMesh != null) ? mf.sharedMesh.bounds : new Bounds(RecoveryCenter, RecoverySize);
                if (mf != null) Object.DestroyImmediate(mf);
                var bc = g.AddComponent<BoxCollider>();
                bc.size = lb.size;
                bc.center = lb.center;
                bc.isTrigger = true;
                if (g.GetComponent<resporn>() == null) g.AddComponent<resporn>();
                g.isStatic = false;
            }
        }

        var rends = inst.GetComponentsInChildren<Renderer>(true);
        int unmapped = 0;
        foreach (var r in rends)
        {
            var sms = r.sharedMaterials;
            bool dirty = false;
            for (int i = 0; i < sms.Length; i++)
            {
                if (sms[i] == null) { unmapped++; continue; }
                string baseName = sms[i].name.Replace(" (Instance)", "");
                if (matMap.ContainsKey(baseName)) { sms[i] = matMap[baseName]; dirty = true; }
                else unmapped++;
            }
            if (dirty) r.sharedMaterials = sms;
        }

        var saved = PrefabUtility.SaveAsPrefabAsset(root, PREFAB_PATH);
        Object.DestroyImmediate(root);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        return "OK safe:" + safe + " obst:" + obst + " decor:" + decor + " cargo:" + cargo + " sock:" + sock + " unmappedMats:" + unmapped + " prefab:" + (saved != null ? saved.name : "null");
    }

    static void AddMeshCollider(GameObject g)
    {
        var mf = g.GetComponent<MeshFilter>();
        if (mf == null || mf.sharedMesh == null) return;
        foreach (var c in g.GetComponents<BoxCollider>()) Object.DestroyImmediate(c);
        var mc = g.GetComponent<MeshCollider>();
        if (mc == null) mc = g.AddComponent<MeshCollider>();
        mc.sharedMesh = mf.sharedMesh;
        mc.convex = false;
    }

    public static string Probe()
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PREFAB_PATH);
        if (prefab == null) return "ERR: prefab not found";
        var root = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        root.transform.position = new Vector3(714.5f, 0f, 88.5f);
        string ps = "none";
        var all = root.GetComponentsInChildren<Transform>(true);
        int sock = 0;
        string ground = "n/a";
        foreach (var t in all)
        {
            if (t.name == "PlayerSpawn") ps = t.position.ToString("F4");
            if (t.name.StartsWith("GoalSocket_")) sock++;
            if (t.name == "SAFE_Pad_Start")
            {
                var r = t.GetComponent<Renderer>();
                if (r != null) ground = "center:" + r.bounds.center.ToString("F2") + " maxY:" + r.bounds.max.y.ToString("F3") + " size:" + r.bounds.size.ToString("F1");
            }
        }
        string result = "sockets:" + sock + " PlayerSpawn_world:" + ps + " pad:" + ground;
        Object.DestroyImmediate(root);
        return result;
    }
}
