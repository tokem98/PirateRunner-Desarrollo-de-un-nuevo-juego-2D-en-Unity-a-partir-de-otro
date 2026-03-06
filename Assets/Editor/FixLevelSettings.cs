using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;

using RedRunner.TerrainGeneration;

/// <summary>
/// One-time fix for two bugs:
///   1. Level1_Beach BackgroundThemeManager shows forest — sets ForestStartX/CaveStartX = 99999
///   2. Game ends too quickly — sets LevelLength = -1 (infinite) on all Generation Settings
///
/// Also verifies Level2_Forest and Level3_Cave BackgroundThemeManager zone values.
///
/// Run via:  Tools > Pirate Runner > Fix Level Settings
/// </summary>
public class FixLevelSettings
{
    // Scene paths and expected zone overrides [ForestStartX, CaveStartX]
    private static readonly string[] ScenePaths = new string[]
    {
        "Assets/Scenes/Level1_Beach.unity",
        "Assets/Scenes/Level2_Forest.unity",
        "Assets/Scenes/Level3_Cave.unity",
    };

    private static readonly float[][] ExpectedZones = new float[][]
    {
        new float[] { 99999f, 99999f },  // Beach: never leave beach
        new float[] { 0f,     99999f },  // Forest: start in forest, never reach cave
        new float[] { 0f,     0f     },  // Cave: start in cave immediately
    };

    [MenuItem("Tools/Pirate Runner/Fix Level Settings")]
    public static void Run()
    {
        EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo();

        int soFixed = FixAllGenerationSettings();
        int scenesFixed = FixAllScenes();

        string msg =
            "Fix complete!\n\n" +
            "Generation Settings fixed: " + soFixed + " (LevelLength → -1)\n" +
            "Scenes fixed: " + scenesFixed + " (BackgroundThemeManager zones)\n\n" +
            "Check Console for details.";

        Debug.Log("[FixLevelSettings] Done — " + soFixed + " SOs, " + scenesFixed + " scenes fixed.");
        EditorUtility.DisplayDialog("Fix Level Settings", msg, "OK");
    }

    // =================================================================
    //  Fix LevelLength on ALL TerrainGenerationSettings assets
    // =================================================================

    private static int FixAllGenerationSettings()
    {
        int fixed_count = 0;
        string[] guids = AssetDatabase.FindAssets("t:TerrainGenerationSettings");

        foreach (string guid in guids)
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            TerrainGenerationSettings settings = AssetDatabase.LoadAssetAtPath<TerrainGenerationSettings>(path);
            if (settings == null) continue;

            SerializedObject so = new SerializedObject(settings);
            SerializedProperty levelLenProp = so.FindProperty("m_LevelLength");

            if (levelLenProp != null)
            {
                float oldVal = levelLenProp.floatValue;
                if (oldVal > 0f)
                {
                    levelLenProp.floatValue = -1f;
                    so.ApplyModifiedProperties();
                    EditorUtility.SetDirty(settings);
                    fixed_count++;
                    Debug.Log("[FixLevelSettings] " + path +
                              ": LevelLength " + oldVal + " → -1 (infinite)");
                }
                else
                {
                    Debug.Log("[FixLevelSettings] " + path +
                              ": LevelLength already " + oldVal + " (OK)");
                }
            }
        }

        AssetDatabase.SaveAssets();
        return fixed_count;
    }

    // =================================================================
    //  Fix BackgroundThemeManager zone values in each scene
    // =================================================================

    private static int FixAllScenes()
    {
        int fixed_count = 0;

        for (int i = 0; i < ScenePaths.Length; i++)
        {
            string scenePath = ScenePaths[i];
            float expectedForest = ExpectedZones[i][0];
            float expectedCave = ExpectedZones[i][1];

            string guid = AssetDatabase.AssetPathToGUID(scenePath);
            if (string.IsNullOrEmpty(guid))
            {
                Debug.LogWarning("[FixLevelSettings] Scene not found: " + scenePath);
                continue;
            }

            Scene scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
            bool changed = false;

            GameObject[] roots = scene.GetRootGameObjects();
            foreach (GameObject root in roots)
            {
                BackgroundThemeManager[] managers =
                    root.GetComponentsInChildren<BackgroundThemeManager>(true);

                foreach (BackgroundThemeManager btm in managers)
                {
                    SerializedObject so = new SerializedObject(btm);
                    SerializedProperty forestProp = so.FindProperty("m_ForestStartX");
                    SerializedProperty caveProp = so.FindProperty("m_CaveStartX");
                    bool thisChanged = false;

                    if (forestProp != null && forestProp.floatValue != expectedForest)
                    {
                        Debug.Log("[FixLevelSettings] " + scenePath +
                                  ": ForestStartX " + forestProp.floatValue +
                                  " → " + expectedForest);
                        forestProp.floatValue = expectedForest;
                        thisChanged = true;
                    }

                    if (caveProp != null && caveProp.floatValue != expectedCave)
                    {
                        Debug.Log("[FixLevelSettings] " + scenePath +
                                  ": CaveStartX " + caveProp.floatValue +
                                  " → " + expectedCave);
                        caveProp.floatValue = expectedCave;
                        thisChanged = true;
                    }

                    if (thisChanged)
                    {
                        so.ApplyModifiedProperties();
                        EditorUtility.SetDirty(btm);
                        changed = true;
                    }
                    else
                    {
                        Debug.Log("[FixLevelSettings] " + scenePath +
                                  ": BackgroundThemeManager zones already correct");
                    }
                }
            }

            if (changed)
            {
                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
                fixed_count++;
                Debug.Log("[FixLevelSettings] Saved: " + scenePath);
            }
        }

        return fixed_count;
    }
}
