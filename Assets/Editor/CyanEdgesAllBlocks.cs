// Put this file in Assets/Editor. Unity 6 editor utility; no runtime scripts.
// Open Tools > Visual Refinement > Cyan Edges on All Blocks.
// Uses the active scene only. Generated LineRenderers are saved with the scene.
// Existing manual CyanTrim_2x3 groups are disabled, not deleted.
// Edit > Undo reverses an entire Add / Rebuild operation.
#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using Unity.Collections;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

public sealed class CyanEdgesAllBlocks : EditorWindow
{
    private const string GeneratedRoot = "CyanEdges_Auto";
    private const string UndoLabel = "Add cyan edges to blocks";
    [SerializeField] private Material cyanMaterial;
    [SerializeField] private float lineWidth = 0.018f;
    [SerializeField] private float creaseAngle = 35f;
    [SerializeField] private bool replaceManualTrim = true;
    private string lastResult;

    [MenuItem("Tools/Visual Refinement/Cyan Edges on All Blocks")]
    private static void OpenWindow()
    {
        GetWindow<CyanEdgesAllBlocks>("Cyan Block Edges").Show();
    }

    private void OnEnable()
    {
        minSize = new Vector2(390, 280);
        if (cyanMaterial == null)
        {
            cyanMaterial = AssetDatabase.LoadAssetAtPath<Material>(
                "Assets/Materials/Refined_Cyan.mat");
            if (cyanMaterial == null)
            {
                foreach (string guid in AssetDatabase.FindAssets("Refined_Cyan t:Material"))
                {
                    string path = AssetDatabase.GUIDToAssetPath(guid);
                    if (string.Equals(Path.GetFileNameWithoutExtension(path),
                        "Refined_Cyan", StringComparison.OrdinalIgnoreCase))
                    {
                        cyanMaterial = AssetDatabase.LoadAssetAtPath<Material>(path);
                        break;
                    }
                }
            }
        }
    }

    private void OnGUI()
    {
        EditorGUILayout.LabelField("Cyan edges for every block", EditorStyles.boldLabel);
        EditorGUILayout.HelpBox(
            "Outlines visible Block_, Platform_, and PlatformRounded_ meshes in the " +
            "open scene. Follows real mesh edges, including rounded rims. " +
            "Walls, objective cubes, and switches are excluded. " +
            "Adds visual lines only; platform transforms and colliders stay intact.",
            MessageType.Info);
        cyanMaterial = (Material)EditorGUILayout.ObjectField(
            "Cyan material", cyanMaterial, typeof(Material), false);
        lineWidth = EditorGUILayout.Slider("Edge width", lineWidth, 0.005f, 0.08f);
        creaseAngle = EditorGUILayout.Slider("Corner angle", creaseAngle, 20f, 80f);
        replaceManualTrim = EditorGUILayout.ToggleLeft(
            "Hide old manual CyanTrim_2x3 borders", replaceManualTrim);
        EditorGUILayout.Space();
        using (new EditorGUI.DisabledScope(
            EditorApplication.isPlayingOrWillChangePlaymode || cyanMaterial == null))
        {
            if (GUILayout.Button("Add / Rebuild Edges on All Blocks", GUILayout.Height(34)))
                BuildAll();
        }
        EditorGUILayout.LabelField("Then check the scene and press Cmd+S to save.",
            EditorStyles.wordWrappedLabel);
        EditorGUILayout.LabelField("Use Edit > Undo to reverse the last build.",
            EditorStyles.wordWrappedLabel);
        if (cyanMaterial == null)
            EditorGUILayout.HelpBox("Drag Refined_Cyan into the material field above.",
                MessageType.Warning);
        if (!string.IsNullOrEmpty(lastResult))
            EditorGUILayout.HelpBox(lastResult, MessageType.Info);
    }

    private static bool Starts(string value, string prefix)
    {
        return value.StartsWith(prefix, StringComparison.OrdinalIgnoreCase);
    }

    private static Transform TargetFor(Transform transform)
    {
        for (Transform t = transform; t != null; t = t.parent)
        {
            string n = t.name;
            if (Starts(n, "Objective") || Starts(n, "GravitySwitch") ||
                Starts(n, "ExitSwitch") || Starts(n, "Player") ||
                Starts(n, "CyanEdge") || Starts(n, "CyanTrim") ||
                Starts(n, "HazardBand") || Starts(n, "IndustrialHazard"))
                return null;
            if (Starts(n, "Block_") || Starts(n, "Platform_") ||
                Starts(n, "PlatformRounded_"))
                return t;
        }
        return null;
    }

