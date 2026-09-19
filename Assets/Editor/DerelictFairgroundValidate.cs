using UnityEngine;
using UnityEditor;

public static class DerelictFairgroundValidate
{
    const string PREFAB_PATH = "Assets/Stages/DerelictFairground/DerelictFairground_Stage.prefab";

    public static string Validate()
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PREFAB_PATH);
        if (prefab == null) return "ERR: prefab not found";
        var root = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        root.transform.position = new Vector3(714.5f, 0f, 88.5f);
        Physics.SyncTransforms();

        var all = root.GetComponentsInChildren<Transform>(true);
        var sockets = new System.Collections.Generic.List<Transform>();
        Transform playerSpawn = null;
        foreach (var t in all)
        {
            if (t.name.StartsWith("GoalSocket_")) sockets.Add(t);
            if (t.name == "PlayerSpawn") playerSpawn = t;
        }
        int upBlocked = 0, noGround = 0;
        float maxGap = 0f;
        var upBlockedNames = new System.Collections.Generic.List<string>();
        foreach (var s in sockets)
        {
            Vector3 p = s.position;
            RaycastHit hitUp;
            // upward 3.5m, exclude triggers
            bool blocked = false;
            var hits = Physics.RaycastAll(p + Vector3.up * 0.05f, Vector3.up, 3.5f, ~0, QueryTriggerInteraction.Ignore);
            foreach (var h in hits)
            {
                if (h.collider == null) continue;
                // ignore self (sockets have no collider anyway) and triggers already ignored
                blocked = true;
                upBlockedNames.Add(s.name + "->" + h.collider.gameObject.name);
                break;
            }
            if (blocked) upBlocked++;
            RaycastHit hitDown;
            if (Physics.Raycast(p + Vector3.up * 0.5f, Vector3.down, out hitDown, 3f, ~0, QueryTriggerInteraction.Ignore))
            {
                float gap = (p.y - hitDown.point.y);
                if (gap < 0) gap = -gap;
                if (gap > maxGap) maxGap = gap;
                if (gap > 0.5f) noGround++;
            }
            else { noGround++; }
        }
        // Luggage range sampling 40x40=1600
        int nx = 40, nz = 40, grounded = 0;
        for (int ix = 0; ix < nx; ix++)
        {
            float x = 637f + (792f - 637f) * ix / (nx - 1);
            for (int iz = 0; iz < nz; iz++)
            {
                float z = 23f + (154f - 23f) * iz / (nz - 1);
                RaycastHit h;
                if (Physics.Raycast(new Vector3(x, 63f, z), Vector3.down, out h, 120f, ~0, QueryTriggerInteraction.Ignore))
                    grounded++;
            }
        }
        // PlayerSpawn floor
        string spawnInfo = "missing";
        if (playerSpawn != null)
        {
            RaycastHit h;
            if (Physics.Raycast(playerSpawn.position + Vector3.up * 0.5f, Vector3.down, out h, 20f, ~0, QueryTriggerInteraction.Ignore))
                spawnInfo = "hit:" + h.collider.gameObject.name + " tag:" + h.collider.tag + " y:" + h.point.y.ToString("F2") + " dist:" + h.distance.ToString("F2");
            else spawnInfo = "no-hit below " + playerSpawn.position.ToString("F2");
        }
        // Colliders
        var meshCols = root.GetComponentsInChildren<MeshCollider>(true);
        var boxCols = root.GetComponentsInChildren<BoxCollider>(true);
        int meshN = meshCols.Length, boxN = boxCols.Length;
        int cargoNonStatic = 0, cargoTotal = 0;
        var rends = root.GetComponentsInChildren<Renderer>(true);
        int badMat = 0, totalRends = rends.Length;
        int tris = 0;
        foreach (var r in rends)
        {
            var mf = r.GetComponent<MeshFilter>();
            if (mf != null && mf.sharedMesh != null) tris += mf.sharedMesh.triangles.Length / 3;
            foreach (var m in r.sharedMaterials)
            {
                if (m == null || m.shader == null) { badMat++; break; }
                string sn = m.shader.name;
                if (sn.Contains("Error") || sn.Contains("Missing") || sn == "Hidden/InternalErrorShader") { badMat++; break; }
            }
        }
        foreach (var t in all)
        {
            if (t.name.StartsWith("CARGO_") && t.parent != null && t.parent.name.Contains("Model"))
            {
                // top-level cargo only (direct children of model have BoxCollider)
            }
        }
        // count cargo roots: objects named CARGO_* with BoxCollider
        var boxes = root.GetComponentsInChildren<BoxCollider>(true);
        foreach (var b in boxes)
        {
            if (b.gameObject.name.StartsWith("CARGO_"))
            {
                cargoTotal++;
                if (!b.gameObject.isStatic) cargoNonStatic++;
            }
        }
        // max height
        float maxY = float.MinValue;
        foreach (var r in rends) { if (r.bounds.max.y > maxY) maxY = r.bounds.max.y; }

        string blockedList = upBlockedNames.Count > 0 ? string.Join(",", upBlockedNames.ToArray()) : "-";
        if (blockedList.Length > 800) blockedList = blockedList.Substring(0, 800) + "...";
        string spawnPosStr = (playerSpawn != null) ? playerSpawn.position.ToString("F4") : "null";
        string result = "sockets:" + sockets.Count + " upBlocked:" + upBlocked + " [" + blockedList + "] noGround:" + noGround + " maxGap:" + maxGap.ToString("F3")
            + " | luggage:" + grounded + "/1600"
            + " | spawn:" + spawnPosStr + " floor:" + spawnInfo
            + " | meshCol:" + meshN + " boxCol:" + boxN + " cargo:" + cargoTotal + "(nonStatic:" + cargoNonStatic + ")"
            + " | rends:" + totalRends + " tris:" + tris + " badMat:" + badMat + " maxY:" + maxY.ToString("F2");
        Object.DestroyImmediate(root);
        return result;
    }
}
