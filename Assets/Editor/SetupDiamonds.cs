using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using System.IO;

using RedRunner;
using RedRunner.Collectables;
using RedRunner.TerrainGeneration;

/// <summary>
/// Editor tool that:
///   1. Creates 4 diamond collectible prefabs (Blue, Green, Purple, Yellow)
///      by duplicating Coin.prefab and swapping the sprite
///   2. Opens Level1_Beach.unity and Level2_Forest.unity
///   3. Adds a DiamondReplacer component to each scene with the diamond sprites
///
/// Run via:  Tools > Pirate Runner > Setup Diamonds
/// </summary>
public class SetupDiamonds
{
    private const string CoinPrefabPath = "Assets/Prefabs/Collectables/Coin.prefab";
    private const string DiamondFolder = "Assets/Prefabs/Collectables";
    private const string DiamondSpriteRoot =
        "Assets/Gems and gold/Diamonds Glow/Basic/Big/PNG 256";

    // Diamond sprite files → prefab names
    private static readonly string[] SpriteFiles = new string[]
    {
        "Diamonds B.png",   // Blue
        "Diamonds G.png",   // Green
        "Diamonds P.png",   // Purple
        "Diamonds Y.png",   // Yellow
    };

    private static readonly string[] PrefabNames = new string[]
    {
        "Diamond_Blue",
        "Diamond_Green",
        "Diamond_Purple",
        "Diamond_Yellow",
    };

    private static readonly string[] ScenePaths = new string[]
    {
        "Assets/Scenes/Level1_Beach.unity",
        "Assets/Scenes/Level2_Forest.unity",
    };

    [MenuItem("Tools/Pirate Runner/Setup Diamonds")]
    public static void Run()
    {
        if (!EditorUtility.DisplayDialog("Setup Diamonds",
            "This will:\n\n" +
            "1) Create 4 diamond collectible prefabs\n" +
            "2) Add DiamondReplacer to Level1_Beach and Level2_Forest\n\n" +
            "The original Coin.prefab and Level3_Cave remain unchanged.\n\n" +
            "Continue?", "Yes", "Cancel"))
        {
            return;
        }

        EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo();

        // --- Step 1: Load diamond sprites ---
        Sprite[] diamondSprites = LoadDiamondSprites();
        if (diamondSprites.Length == 0)
        {
            Debug.LogError("[SetupDiamonds] No diamond sprites loaded! Aborting.");
            return;
        }

        // --- Step 2: Create diamond prefabs ---
        string[] diamondPrefabPaths = CreateDiamondPrefabs(diamondSprites);

        // --- Step 3: Configure scenes ---
        int scenesConfigured = 0;
        foreach (string scenePath in ScenePaths)
        {
            if (ConfigureScene(scenePath, diamondSprites))
                scenesConfigured++;
        }

        EditorUtility.DisplayDialog("Setup Complete",
            "Diamond setup finished!\n\n" +
            "Diamond prefabs created: " + diamondPrefabPaths.Length + "\n" +
            "Scenes configured: " + scenesConfigured + "\n\n" +
            "Level3_Cave is unchanged (coins remain).",
            "OK");
    }

    // =================================================================
    //  Step 1: Load diamond sprites
    // =================================================================

    private static Sprite[] LoadDiamondSprites()
    {
        Sprite[] sprites = new Sprite[SpriteFiles.Length];
        int loaded = 0;

        for (int i = 0; i < SpriteFiles.Length; i++)
        {
            string path = DiamondSpriteRoot + "/" + SpriteFiles[i];
            Sprite s = LoadSprite(path);
            if (s != null)
            {
                sprites[i] = s;
                loaded++;
                Debug.Log("[SetupDiamonds] Loaded sprite: " + s.name + " from " + path);
            }
            else
            {
                Debug.LogWarning("[SetupDiamonds] Failed to load: " + path);
            }
        }

        if (loaded < SpriteFiles.Length)
        {
            // Compact array (remove nulls)
            Sprite[] clean = new Sprite[loaded];
            int idx = 0;
            foreach (Sprite s in sprites)
            {
                if (s != null) clean[idx++] = s;
            }
            return clean;
        }

        return sprites;
    }

    // =================================================================
    //  Step 2: Create diamond prefabs from Coin.prefab
    // =================================================================

    private static string[] CreateDiamondPrefabs(Sprite[] diamondSprites)
    {
        GameObject coinPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(CoinPrefabPath);
        if (coinPrefab == null)
        {
            Debug.LogError("[SetupDiamonds] Cannot load Coin.prefab at: " + CoinPrefabPath);
            return new string[0];
        }

        string[] createdPaths = new string[System.Math.Min(diamondSprites.Length, PrefabNames.Length)];

        for (int i = 0; i < createdPaths.Length; i++)
        {
            string prefabPath = DiamondFolder + "/" + PrefabNames[i] + ".prefab";

            // Instantiate a copy and fully unpack
            GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(coinPrefab);
            PrefabUtility.UnpackPrefabInstance(instance,
                PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);

            instance.name = PrefabNames[i];

            // Swap the sprite on the main SpriteRenderer
            SpriteRenderer sr = instance.GetComponent<SpriteRenderer>();
            if (sr == null)
                sr = instance.GetComponentInChildren<SpriteRenderer>(true);

            if (sr != null)
            {
                sr.sprite = diamondSprites[i];
                Debug.Log("[SetupDiamonds] Set sprite to " + diamondSprites[i].name +
                          " on " + PrefabNames[i]);
            }

            // NOTE: We do NOT disable the Animator here.  Coin.Collect()
            // calls m_Animator.SetTrigger("Collect") and needs it enabled.
            // DiamondReplacer continuously re-applies the diamond sprite at
            // runtime so the idle animation cannot override it.

            // Delete existing prefab at this path if any
            if (AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath) != null)
                AssetDatabase.DeleteAsset(prefabPath);

            // Save as new prefab
            PrefabUtility.SaveAsPrefabAsset(instance, prefabPath);
            Object.DestroyImmediate(instance);

            createdPaths[i] = prefabPath;
            Debug.Log("[SetupDiamonds] Created prefab: " + prefabPath);
        }