    private void BuildAll()
    {
        Scene scene = SceneManager.GetActiveScene();
        if (!scene.IsValid() || !scene.isLoaded)
            return;
        if (PrefabStageUtility.GetCurrentPrefabStage() != null)
        {
            EditorUtility.DisplayDialog("Open the level scene",
                "Exit Prefab Mode and open level_1 before using this tool.", "OK");
            return;
        }

        // Read all geometry before modifying anything. Shared meshes are read once.
        var cache = new Dictionary<Mesh, Geometry>();
        var jobs = new List<Job>();
        var warnings = new List<string>();
        foreach (GameObject root in scene.GetRootGameObjects())
        foreach (MeshFilter filter in root.GetComponentsInChildren<MeshFilter>(true))
        {
            if (!filter.gameObject.activeInHierarchy || filter.sharedMesh == null)
                continue;
            MeshRenderer renderer = filter.GetComponent<MeshRenderer>();
            Transform target = TargetFor(filter.transform);
            if (renderer == null || !renderer.enabled || target == null)
                continue;
            Vector3 scale = filter.transform.lossyScale;
            if (Mathf.Abs(scale.x * scale.y * scale.z) < 1e-10f)
                continue;
            try
            {
                Geometry geometry;
                if (!cache.TryGetValue(filter.sharedMesh, out geometry))
                {
                    geometry = ReadEdges(filter.sharedMesh, creaseAngle);
                    cache.Add(filter.sharedMesh, geometry);
                }
                if (geometry.trails.Count == 0)
                {
                    warnings.Add(filter.name + ": no feature edges found.");
                    continue;
                }
                jobs.Add(new Job { filter = filter, target = target, geometry = geometry });
            }
            catch (Exception e)
            {
                warnings.Add(filter.name + ": " + e.Message);
            }
        }
        if (jobs.Count == 0)
        {
            lastResult = "No matching visible block meshes found. " +
                "Check the active scene and object names.";
            foreach (string warning in warnings) Debug.LogWarning(warning);
            return;
        }

        Undo.IncrementCurrentGroup();
        int undoGroup = Undo.GetCurrentGroup();
        Undo.SetCurrentGroupName(UndoLabel);
        int lineCount = 0;
        int hiddenCount = 0;
        var handledTargets = new HashSet<Transform>();
        try
        {
            foreach (Job job in jobs)
            {
                Transform source = job.filter.transform;
                // This exact name is reserved for this tool's generated output.
                Transform old = source.Find(GeneratedRoot);
                if (old != null) Undo.DestroyObjectImmediate(old.gameObject);

                if (replaceManualTrim && handledTargets.Add(job.target))
                {
                    foreach (Transform child in job.target.GetComponentsInChildren<Transform>(true))
                    {
                        if (Starts(child.name, "CyanTrim_2x3") && child.gameObject.activeSelf)
                        {
                            Undo.RecordObject(child.gameObject, UndoLabel);
                            child.gameObject.SetActive(false);
                            PrefabUtility.RecordPrefabInstancePropertyModifications(child.gameObject);
                            hiddenCount++;
                        }
                    }
                }

                var outline = new GameObject(GeneratedRoot);
                outline.layer = source.gameObject.layer;
                outline.transform.SetParent(source, false);
                Undo.RegisterCreatedObjectUndo(outline, UndoLabel);
                Matrix4x4 normalMatrix = source.localToWorldMatrix.inverse.transpose;
                Vector3[] points = job.geometry.positions;
                Vector3[] normals = job.geometry.outwardNormals;
                float offset = Mathf.Clamp(lineWidth * 0.22f, 0.002f, 0.015f);

                foreach (List<int> trail in job.geometry.trails)
                {
                    bool closed = trail.Count > 3 && trail[0] == trail[trail.Count - 1];
                    int count = closed ? trail.Count - 1 : trail.Count;
                    var stroke = new GameObject("Edge_" + (++lineCount).ToString("000"));
                    stroke.layer = source.gameObject.layer;
                    stroke.transform.SetParent(outline.transform, false);
                    LineRenderer line = stroke.AddComponent<LineRenderer>();
                    line.sharedMaterial = cyanMaterial;
                    line.useWorldSpace = false;
                    line.alignment = LineAlignment.View;
                    line.loop = closed;
                    line.positionCount = count;
                    line.startWidth = lineWidth;
                    line.endWidth = lineWidth;
                    line.startColor = Color.white;
                    line.endColor = Color.white;
                    line.numCapVertices = 2;
                    line.numCornerVertices = 2;
                    line.generateLightingData = true;
                    line.shadowCastingMode = ShadowCastingMode.Off;
                    line.receiveShadows = false;
                    line.lightProbeUsage = LightProbeUsage.Off;
                    line.reflectionProbeUsage = ReflectionProbeUsage.Off;
                    for (int i = 0; i < count; ++i)
                    {
                        int vertex = trail[i];
                        Vector3 worldNormal = normalMatrix.MultiplyVector(normals[vertex]).normalized;
                        Vector3 lift = source.InverseTransformVector(worldNormal * offset);
                        line.SetPosition(i, points[vertex] + lift);
                    }
                    Undo.RegisterCreatedObjectUndo(stroke, UndoLabel);
                }
            }
            EditorSceneManager.MarkSceneDirty(scene);
            Undo.CollapseUndoOperations(undoGroup);
            lastResult = "Outlined " + jobs.Count + " block meshes with " + lineCount +
                " edge strokes. Hidden old manual borders: " + hiddenCount + ".";
            if (warnings.Count > 0)
                lastResult += " Skipped " + warnings.Count + " meshes; see Console.";
            foreach (string warning in warnings) Debug.LogWarning("Cyan edges: " + warning);
            Debug.Log(lastResult);
            SceneView.RepaintAll();
        }
        catch (Exception e)
        {
            Undo.RevertAllDownToGroup(undoGroup);
            lastResult = "The operation was undone because of an error. See Console.";
            Debug.LogException(e);
        }
    }

