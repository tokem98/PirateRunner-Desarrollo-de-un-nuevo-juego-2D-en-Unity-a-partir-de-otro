using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;

using RedRunner.TerrainGeneration;

/// <summary>
/// One-shot fix for all 3 level scenes and their Generation Settings assets.
///
/// For each scene:
///   - Sets BackgroundThemeManager ForestStartX / CaveStartX to correct values
///   - Assigns the correct TerrainGenerationSettings asset to TerrainGenerator.m_Settings
///
/// For each Generation Settings asset:
///   - Ensures LevelLength = -1 (infinite terrain)
///
/// Run via:  Tools > Pirate Runner > Fix All Scenes
/// </summary>
public class FixAllScenes
{
    // Scene paths
    private const string BeachScene  = "Assets/Scenes/Level1_Beach.unity";
    private const string ForestScene = "Assets/Scenes/Level2_Forest.unity";
    private const string CaveScene   = "Assets/Scenes/Level3_Cave.unity";

    // Generation Settings asset names (note the intentional typos in the originals)
    private const string BeachSettingsName  = "Gaeneration Settings Beach";
    private const string ForestSettingsName = "Generation Sesttings Forest";
    private const string CaveSettingsName   = "Generation Settings Cave";

    [MenuItem("Tools/Pirate Runner/Fix All Scenes")]
    public static void Run()
    {
        if (!EditorUtility.DisplayDialog("Fix All Scenes",
            "This will:\n\n" +
            "1) Fix BackgroundThemeManager zones in all 3 level scenes\n" +
            "2) Assign correct Generation Settings to each TerrainGenerator\n" +
            "3) Set LevelLength = -1 on all Generation Settings assets\n\n" +
            "Continue?", "Yes", "Cancel"))
        {
            return;
        }

        EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo();

        // --- Step 1: Fix Generation Settings assets (LevelLength) ---
        int soFixed = FixGenerationSettings();

        // --- Step 2: Load settings assets for scene assignment ---
        TerrainGenerationSettings beachSettings  = FindSettings(BeachSettingsName);
        TerrainGenerationSettings forestSettings = FindSettings(ForestSettingsName);
        TerrainGenerationSettings caveSettings   = FindSettings(CaveSettingsName);

        if (beachSettings == null)
            Debug.LogError("[FixAllScenes] Could not find: " + BeachSettingsName);
        if (forestSettings == null)
            Debug.LogError("[FixAllScenes] Could not find: " + ForestSettingsName);
        if (caveSettings == null)
            Debug.LogError("[FixAllScenes] Could not find: " + CaveSettingsName);

        // --- Step 3: Fix each scene ---
        int scenesFixed = 0;

        if (FixScene(BeachScene, 99999f, 99999f, beachSettings))
            scenesFixed++;

        if (FixScene(ForestScene, 0f, 99999f, forestSettings))
            scenesFixed++;

        if (FixScene(CaveScene, 0f, 0f, caveSettings))
            scenesFixed++;

        // --- Done ---
        string msg =
            "All fixes applied!\n\n" +
            "Generation Settings fixed (LevelLength → -1): " + soFixed + "\n" +
            "Scenes fixed: " + scenesFixed + "/3\n\n" +
            "Beach:  ForestStartX=99999, CaveStartX=99999, Settings=" + (beachSettings != null ? beachSettings.name : "MISSING") + "\n" +
            "Forest: ForestStartX=0, CaveStartX=99999, Settings=" + (forestSettings != null ? forestSettings.name : "MISSING") + "\n" +
            "Cave:   ForestStartX=0, CaveStartX=0, Settings=" + (caveSettings != null ? caveSettings.name : "MISSING");

        Debug.Log("[FixAllScenes] " + msg);
        EditorUtility.DisplayDialog("Fix All Scenes — Complete", msg, "OK");
    }

    // =================================================================
    //  Fix LevelLength on all TerrainGenerationSettings assets
    // =================================================================

    private static int FixGenerationSettings()
    {
        int count = 0;
        string[] guids = AssetDatabase.FindAssets("t:TerrainGenerationSettings");

        foreach (string guid in guids)
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            TerrainGenerationSettings settings =
                AssetDatabase.LoadAssetAtPath<TerrainGenerationSettings>(path);
            if (settings == null) continue;

            SerializedObject so = new SerializedObject(settings);
            SerializedProperty prop = so.FindProperty("m_LevelLength");
            if (prop == null) continue;

            float old = prop.floatValue;
            if (old > 0f)
            {
                prop.floatValue = -1f;
                so.ApplyModifiedProperties();
                EditorUtility.SetDirty(settings);
                count++;
                Debug.Log("[FixAllScenes] " + path + ": LevelLength " + old + " → -1");
            }
            else
            {
                Debug.Log("[FixAllScenes] " + path + ": LevelLength already " + old + " (OK)");
            }
        }

