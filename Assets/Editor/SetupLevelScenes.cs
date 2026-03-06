using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using System.Collections.Generic;

using RedRunner.TerrainGeneration;

/// <summary>
/// Editor tool that creates 3 level scenes from Play.unity with zone-locked settings,
/// and configures Build Settings.
///
/// Run via:  Tools > Pirate Runner > Setup Level Scenes
/// </summary>
public class SetupLevelScenes
{
    private const string SourceScene = "Assets/Scenes/Play.unity";
    private const string CreationScene = "Assets/Scenes/Creation.unity";

    private static readonly string[] LevelPaths = new string[]
    {
        "Assets/Scenes/Level1_Beach.unity",
        "Assets/Scenes/Level2_Forest.unity",
        "Assets/Scenes/Level3_Cave.unity",
    };

    // ForestStartX, CaveStartX per level
    private static readonly float[][] ZoneOverrides = new float[][]
    {
        new float[] { 99999f, 99999f },  // Beach: never leave beach
        new float[] { 0f,     99999f },  // Forest: start in forest immediately
        new float[] { 0f,     0f     },  // Cave: start in cave immediately
    };

    [MenuItem("Tools/Pirate Runner/Setup Level Scenes")]
    public static void Run()
    {
        // Confirm
        if (!EditorUtility.DisplayDialog(
            "Setup Level Scenes",
            "This will:\n" +
            "1) Copy Play.unity -> Level1_Beach, Level2_Forest, Level3_Cave\n" +
            "2) Set zone distances in each scene\n" +
            "3) Configure Build Settings\n\n" +
            "Continue?",
            "Yes", "Cancel"))
        {
            return;
        }

        // Save current scene first
        EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo();

        // --- Step 1: Copy the scenes ---
        for (int i = 0; i < LevelPaths.Length; i++)
        {
            if (!AssetDatabase.CopyAsset(SourceScene, LevelPaths[i]))
            {
                // If file already exists, delete and retry
                AssetDatabase.DeleteAsset(LevelPaths[i]);
                if (!AssetDatabase.CopyAsset(SourceScene, LevelPaths[i]))
                {
                    Debug.LogError("[SetupLevels] Failed to copy " + SourceScene + " -> " + LevelPaths[i]);
                    return;
                }
            }
            Debug.Log("[SetupLevels] Copied -> " + LevelPaths[i]);
        }

        AssetDatabase.Refresh();

        // --- Step 2: Open each scene and modify BackgroundThemeManager ---
        for (int i = 0; i < LevelPaths.Length; i++)
        {
            ConfigureScene(LevelPaths[i], ZoneOverrides[i][0], ZoneOverrides[i][1]);
        }

        // --- Step 3: Configure Build Settings ---
        List<EditorBuildSettingsScene> scenes = new List<EditorBuildSettingsScene>();
        scenes.Add(new EditorBuildSettingsScene(CreationScene, true));
        for (int i = 0; i < LevelPaths.Length; i++)
            scenes.Add(new EditorBuildSettingsScene(LevelPaths[i], true));

        EditorBuildSettings.scenes = scenes.ToArray();
        Debug.Log("[SetupLevels] Build Settings configured with " + scenes.Count + " scenes");

        // Log final state
        for (int i = 0; i < EditorBuildSettings.scenes.Length; i++)
        {
            var s = EditorBuildSettings.scenes[i];
            Debug.Log("[SetupLevels]   " + i + ": " + s.path + " (enabled=" + s.enabled + ")");
        }

        EditorUtility.DisplayDialog("Done!",
            "3 level scenes created and Build Settings configured:\n\n" +
            "0: Creation.unity\n" +
            "1: Level1_Beach.unity  (ForestStartX=99999, CaveStartX=99999)\n" +
            "2: Level2_Forest.unity (ForestStartX=0, CaveStartX=99999)\n" +
            "3: Level3_Cave.unity   (ForestStartX=0, CaveStartX=0)",
            "OK");
    }

    private static void ConfigureScene(string scenePath, float forestStartX, float caveStartX)
    {
        Debug.Log("[SetupLevels] Configuring " + scenePath +
                  " ForestStartX=" + forestStartX + " CaveStartX=" + caveStartX);

        // Open the scene additively so we can edit it
        Scene scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);

        int configured = 0;

        // Find all BackgroundThemeManager components in the scene
        GameObject[] roots = scene.GetRootGameObjects();
        foreach (GameObject root in roots)
        {
            BackgroundThemeManager[] managers = root.GetComponentsInChildren<BackgroundThemeManager>(true);
            foreach (BackgroundThemeManager btm in managers)
            {
                SerializedObject so = new SerializedObject(btm);

                SerializedProperty forestProp = so.FindProperty("m_ForestStartX");
                SerializedProperty caveProp = so.FindProperty("m_CaveStartX");

                if (forestProp != null)
                {
                    forestProp.floatValue = forestStartX;
                    Debug.Log("[SetupLevels]   Set m_ForestStartX = " + forestStartX);
                }
                else
                {
                    Debug.LogWarning("[SetupLevels]   Property m_ForestStartX not found on " + btm.gameObject.name);
                }

                if (caveProp != null)
                {
                    caveProp.floatValue = caveStartX;
                    Debug.Log("[SetupLevels]   Set m_CaveStartX = " + caveStartX);
                }
                else
                {
                    Debug.LogWarning("[SetupLevels]   Property m_CaveStartX not found on " + btm.gameObject.name);
                }

                so.ApplyModifiedProperties();
                EditorUtility.SetDirty(btm);
                configured++;
            }
        }

        if (configured == 0)
        {
            Debug.LogWarning("[SetupLevels]   No BackgroundThemeManager found in " + scenePath +
                             "! The component may need to be added to a GameObject in the scene first.");
        }

        // Save the scene
        EditorSceneManager.SaveScene(scene);
        Debug.Log("[SetupLevels]   Saved " + scenePath + " (" + configured + " manager(s) configured)");
    }
}
