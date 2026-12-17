#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using Unity.Collections;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

public sealed class IndustrialHazardBandsEditor : EditorWindow
{
    private const string RootName = "HazardBand_Auto";
    private const string Label = "Add industrial hazard bands";
    private const string ShaderName = "VisualRefinement/Industrial Hazard Band";
    [SerializeField] private bool blocks = true;
    [SerializeField] private bool sideWalls = true;
    [SerializeField] private bool doorway = true;
    [SerializeField] private bool wallPanels = true;
    [SerializeField] private bool thinnerCyan = true;
    [SerializeField] private Material darkWallMaterial;
    [SerializeField] private float blockHeight = 0.20f;
    [SerializeField] private float wallHeight = 0.18f;
    [SerializeField] private float wallLevel = 1.2f;
    private string result;

    [MenuItem("Tools/Visual Refinement/Hazard Stripes on Blocks and Walls")]
    private static void Open()
    {
        GetWindow<IndustrialHazardBandsEditor>("Industrial Hazard Bands").Show();
    }

    private void OnEnable()
    {
        minSize = new Vector2(420, 390);
        if (darkWallMaterial == null)
            darkWallMaterial = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/Refined_WallConcrete.mat");
    }

    private void OnGUI()
    {
        EditorGUILayout.LabelField("Worn yellow / black hazard stripes", EditorStyles.boldLabel);
        EditorGUILayout.HelpBox("Adds paint bands to the lower sides of the visible blocks " +
            "in the active level. Rounded platforms are supported. Wall_Left and Wall_Right " +
            "can receive a stripe and panel joints. No collider or platform transform is changed.",
            MessageType.Info);
        blocks = EditorGUILayout.ToggleLeft("Bands on all blocks and platforms", blocks);
        sideWalls = EditorGUILayout.ToggleLeft("Bands on Wall_Left and Wall_Right", sideWalls);
        doorway = EditorGUILayout.ToggleLeft("Band on the doorway frame", doorway);
        wallPanels = EditorGUILayout.ToggleLeft("Subtle seams and bolts on the two walls", wallPanels);
        thinnerCyan = EditorGUILayout.ToggleLeft("Make existing cyan outlines thinner", thinnerCyan);
        darkWallMaterial = (Material)EditorGUILayout.ObjectField(
            "Dark wall material", darkWallMaterial, typeof(Material), false);
        blockHeight = EditorGUILayout.Slider("Block band height", blockHeight, 0.05f, 0.4f);
        wallHeight = EditorGUILayout.Slider("Wall band height", wallHeight, 0.05f, 0.4f);
        wallLevel = EditorGUILayout.Slider("Wall stripe above base", wallLevel, 0.3f, 3f);
        EditorGUILayout.Space();
        using (new EditorGUI.DisabledScope(EditorApplication.isPlayingOrWillChangePlaymode))
        {
            if (GUILayout.Button("Apply Hazard Bands", GUILayout.Height(36))) Build(false);
            using (new EditorGUI.DisabledScope(Selection.transforms.Length == 0))
            {
                if (GUILayout.Button("Panel / Stripe Selected Walls", GUILayout.Height(26))) Build(true);
            }
        }
        EditorGUILayout.LabelField("Check the result, then Cmd+S. Edit > Undo reverses the scene changes.",
            EditorStyles.wordWrappedLabel);
        if (!string.IsNullOrEmpty(result)) EditorGUILayout.HelpBox(result, MessageType.Info);
    }

    private static bool Starts(string name, string prefix)
    {
        return name.StartsWith(prefix, StringComparison.OrdinalIgnoreCase);
    }

    // 0 = excluded, 1 = platform / block, 2 = side wall, 3 = doorway.
    private int KindOf(Transform transform)
    {
        for (Transform t = transform; t != null; t = t.parent)
        {
            string n = t.name;
            if (Starts(n, "Cyan") || Starts(n, "HazardBand") || Starts(n, "IndustrialHazard") ||
                Starts(n, "Objective") || Starts(n, "GravitySwitch") || Starts(n, "ExitSwitch") || Starts(n, "Player"))
                return 0;
            if (Starts(n, "Wall_Passage_")) return doorway ? 3 : 0;
            if (n == "Wall_Left" || n == "Wall_Right") return sideWalls ? 2 : 0;
            if (Starts(n, "Block_") || Starts(n, "Platform_") || Starts(n, "PlatformRounded_"))
                return blocks ? 1 : 0;
        }
        return 0;
    }

    private static bool IsRounded(Transform transform)
    {
        for (Transform t = transform; t != null; t = t.parent)
            if (Starts(t.name, "PlatformRounded_")) return true;
        return false;
    }

    private sealed class Job
    {
        public MeshFilter source;
        public int kind;
        public Vector4 x, y, z, band, radial;
        public float repeats;
        public uint renderingLayers;
    }