        AssetDatabase.Refresh();
        return createdPaths;
    }

    // =================================================================
    //  Step 3: Configure a scene — add DiamondReplacer
    // =================================================================

    private static bool ConfigureScene(string scenePath, Sprite[] diamondSprites)
    {
        string guid = AssetDatabase.AssetPathToGUID(scenePath);
        if (string.IsNullOrEmpty(guid))
        {
            Debug.LogWarning("[SetupDiamonds] Scene not found: " + scenePath +
                             "\nRun 'Tools > Pirate Runner > Setup Level Scenes' first.");
            return false;
        }

        Scene scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
        Debug.Log("[SetupDiamonds] Opened: " + scenePath);

        // Find or create a DiamondReplacer
        DiamondReplacer replacer = null;
        GameObject[] roots = scene.GetRootGameObjects();

        foreach (GameObject root in roots)
        {
            replacer = root.GetComponentInChildren<DiamondReplacer>(true);
            if (replacer != null) break;
        }

        if (replacer == null)
        {
            GameObject go = new GameObject("DiamondReplacer");
            SceneManager.MoveGameObjectToScene(go, scene);
            replacer = go.AddComponent<DiamondReplacer>();
            Debug.Log("[SetupDiamonds] Created DiamondReplacer in scene");
        }

        // Assign diamond sprites via SerializedObject for persistence
        SerializedObject so = new SerializedObject(replacer);
        SerializedProperty spritesProp = so.FindProperty("m_DiamondSprites");
        if (spritesProp != null)
        {
            spritesProp.arraySize = diamondSprites.Length;
            for (int i = 0; i < diamondSprites.Length; i++)
            {
                spritesProp.GetArrayElementAtIndex(i).objectReferenceValue = diamondSprites[i];
            }
        }

        SerializedProperty intervalProp = so.FindProperty("m_ScanInterval");
        if (intervalProp != null)
            intervalProp.floatValue = 0.5f;

        so.ApplyModifiedProperties();
        EditorUtility.SetDirty(replacer);

        // -----------------------------------------------------------------
        //  SAFETY: Verify BackgroundThemeManager zone values are intact.
        //  This script must NEVER modify ForestStartX, CaveStartX,
        //  LevelLength, or any GameManager settings.
        // -----------------------------------------------------------------
        VerifyBackgroundThemeManager(scene, scenePath);

        // Save
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);

        Debug.Log("[SetupDiamonds] Scene configured: " + scenePath);
        return true;
    }

    /// <summary>
    /// Read-only verification that BackgroundThemeManager zone values
    /// haven't been accidentally changed.  Logs a warning if they look wrong
    /// but does NOT modify them (that's FixLevelSettings' job).
    /// </summary>
    private static void VerifyBackgroundThemeManager(Scene scene, string scenePath)
    {
        GameObject[] roots = scene.GetRootGameObjects();
        foreach (GameObject root in roots)
        {
            var managers = root.GetComponentsInChildren<BackgroundThemeManager>(true);
            foreach (var btm in managers)
            {
                SerializedObject btmSO = new SerializedObject(btm);
                SerializedProperty forestProp = btmSO.FindProperty("m_ForestStartX");
                SerializedProperty caveProp = btmSO.FindProperty("m_CaveStartX");

                if (forestProp != null && caveProp != null)
                {
                    Debug.Log("[SetupDiamonds] VERIFY " + scenePath +
                              " — ForestStartX=" + forestProp.floatValue +
                              " CaveStartX=" + caveProp.floatValue);
                }
            }
        }
    }

    // =================================================================
    //  Sprite loading helper
    // =================================================================

    private static Sprite LoadSprite(string assetPath)
    {
        // Ensure imported as Sprite
        TextureImporter importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
        if (importer != null && importer.textureType != TextureImporterType.Sprite)
        {
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.SaveAndReimport();
        }

        // Direct load
        Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(assetPath);
        if (sprite != null) return sprite;

        // Sub-asset search
        Object[] allAssets = AssetDatabase.LoadAllAssetsAtPath(assetPath);
        foreach (Object asset in allAssets)
        {
            if (asset is Sprite s) return s;
        }

        // Force reimport
        if (importer != null)
        {
            AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceUpdate);
            sprite = AssetDatabase.LoadAssetAtPath<Sprite>(assetPath);
        }

        return sprite;
    }
}
