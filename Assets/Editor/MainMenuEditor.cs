using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(MainMenu))]
public class MainMenuEditor : Editor
{
    public override void OnInspectorGUI()
    {
        serializedObject.Update();
        EditorGUI.BeginChangeCheck();
        DrawDefaultInspector();
        bool changed = EditorGUI.EndChangeCheck();
        serializedObject.ApplyModifiedProperties();

        if (changed)
            SyncLevels();

        EditorGUILayout.HelpBox("Assigned scenes are added to Build Settings automatically. Save the MainMenu scene after editing Levels.", MessageType.Info);
    }

    private void SyncLevels()
    {
        MainMenu menu = (MainMenu)target;
        List<EditorBuildSettingsScene> buildScenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
        bool buildChanged = false;

        foreach (MainMenu.Level level in menu.levels)
        {
            string path = level.scene != null ? AssetDatabase.GetAssetPath(level.scene) : string.Empty;
            if (level.scenePath != path)
            {
                Undo.RecordObject(menu, "Assign menu level scene");
                level.scenePath = path;
                EditorUtility.SetDirty(menu);
            }
            if (string.IsNullOrEmpty(path)) continue;

            int index = buildScenes.FindIndex(scene => scene.path == path);
            if (index < 0)
            {
                buildScenes.Add(new EditorBuildSettingsScene(path, true));
                buildChanged = true;
            }
            else if (!buildScenes[index].enabled)
            {
                buildScenes[index].enabled = true;
                buildChanged = true;
            }
        }

        if (buildChanged)
            EditorBuildSettings.scenes = buildScenes.ToArray();
    }
}
