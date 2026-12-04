using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

public static class CharacterAnimationSetup
{
    private const string Base = "Assets/Characters/Gas Mask/";
    private const string ModelPath = Base + "Ch35_nonPBR.fbx";
    private const string PrefabPath = "Assets/Prefabs/Player.prefab";
    private const string ControllerPath = Base + "GasMaskAnimator.controller";
    private static readonly string[] ClipNames =
        { "Breathing Idle", "Running", "Jumping Up", "Falling", "Falling Flat Impact", "Getting Up" };

    // The controller and prefab are committed assets. Opening the project does not
    // require running this command; it only validates and repairs a missing visual.
    [MenuItem("Tools/Character/Set Up Gas Mask Animations")]
    public static void SetUp()
    {
        CheckLfsContent();

        GameObject model = AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath);
        if (model == null || model.GetComponentsInChildren<SkinnedMeshRenderer>(true).Length == 0)
            throw new InvalidOperationException("Gas mask FBX did not import a visible mesh: " + ModelPath);

        AnimationClip[] clips = ClipNames.Select(GetClip).ToArray();
        AnimatorController controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath);
        if (controller == null || controller.layers.Length == 0)
            throw new InvalidOperationException("Missing Animator Controller: " + ControllerPath);
        if (!controller.parameters.Any(p => p.name == "Speed" && p.type == AnimatorControllerParameterType.Float))
            throw new InvalidOperationException("Animator Controller needs a float Speed parameter: " + ControllerPath);
        string[] states = controller.layers[0].stateMachine.states.Select(s => s.state.name).ToArray();
        foreach (string name in ClipNames.Skip(2).Prepend("Locomotion"))
            if (!states.Contains(name))
                throw new InvalidOperationException("Animator Controller is missing state " + name + ": " + ControllerPath);

        if (AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath) == null)
            throw new InvalidOperationException("Missing player prefab: " + PrefabPath);

        GameObject root = PrefabUtility.LoadPrefabContents(PrefabPath);
        try
        {
            PlayerController player = root.GetComponent<PlayerController>();
            if (player == null)
                throw new InvalidOperationException("Player prefab has no PlayerController: " + PrefabPath);

            Transform visual = root.transform.Find("Gas Mask Visual");
            bool needsRepair = visual == null ||
                visual.GetComponentsInChildren<SkinnedMeshRenderer>(true).Length == 0;
            if (needsRepair)
            {
                // Replace an empty placeholder with an instance of the imported
                // model. Only Player.prefab is ever written, never the source FBX.
                if (visual != null) UnityEngine.Object.DestroyImmediate(visual.gameObject);
                GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(model, root.transform);
                if (instance == null)
                    throw new InvalidOperationException("Could not instantiate gas mask model: " + ModelPath);
                instance.name = "Gas Mask Visual";
                visual = instance.transform;
            }

            Animator animator = visual.GetComponent<Animator>();
            if (animator == null) animator = visual.gameObject.AddComponent<Animator>();
            bool changed = needsRepair ||
                visual.localPosition != new Vector3(0f, -1.1f, 0f) ||
                visual.localRotation != Quaternion.identity ||
                visual.localScale != Vector3.one ||
                animator.runtimeAnimatorController != controller || animator.applyRootMotion ||
                player.animator != animator || player.jumpingClip != clips[2] ||
                player.impactClip != clips[4] || player.gettingUpClip != clips[5];

            if (changed)
            {
                visual.localPosition = new Vector3(0f, -1.1f, 0f);
                visual.localRotation = Quaternion.identity;
                visual.localScale = Vector3.one;
                animator.runtimeAnimatorController = controller;
                animator.applyRootMotion = false;
                player.animator = animator;
                player.jumpingClip = clips[2];
                player.impactClip = clips[4];
                player.gettingUpClip = clips[5];
                PrefabUtility.SaveAsPrefabAsset(root, PrefabPath, out bool saved);
                if (!saved) throw new InvalidOperationException("Could not save player prefab: " + PrefabPath);
            }

            Debug.Log(changed ? "Gas mask player prefab repaired." : "Gas mask player prefab is ready.");
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    private static AnimationClip GetClip(string name)
    {
        string path = Base + "Animations/Ch35_nonPBR@" + name + ".fbx";
        AnimationClip clip = AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>()
            .FirstOrDefault(c => !c.name.StartsWith("__preview__"));
        if (clip == null) throw new InvalidOperationException("Missing imported animation clip: " + path);
        return clip;
    }

    private static void CheckLfsContent()
    {
        foreach (string path in new[] { ModelPath }.Concat(
            ClipNames.Select(name => Base + "Animations/Ch35_nonPBR@" + name + ".fbx")))
        {
            string fullPath = Path.GetFullPath(Path.Combine(Application.dataPath, "..", path));
            if (!File.Exists(fullPath) || new FileInfo(fullPath).Length < 1024)
                throw new InvalidOperationException(
                    "Missing Git LFS model or animation data: " + path +
                    ". Install Git LFS and run 'git lfs pull' in the project folder, then reopen Unity.");
        }
    }
}