    private sealed class Job
    {
        public MeshFilter filter;
        public Transform target;
        public Geometry geometry;
    }

    private sealed class Geometry
    {
        public Vector3[] positions;
        public Vector3[] outwardNormals;
        public List<List<int>> trails;
    }

    private struct PositionKey : IEquatable<PositionKey>
    {
        private readonly long x, y, z;
        public PositionKey(Vector3 p, float tolerance)
        {
            x = (long)Math.Round(p.x / tolerance);
            y = (long)Math.Round(p.y / tolerance);
            z = (long)Math.Round(p.z / tolerance);
        }
        public bool Equals(PositionKey other) { return x == other.x && y == other.y && z == other.z; }
        public override bool Equals(object obj) { return obj is PositionKey && Equals((PositionKey)obj); }
        public override int GetHashCode()
        {
            unchecked { return ((x.GetHashCode() * 397) ^ y.GetHashCode()) * 397 ^ z.GetHashCode(); }
        }
    }

    private struct EdgeKey : IEquatable<EdgeKey>
    {
        public readonly int a, b;
        public EdgeKey(int first, int second)
        {
            a = Math.Min(first, second);
            b = Math.Max(first, second);
        }
        public bool Equals(EdgeKey other) { return a == other.a && b == other.b; }
        public override bool Equals(object obj) { return obj is EdgeKey && Equals((EdgeKey)obj); }
        public override int GetHashCode() { unchecked { return (a * 397) ^ b; } }
        public int Other(int vertex) { return vertex == a ? b : a; }
    }