        AssetDatabase.SaveAssets();
        return count;
    }

    // =================================================================
    //  Find a TerrainGenerationSettings asset by name
    // =================================================================

    private static TerrainGenerationSettings FindSettings(string assetName)
    {
        string[] guids = AssetDatabase.FindAssets(assetName + " t:TerrainGenerationSettings");
        foreach (string guid in guids)
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            TerrainGenerationSettings s =
                AssetDatabase.LoadAssetAtPath<TerrainGenerationSettings>(path);
            if (s != null) return s;
        }

        // Fallback: search all and match by name substring
        guids = AssetDatabase.FindAssets("t:TerrainGenerationSettings");
        foreach (string guid in guids)
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            if (path.Contains(assetName) || System.IO.Path.GetFileNameWithoutExtension(path) == assetName)
            {
                TerrainGenerationSettings s =
                    AssetDatabase.LoadAssetAtPath<TerrainGenerationSettings>(path);
                if (s != null) return s;
            }
        }

        return null;
    }

    // =================================================================
    //  Fix a single scene
    // =================================================================

    private static bool FixScene(string scenePath, float forestStartX, float caveStartX,
                                  TerrainGenerationSettings settings)
    {
        string guid = AssetDatabase.AssetPathToGUID(scenePath);
        if (string.IsNullOrEmpty(guid))
        {
            Debug.LogError("[FixAllScenes] Scene not found: " + scenePath);
            return false;
        }

        Scene scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
        Debug.Log("[FixAllScenes] Opened: " + scenePath);

        bool changed = false;
        GameObject[] roots = scene.GetRootGameObjects();

        // --- Fix BackgroundThemeManager ---
        foreach (GameObject root in roots)
        {
            BackgroundThemeManager[] managers =
                root.GetComponentsInChildren<BackgroundThemeManager>(true);

            foreach (BackgroundThemeManager btm in managers)
            {
                SerializedObject so = new SerializedObject(btm);
                SerializedProperty forestProp = so.FindProperty("m_ForestStartX");
                SerializedProperty caveProp   = so.FindProperty("m_CaveStartX");

                bool btmChanged = false;

                if (forestProp != null)
                {
                    if (forestProp.floatValue != forestStartX)
                    {
                        Debug.Log("[FixAllScenes]   BackgroundThemeManager ForestStartX: " +
                                  forestProp.floatValue + " → " + forestStartX);
                        forestProp.floatValue = forestStartX;
                        btmChanged = true;
                    }
                }

                if (caveProp != null)
                {
                    if (caveProp.floatValue != caveStartX)
                    {
                        Debug.Log("[FixAllScenes]   BackgroundThemeManager CaveStartX: " +
                                  caveProp.floatValue + " → " + caveStartX);
                        caveProp.floatValue = caveStartX;
                        btmChanged = true;
                    }
                }

                if (btmChanged)
                {
                    so.ApplyModifiedProperties();
                    EditorUtility.SetDirty(btm);
                    changed = true;
                }
                else
                {
                    Debug.Log("[FixAllScenes]   BackgroundThemeManager zones already correct");
                }
            }
        }

        // --- Fix TerrainGenerator.m_Settings ---
        if (settings != null)
        {
            foreach (GameObject root in roots)
            {
                TerrainGenerator[] generators =
                    root.GetComponentsInChildren<TerrainGenerator>(true);

                foreach (TerrainGenerator gen in generators)
                {
                    SerializedObject so = new SerializedObject(gen);
                    SerializedProperty settingsProp = so.FindProperty("m_Settings");

                    if (settingsProp != null)
                    {
                        Object current = settingsProp.objectReferenceValue;
                        if (current != settings)
                        {
                            string oldName = current != null ? current.name : "NULL";
                            Debug.Log("[FixAllScenes]   TerrainGenerator Settings: " +
                                      oldName + " → " + settings.name);
                            settingsProp.objectReferenceValue = settings;
                            so.ApplyModifiedProperties();
                            EditorUtility.SetDirty(gen);
                            changed = true;
                        }
                        else
                        {
                            Debug.Log("[FixAllScenes]   TerrainGenerator Settings already correct: " +
                                      settings.name);
                        }
                    }
                }
            }
        }

        // --- Save ---
        if (changed)
        {
            EditorSceneManager.MarkSceneDirty(scene);
        }
        EditorSceneManager.SaveScene(scene);

        Debug.Log("[FixAllScenes] Saved: " + scenePath + (changed ? " (modified)" : " (no changes needed)"));
        return true;
    }
}