    private static Vector3[] ReadPositions(Mesh mesh)
    {
        using (Mesh.MeshDataArray snapshot = MeshUtility.AcquireReadOnlyMeshData(mesh))
        using (var array = new NativeArray<Vector3>(snapshot[0].vertexCount, Allocator.Temp))
        {
            snapshot[0].GetVertices(array);
            return array.ToArray();
        }
    }

    private void Build(bool selectedWallsOnly)
    {
        Scene scene = SceneManager.GetActiveScene();
        if (!scene.IsValid() || !scene.isLoaded) return;
        if (PrefabStageUtility.GetCurrentPrefabStage() != null)
        {
            EditorUtility.DisplayDialog("Open your level", "Exit Prefab Mode and open level_1 first.", "OK");
            return;
        }
        Shader shader = Shader.Find(ShaderName);
        if (shader == null || ShaderUtil.ShaderHasError(shader))
        {
            result = "The hazard shader is missing or has an error. Check that all package files were imported, then see Console.";
            return;
        }

        var positions = new Dictionary<Mesh, Vector3[]>();
        var jobs = new List<Job>();
        var warnings = new List<string>();
        var seen = new HashSet<MeshFilter>();
        GameObject[] roots = selectedWallsOnly ? Selection.gameObjects : scene.GetRootGameObjects();
        foreach (GameObject root in roots)
        foreach (MeshFilter filter in root.GetComponentsInChildren<MeshFilter>(true))
        {
            if (filter.gameObject.scene != scene || !seen.Add(filter)) continue;
            MeshRenderer renderer = filter.GetComponent<MeshRenderer>();
            bool decoration = false;
            for (Transform t = filter.transform; t != null; t = t.parent)
            {
                if (Starts(t.name, "Cyan") || Starts(t.name, "HazardBand") ||
                    Starts(t.name, "IndustrialHazard") || Starts(t.name, "Objective") ||
                    Starts(t.name, "Player") || Starts(t.name, "GravitySwitch") || Starts(t.name, "ExitSwitch"))
                { decoration = true; break; }
            }
            if (decoration) continue;
            int kind = selectedWallsOnly ? 2 : KindOf(filter.transform);
            if (kind == 0 || !filter.gameObject.activeInHierarchy || renderer == null ||
                !renderer.enabled || filter.sharedMesh == null) continue;
            if (Mathf.Abs(filter.transform.localToWorldMatrix.determinant) < 1e-10f) continue;
            try
            {
                Vector3[] points;
                if (!positions.TryGetValue(filter.sharedMesh, out points))
                {
                    points = ReadPositions(filter.sharedMesh);
                    positions.Add(filter.sharedMesh, points);
                }
                if (points.Length == 0) continue;
                Matrix4x4 matrix = filter.transform.localToWorldMatrix;
                Vector4 x = matrix.GetRow(0), y = matrix.GetRow(1), z = matrix.GetRow(2);
                x.w = y.w = z.w = 0;
                Vector3 min = new Vector3(float.PositiveInfinity, float.PositiveInfinity, float.PositiveInfinity);
                Vector3 max = new Vector3(float.NegativeInfinity, float.NegativeInfinity, float.NegativeInfinity);
                foreach (Vector3 point in points)
                {
                    Vector4 p = new Vector4(point.x, point.y, point.z, 0);
                    Vector3 mapped = new Vector3(Vector4.Dot(x, p), Vector4.Dot(y, p), Vector4.Dot(z, p));
                    min = Vector3.Min(min, mapped); max = Vector3.Max(max, mapped);
                }
                float totalHeight = max.y - min.y;
                if (totalHeight < 0.025f) continue;
                float height = Mathf.Min(kind == 1 ? blockHeight : wallHeight, totalHeight * 0.28f);
                float aboveBase = kind == 1 ? Mathf.Min(0.03f, totalHeight * 0.04f) :
                    Mathf.Min(wallLevel, totalHeight - height - 0.005f);
                float low = min.y + Mathf.Max(aboveBase, 0);
                float stripeWidth = Mathf.Max(0.008f, height * 0.65f);
                float rx = Mathf.Max(0.01f, (max.x - min.x) * 0.5f);
                float rz = Mathf.Max(0.01f, (max.z - min.z) * 0.5f);
                // Ramanujan ellipse perimeter; closes the stripe phase at the seam.
                float h = (rx - rz) * (rx - rz) / ((rx + rz) * (rx + rz));
                float perimeter = Mathf.PI * (rx + rz) * (1 + 3 * h / (10 + Mathf.Sqrt(4 - 3 * h)));
                bool rounded = kind == 1 && IsRounded(filter.transform);
                jobs.Add(new Job { source = filter, kind = kind, x = x, y = y, z = z,
                    band = new Vector4(low, low + height, stripeWidth, rounded ? 1 : 0),
                    radial = new Vector4((min.x + max.x) * 0.5f, (min.z + max.z) * 0.5f, rx, rz),
                    repeats = Mathf.Max(1, Mathf.Round(perimeter / (2 * stripeWidth))),
                    renderingLayers = renderer.renderingLayerMask });
            }
            catch (Exception exception) { warnings.Add(filter.name + ": " + exception.Message); }
        }
        if (jobs.Count == 0)
        {
            result = "No matching visible meshes found in the active scene.";
            foreach (string warning in warnings) Debug.LogWarning(warning);
            return;
        }

        Material material = GetOrCreateMaterial(shader);
        Undo.IncrementCurrentGroup();
        int group = Undo.GetCurrentGroup();
        Undo.SetCurrentGroupName(Label);
        int blockCount = 0, wallCount = 0;
        try
        {
            foreach (Job job in jobs)
            {
                Transform parent = job.source.transform;
                if (job.kind == 2 && darkWallMaterial != null)
                {
                    MeshRenderer sourceRenderer = job.source.GetComponent<MeshRenderer>();
                    Undo.RecordObject(sourceRenderer, Label);
                    Material[] materials = sourceRenderer.sharedMaterials;
                    for (int index = 0; index < materials.Length; index++) materials[index] = darkWallMaterial;
                    sourceRenderer.sharedMaterials = materials;
                    PrefabUtility.RecordPrefabInstancePropertyModifications(sourceRenderer);
                }
                Transform old = parent.Find(RootName);
                if (old != null) Undo.DestroyObjectImmediate(old.gameObject);
                var overlay = new GameObject(RootName);
                overlay.layer = parent.gameObject.layer;
                overlay.transform.SetParent(parent, false);
                overlay.AddComponent<MeshFilter>().sharedMesh = job.source.sharedMesh;
                MeshRenderer renderer = overlay.AddComponent<MeshRenderer>();
                renderer.sharedMaterial = material;
                renderer.renderingLayerMask = job.renderingLayers;
                renderer.shadowCastingMode = ShadowCastingMode.Off;
                renderer.receiveShadows = true;
                renderer.lightProbeUsage = LightProbeUsage.Off;
                renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
                IndustrialHazardBand band = overlay.AddComponent<IndustrialHazardBand>();
                band.Configure(job.x, job.y, job.z, job.band, job.radial, job.repeats, wallPanels && job.kind == 2);
                Undo.RegisterCreatedObjectUndo(overlay, Label);
                if (job.kind == 1) blockCount++; else wallCount++;
            }
            if (thinnerCyan && !selectedWallsOnly)
            {
                foreach (GameObject root in scene.GetRootGameObjects())
                foreach (LineRenderer line in root.GetComponentsInChildren<LineRenderer>(true))
                {
                    bool generated = false;
                    for (Transform t = line.transform; t != null; t = t.parent)
                        if (t.name == "CyanEdges_Auto") { generated = true; break; }
                    if (!generated) continue;
                    Undo.RecordObject(line, Label);
                    line.startWidth = line.endWidth = 0.018f;
                    PrefabUtility.RecordPrefabInstancePropertyModifications(line);
                }
            }
            EditorSceneManager.MarkSceneDirty(scene);
            Undo.CollapseUndoOperations(group);
            result = "Added hazard bands to " + blockCount + " block meshes and " + wallCount + " wall/door meshes. Save the scene with Cmd+S.";
            if (warnings.Count > 0) result += " Skipped " + warnings.Count + "; see Console.";
            foreach (string warning in warnings) Debug.LogWarning("Hazard bands: " + warning);
            SceneView.RepaintAll();
        }
        catch (Exception exception)
        {
            Undo.RevertAllDownToGroup(group);
            result = "Scene changes were undone because of an error. See Console.";
            Debug.LogException(exception);
        }
    }

    private static Material GetOrCreateMaterial(Shader shader)
    {
        if (!AssetDatabase.IsValidFolder("Assets/Materials")) AssetDatabase.CreateFolder("Assets", "Materials");
        if (!AssetDatabase.IsValidFolder("Assets/Materials/VisualRefinement"))
            AssetDatabase.CreateFolder("Assets/Materials", "VisualRefinement");
        const string path = "Assets/Materials/VisualRefinement/Industrial_HazardStripes.mat";
        Material existing = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (existing != null)
        {
            if (existing.shader != shader) throw new InvalidOperationException("The generated material path is used by a different shader.");
            return existing;
        }
        var material = new Material(shader) { name = "Industrial_HazardStripes" };
        Color yellow, black;
        ColorUtility.TryParseHtmlString("#D99C29", out yellow);
        ColorUtility.TryParseHtmlString("#191B1D", out black);
        material.SetColor("_YellowColor", yellow);
        material.SetColor("_BlackColor", black);
        material.SetFloat("_Wear", 0.5f);
        material.SetFloat("_SurfaceOffset", 0.003f);
        AssetDatabase.CreateAsset(material, path);
        AssetDatabase.SaveAssets();
        return material;
    }
}
#endif