    private static Geometry ReadEdges(Mesh mesh, float angle)
    {
        Vector3[] vertices;
        Vector3[] normals = null;
        var triangles = new List<int>();
        // Editor API also reads meshes whose importer has Read/Write disabled.
        // It does not modify the source mesh or any importer settings.
        using (Mesh.MeshDataArray snapshot = MeshUtility.AcquireReadOnlyMeshData(mesh))
        {
            Mesh.MeshData data = snapshot[0];
            using (var positions = new NativeArray<Vector3>(data.vertexCount, Allocator.Temp))
            {
                data.GetVertices(positions);
                vertices = positions.ToArray();
            }
            if (mesh.HasVertexAttribute(VertexAttribute.Normal))
            {
                using (var vertexNormals = new NativeArray<Vector3>(data.vertexCount, Allocator.Temp))
                {
                    data.GetNormals(vertexNormals);
                    normals = vertexNormals.ToArray();
                }
            }
            for (int submesh = 0; submesh < data.subMeshCount; submesh++)
            {
                SubMeshDescriptor descriptor = data.GetSubMesh(submesh);
                if (descriptor.topology != MeshTopology.Triangles) continue;
                using (var indices = new NativeArray<int>(descriptor.indexCount, Allocator.Temp))
                {
                    data.GetIndices(indices, submesh, true);
                    for (int i = 0; i < indices.Length; i++) triangles.Add(indices[i]);
                }
            }
        }

        // Weld equal positions across UV seams and hard-normal splits. Otherwise
        // triangle seams would produce unwanted diagonals across flat faces.
        float tolerance = Mathf.Max(mesh.bounds.size.magnitude * 0.000001f, 0.000001f);
        var welds = new Dictionary<PositionKey, int>();
        var unique = new List<Vector3>();
        var normalSets = new List<List<Vector3>>();
        var remap = new int[vertices.Length];
        for (int i = 0; i < vertices.Length; i++)
        {
            var key = new PositionKey(vertices[i], tolerance);
            int welded;
            if (!welds.TryGetValue(key, out welded))
            {
                welded = unique.Count;
                welds.Add(key, welded);
                unique.Add(vertices[i]);
                normalSets.Add(new List<Vector3>());
            }
            remap[i] = welded;
        }

        var adjacentFaces = new Dictionary<EdgeKey, List<Vector3>>();
        for (int i = 0; i + 2 < triangles.Count; i += 3)
        {
            int ia = triangles[i], ib = triangles[i + 1], ic = triangles[i + 2];
            int a = remap[ia], b = remap[ib], c = remap[ic];
            if (a == b || a == c || b == c) continue;
            Vector3 n = Vector3.Cross(unique[b] - unique[a], unique[c] - unique[a]);
            if (n.sqrMagnitude < 1e-15f) continue;
            n.Normalize();
            if (normals != null && Vector3.Dot(n, normals[ia] + normals[ib] + normals[ic]) < 0f)
                n = -n;
            AddUniqueNormal(normalSets[a], n);
            AddUniqueNormal(normalSets[b], n);
            AddUniqueNormal(normalSets[c], n);
            AddFace(adjacentFaces, new EdgeKey(a, b), n);
            AddFace(adjacentFaces, new EdgeKey(b, c), n);
            AddFace(adjacentFaces, new EdgeKey(c, a), n);
        }

        float threshold = Mathf.Cos(angle * Mathf.Deg2Rad);
        var edges = new List<EdgeKey>();
        foreach (KeyValuePair<EdgeKey, List<Vector3>> pair in adjacentFaces)
        {
            bool feature = pair.Value.Count == 1;
            for (int a = 0; !feature && a < pair.Value.Count; a++)
            for (int b = a + 1; !feature && b < pair.Value.Count; b++)
                feature = Vector3.Dot(pair.Value[a], pair.Value[b]) < threshold;
            if (feature) edges.Add(pair.Key);
        }
        var outward = new Vector3[unique.Count];
        for (int i = 0; i < outward.Length; i++)
        {
            foreach (Vector3 n in normalSets[i]) outward[i] += n;
            outward[i] = outward[i].normalized;
        }
        return new Geometry { positions = unique.ToArray(), outwardNormals = outward,
            trails = TraceEdges(edges, unique.Count) };
    }

    private static void AddUniqueNormal(List<Vector3> normals, Vector3 n)
    {
        foreach (Vector3 existing in normals)
            if (Vector3.Dot(existing, n) > 0.9999f) return;
        normals.Add(n);
    }

    private static void AddFace(Dictionary<EdgeKey, List<Vector3>> faces, EdgeKey edge, Vector3 n)
    {
        List<Vector3> list;
        if (!faces.TryGetValue(edge, out list))
        {
            list = new List<Vector3>();
            faces.Add(edge, list);
        }
        list.Add(n);
    }

    private static List<List<int>> TraceEdges(List<EdgeKey> edges, int vertexCount)
    {
        var neighbours = new List<int>[vertexCount];
        var degree = new int[vertexCount];
        for (int i = 0; i < vertexCount; i++) neighbours[i] = new List<int>();
        for (int i = 0; i < edges.Count; i++)
        {
            neighbours[edges[i].a].Add(i);
            neighbours[edges[i].b].Add(i);
            degree[edges[i].a]++;
            degree[edges[i].b]++;
        }
        var used = new bool[edges.Count];
        int remaining = edges.Count;
        var trails = new List<List<int>>();
        while (remaining > 0)
        {
            int start = -1;
            for (int i = 0; i < degree.Length; i++)
            {
                if (degree[i] <= 0) continue;
                if (start < 0) start = i;
                if ((degree[i] & 1) != 0) { start = i; break; }
            }
            if (start < 0) break;
            var trail = new List<int> { start };
            int current = start;
            while (degree[current] > 0)
            {
                int nextEdge = -1;
                foreach (int candidate in neighbours[current])
                    if (!used[candidate]) { nextEdge = candidate; break; }
                if (nextEdge < 0) break;
                used[nextEdge] = true;
                remaining--;
                int next = edges[nextEdge].Other(current);
                degree[current]--;
                degree[next]--;
                trail.Add(next);
                current = next;
            }
            if (trail.Count >= 2) trails.Add(trail);
        }
        return trails;
    }
}
#endif
