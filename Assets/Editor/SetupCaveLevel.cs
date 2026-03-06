using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using System.Collections.Generic;
using System.IO;

using RedRunner.TerrainGeneration;

/// <summary>
/// Complete cave level setup — prefab-based approach (no runtime swapping):
///   1. Creates cave-themed block prefabs (duplicates originals, swaps sprites to cave tileset)
///   2. Creates cave-themed ground prefabs (same approach)
///   3. Assigns them to Generation Settings Cave ScriptableObject
///   4. Opens Level3_Cave.unity — assigns cave settings, disables particles/water/trees
///
/// SAFETY: This script must NEVER modify:
///   - LevelLength on any TerrainGenerationSettings (must stay -1 / infinite)
///   - BackgroundThemeManager ForestStartX / CaveStartX zone distances
///   - GameManager settings (timers, scores, etc.)
///
/// Run via:  Tools > Pirate Runner > Setup Cave Level
/// </summary>
public class SetupCaveLevel
{
    // Paths
    private const string CaveScenePath = "Assets/Scenes/Level3_Cave.unity";
    private const string CavePrefabFolder = "Assets/Prefabs/Blocks/Cave";
    private const string CaveGroundFolder = "Assets/Prefabs/Grounds/Cave";
    private const string OriginalBlocksFolder = "Assets/Prefabs/Blocks";
    private const string OriginalGroundsFolder = "Assets/Prefabs/Grounds";

    // Cave tileset sprite root
    private const string CaveTileRoot = "Assets/Cave Platformer Tileset/Individual PNG files/Tileset";
    private const string CaveTileset = CaveTileRoot + "/cave_tileset";
    private const string CaveBg32 = CaveTileRoot + "/bg_cave_blueish_32x32";

    // Names to force-disable in cave scene
    private static readonly string[] ForceDisableNames = new string[]
    {
        "sky waves particle system",
        "mint particle system",
        "mint 2 particle system",
        "cloud 1 particle system",
        "cloud 2 particle system",
        "cloud 3 particle system",
        "cloud 1 far particle system",
        "cloud 2 far particle system"
    };

    private static readonly string[] DisablePatterns = new string[]
    {
        "water", "ocean", "sea", "wave",
        "tree", "mint", "cloud", "sky",
        "environment"
    };

    private static readonly string[] ProtectPatterns = new string[]
    {
        "camera", "canvas", "event",
        "manager", "generator", "terrain",
        "cave", "red", "pirate", "character", "player",
        "coin", "chest", "gem", "collectable",
        "saw", "mace", "spike", "bullet",
        "audio", "sound", "music",
        "grass", "dirt", "column", "ground",
        "block", "middle", "start",
        "bgdisplay", "bg_", "backgroundimage"
    };

    // Sprite mapping: original sprite name keyword -> cave sprite key
    private static readonly Dictionary<string, string> SpriteMap = new Dictionary<string, string>()
    {
        // Top surface tiles
        { "grass",               "tile_1" },
        { "grassleft",           "tile_0" },
        { "grassright",          "tile_2" },
        { "grassmid",            "tile_1" },
        { "grasscliffmid",       "tile_1" },
        { "grasscliffleft",      "tile_0" },
        { "grasscliffright",     "tile_2" },
        { "grasshillleft",       "tile_3" },
        { "grasshillright",      "tile_5" },
        { "grasshillleft2",      "tile_3" },
        { "grasshillright2",     "tile_5" },
        { "grassjoinhillleft",   "tile_3" },
        { "grassjoinhillright",  "tile_5" },
        { "grassjoinhillleft2",  "tile_3" },
        { "grassjoinhillright2", "tile_5" },
        { "grassjoinhillright&left",  "tile_1" },
        { "grassjoinhillright&left2", "tile_1" },
        { "grasscolumn",         "tile_10" },
        // Fill / body
        { "dirt",                "tile_16" },
        { "dirtdown",            "tile_17" },
        { "dirtleft",            "tile_8" },
        { "dirtright",           "tile_9" },
        { "dirtleftcorner",      "tile_12" },
        { "dirtrightcorner",     "tile_13" },
        // Columns
        { "column",              "tile_10" },
        { "column_down",         "tile_10" },
        { "column_up",           "tile_10" },
        // Decorative
        { "asset40",             "tile_20" },
        { "asset41",             "tile_21" },
    };

    // Cached cave sprites
    private static Dictionary<string, Sprite> s_CaveSprites = new Dictionary<string, Sprite>();

    [MenuItem("Tools/Pirate Runner/Setup Cave Level")]
    public static void Run()
    {
        if (!EditorUtility.DisplayDialog("Setup Cave Level",
            "This will:\n\n" +
            "1) Create cave-themed block prefabs\n" +
            "2) Create cave-themed ground prefabs\n" +
            "3) Assign them to Generation Settings Cave\n" +
            "4) Configure Level3_Cave.unity scene\n" +
            "5) Disable water/cloud/tree objects\n\n" +
            "Continue?", "Yes", "Cancel"))
        {
            return;
        }

        EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo();

        // --- Step 0: Load cave sprites ---
        LoadCaveSprites();
        if (s_CaveSprites.Count == 0)
        {
            Debug.LogError("[SetupCave] No cave sprites loaded! Aborting.");
            return;
        }
        Debug.Log("[SetupCave] Loaded " + s_CaveSprites.Count + " cave sprites");

        // --- Step 1: Create cave ground prefab variants ---
        Dictionary<string, string> groundMapping = CreateCaveGroundPrefabs();

        // --- Step 2: Create cave block prefab variants ---
        List<Block> caveBlocks = CreateCaveBlockPrefabs(groundMapping);

        // --- Step 3: Assign to Generation Settings Cave ---
        AssignToSettings(caveBlocks);

        // --- Step 4: Configure the scene ---
        ConfigureCaveScene();

        EditorUtility.DisplayDialog("Setup Complete",
            "Cave level fully configured!\n\n" +
            "Cave ground prefabs: " + groundMapping.Count + "\n" +
            "Cave block prefabs: " + caveBlocks.Count + "\n\n" +
            "Open Level3_Cave.unity and press Play.",
            "OK");
    }

    // =================================================================
    //  Step 0: Load all cave tile sprites
    // =================================================================

    private static void LoadCaveSprites()
    {
        s_CaveSprites.Clear();

        // Load cave_tileset main tiles (16x16)
        for (int i = 0; i <= 47; i++)
        {
            string path = CaveTileset + "/main_tiles_16x16_" + i + ".png";
            Sprite s = LoadSprite(path);
            if (s != null) s_CaveSprites["tile_" + i] = s;
        }

        // Load bg_cave_blueish_32x32 tiles
        for (int i = 1; i <= 8; i++)
        {
            string path = CaveBg32 + "/bg_cave_blueish_32x32_tile_0" + i + ".png";
            Sprite s = LoadSprite(path);
            if (s != null) s_CaveSprites["bg32_" + i] = s;
        }
    }

    // =================================================================
    //  Step 1: Create cave-specific ground tile prefabs
    // =================================================================

    private static Dictionary<string, string> CreateCaveGroundPrefabs()
    {
        EnsureFolder(CaveGroundFolder);

        Dictionary<string, string> groundPrefabMapping = new Dictionary<string, string>();

        // Process all ground prefabs
        string[] groundGuids = AssetDatabase.FindAssets("t:Prefab", new[] { OriginalGroundsFolder });
        foreach (string guid in groundGuids)
        {
            string originalPath = AssetDatabase.GUIDToAssetPath(guid);

            // Skip if already in Cave subfolder or Dirt With Physics
            if (originalPath.Contains("/Cave/")) continue;
            if (originalPath.Contains("Dirt With Physics/")) continue;

            string prefabName = Path.GetFileNameWithoutExtension(originalPath);
            string cavePrefabPath = CaveGroundFolder + "/Cave_" + prefabName + ".prefab";

            // Load original
            GameObject originalPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(originalPath);
            if (originalPrefab == null)
            {
                Debug.LogWarning("[SetupCave] Cannot load prefab: " + originalPath);
                continue;
            }

            // Instantiate a copy and fully unpack
            GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(originalPrefab);
            PrefabUtility.UnpackPrefabInstance(instance, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);

            // Swap sprites on all SpriteRenderers
            bool anySwapped = SwapSpritesInHierarchy(instance);

            // Save as new prefab
            if (AssetDatabase.LoadAssetAtPath<GameObject>(cavePrefabPath) != null)
                AssetDatabase.DeleteAsset(cavePrefabPath);

            PrefabUtility.SaveAsPrefabAsset(instance, cavePrefabPath);
            Object.DestroyImmediate(instance);

            groundPrefabMapping[originalPath] = cavePrefabPath;

            if (anySwapped)
                Debug.Log("[SetupCave] Created cave ground: " + cavePrefabPath);
        }

        AssetDatabase.Refresh();
        Debug.Log("[SetupCave] Created " + groundPrefabMapping.Count + " cave ground prefabs");
        return groundPrefabMapping;
    }

    // =================================================================
    //  Step 2: Create cave block prefab variants
    // =================================================================

    private static List<Block> CreateCaveBlockPrefabs(Dictionary<string, string> groundMapping)
    {
        EnsureFolder(CavePrefabFolder);

        List<Block> caveBlocks = new List<Block>();

        // Find all block prefabs in the root Blocks folder
        string[] blockGuids = AssetDatabase.FindAssets("t:Prefab", new[] { OriginalBlocksFolder });
        foreach (string guid in blockGuids)
        {
            string originalPath = AssetDatabase.GUIDToAssetPath(guid);

            // Skip Cave subfolder; only process blocks in root Blocks folder
            if (originalPath.Contains("/Cave/")) continue;
            string dir = Path.GetDirectoryName(originalPath).Replace('\\', '/');
            if (dir != OriginalBlocksFolder) continue;

            string prefabName = Path.GetFileNameWithoutExtension(originalPath);
            string cavePrefabPath = CavePrefabFolder + "/Cave_" + prefabName + ".prefab";

            // Load original
            GameObject originalPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(originalPath);
            if (originalPrefab == null) continue;

            // Instantiate and unpack
            GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(originalPrefab);
            PrefabUtility.UnpackPrefabInstance(instance, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);

            // Swap ALL SpriteRenderers in the block hierarchy
            int swapped = SwapSpritesInHierarchyCount(instance);

            // Save as new cave prefab
            if (AssetDatabase.LoadAssetAtPath<GameObject>(cavePrefabPath) != null)
                AssetDatabase.DeleteAsset(cavePrefabPath);

            GameObject savedPrefab = PrefabUtility.SaveAsPrefabAsset(instance, cavePrefabPath);
            Object.DestroyImmediate(instance);

            Block block = savedPrefab.GetComponent<Block>();
            if (block != null)
            {
                caveBlocks.Add(block);
                Debug.Log("[SetupCave] Created cave block: " + cavePrefabPath +
                          " (" + swapped + " sprites swapped)");
            }
            else
            {
                Debug.LogWarning("[SetupCave] No Block component on: " + cavePrefabPath);
            }
        }

        AssetDatabase.Refresh();
        Debug.Log("[SetupCave] Created " + caveBlocks.Count + " cave block prefabs");
        return caveBlocks;
    }

    // =================================================================
    //  Step 3: Assign cave prefabs to Generation Settings Cave
    // =================================================================

    private static void AssignToSettings(List<Block> caveBlocks)
    {
        // Find Generation Settings Cave
        string[] guids = AssetDatabase.FindAssets("Generation Settings Cave");
        TerrainGenerationSettings caveSettings = null;
        string settingsPath = "";

        foreach (string guid in guids)
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            TerrainGenerationSettings s = AssetDatabase.LoadAssetAtPath<TerrainGenerationSettings>(path);
            if (s != null && path.ToLower().Contains("cave"))
            {
                caveSettings = s;
                settingsPath = path;
                break;
            }
        }

        if (caveSettings == null)
        {
            Debug.LogError("[SetupCave] Cannot find 'Generation Settings Cave' asset!");
            return;
        }

        SerializedObject so = new SerializedObject(caveSettings);

        // Separate start blocks and middle blocks
        List<Block> startBlocks = new List<Block>();
        List<Block> middleBlocks = new List<Block>();

        foreach (Block b in caveBlocks)
        {
            string name = b.gameObject.name.ToLower();
            if (name.Contains("start"))
                startBlocks.Add(b);
            else
                middleBlocks.Add(b);
        }

        // If no explicit start found, use first middle
        if (startBlocks.Count == 0 && middleBlocks.Count > 0)
            startBlocks.Add(middleBlocks[0]);

        // Assign StartBlocks
        SerializedProperty startProp = so.FindProperty("m_StartBlocks");
        if (startProp != null)
        {
            startProp.arraySize = startBlocks.Count;
            for (int i = 0; i < startBlocks.Count; i++)
                startProp.GetArrayElementAtIndex(i).objectReferenceValue = startBlocks[i];
        }

        // Assign MiddleBlocks
        SerializedProperty middleProp = so.FindProperty("m_MiddleBlocks");
        if (middleProp != null)
        {
            middleProp.arraySize = middleBlocks.Count;
            for (int i = 0; i < middleBlocks.Count; i++)
                middleProp.GetArrayElementAtIndex(i).objectReferenceValue = middleBlocks[i];
        }

        // Set cave background color (very dark blue)
        SerializedProperty bgColor = so.FindProperty("m_BackgroundColor");
        if (bgColor != null)
            bgColor.colorValue = new Color(0.02f, 0.02f, 0.08f, 1f);

        // Make sure sprites are shown
        SerializedProperty hideProp = so.FindProperty("m_HideBackgroundSprites");
        if (hideProp != null)
            hideProp.boolValue = false;

        so.ApplyModifiedProperties();
        EditorUtility.SetDirty(caveSettings);
        AssetDatabase.SaveAssets();

        Debug.Log("[SetupCave] Assigned to " + settingsPath + ": " +
                  startBlocks.Count + " start + " + middleBlocks.Count + " middle blocks");
    }

    // =================================================================
    //  Step 4: Configure cave scene
    // =================================================================

    private static void ConfigureCaveScene()
    {
        string guid = AssetDatabase.AssetPathToGUID(CaveScenePath);
        if (string.IsNullOrEmpty(guid))
        {
            Debug.LogError("[SetupCave] Level3_Cave.unity not found! " +
                           "Run 'Tools > Pirate Runner > Setup Level Scenes' first.");
            return;
        }

        Scene scene = EditorSceneManager.OpenScene(CaveScenePath, OpenSceneMode.Single);
        Debug.Log("[SetupCave] Opened: " + CaveScenePath);

        int disabledCount = 0;
        GameObject[] roots = scene.GetRootGameObjects();

        // --- Disable non-cave visual objects ---
        foreach (GameObject root in roots)
        {
            Transform[] allTransforms = root.GetComponentsInChildren<Transform>(true);
            foreach (Transform t in allTransforms)
            {
                GameObject go = t.gameObject;
                string nameLower = go.name.ToLower();

                // Force-disable by exact name
                bool forceDisable = false;
                foreach (string exact in ForceDisableNames)
                {
                    if (nameLower == exact)
                    {
                        forceDisable = true;
                        break;
                    }
                }

                if (forceDisable)
                {
                    SetInactive(go);
                    disabledCount++;
                    Debug.Log("[SetupCave] Force-disabled: " + go.name);
                    continue;
                }

                if (IsProtected(nameLower)) continue;

                // Pattern match
                foreach (string pattern in DisablePatterns)
                {
                    if (nameLower.Contains(pattern))
                    {
                        SetInactive(go);
                        disabledCount++;
                        Debug.Log("[SetupCave] Disabled: " + go.name + " ('" + pattern + "')");
                        break;
                    }
                }

                // Sprite-name check (water/ocean sprites)
                SpriteRenderer sr = go.GetComponent<SpriteRenderer>();
                if (sr != null && sr.sprite != null && go.activeSelf)
                {
                    string sn = sr.sprite.name.ToLower();
                    if (sn.Contains("water") || sn.Contains("wave") ||
                        sn.Contains("ocean") || sn.Contains("sea") || sn.Contains("blue"))
                    {
                        if (!IsProtected(nameLower))
                        {
                            SetInactive(go);
                            disabledCount++;
                            Debug.Log("[SetupCave] Disabled (sprite '" + sr.sprite.name + "'): " + go.name);
                        }
                    }
                }
            }
        }

        // --- Find TerrainGenerator and assign cave settings ---
        foreach (GameObject root in roots)
        {
            TerrainGenerator gen = root.GetComponentInChildren<TerrainGenerator>(true);
            if (gen != null)
            {
                string[] settingsGuids = AssetDatabase.FindAssets("Generation Settings Cave");
                foreach (string sg in settingsGuids)
                {
                    string sp = AssetDatabase.GUIDToAssetPath(sg);
                    TerrainGenerationSettings caveSett =
                        AssetDatabase.LoadAssetAtPath<TerrainGenerationSettings>(sp);
                    if (caveSett != null && sp.ToLower().Contains("cave"))
                    {
                        SerializedObject genSO = new SerializedObject(gen);
                        SerializedProperty settingsProp = genSO.FindProperty("m_Settings");
                        if (settingsProp != null)
                        {
                            settingsProp.objectReferenceValue = caveSett;
                            genSO.ApplyModifiedProperties();
                            EditorUtility.SetDirty(gen);
                            Debug.Log("[SetupCave] Assigned Generation Settings Cave to TerrainGenerator");
                        }
                        break;
                    }
                }
                break;
            }
        }

        // --- Remove any old CaveSpriteSwapper objects ---
        foreach (GameObject root in roots)
        {
            if (root.name == "CaveSpriteSwapper")
            {
                Object.DestroyImmediate(root);
                Debug.Log("[SetupCave] Removed old CaveSpriteSwapper GameObject");
            }
        }

        // --- Save scene ---
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);

        Debug.Log("[SetupCave] Scene configured! Disabled " + disabledCount + " objects.");
    }

    // =================================================================
    //  Sprite swap helpers
    // =================================================================

    /// <summary>Swap all SpriteRenderers in hierarchy. Returns true if any were swapped.</summary>
    private static bool SwapSpritesInHierarchy(GameObject root)
    {
        return SwapSpritesInHierarchyCount(root) > 0;
    }

    /// <summary>Swap all SpriteRenderers in hierarchy. Returns count of swapped sprites.</summary>
    private static int SwapSpritesInHierarchyCount(GameObject root)
    {
        int swapped = 0;
        SpriteRenderer[] renderers = root.GetComponentsInChildren<SpriteRenderer>(true);
        foreach (SpriteRenderer sr in renderers)
        {
            if (sr.sprite == null) continue;

            string origName = sr.sprite.name.ToLower().Replace(" ", "");
            Sprite caveSpr = FindCaveSprite(origName);

            if (caveSpr != null)
            {
                sr.sprite = caveSpr;
                sr.color = new Color(0.8f, 0.85f, 1f, 1f); // slight blue cave tint
                swapped++;
            }
            else if (s_CaveSprites.ContainsKey("bg32_1"))
            {
                // Fallback: generic cave bg tile for any unmatched sprite
                sr.sprite = s_CaveSprites["bg32_1"];
                sr.color = new Color(0.7f, 0.75f, 0.9f, 1f);
                swapped++;
            }
        }
        return swapped;
    }

    private static Sprite FindCaveSprite(string origName)
    {
        string cleanName = origName.Trim().Replace(" ", "").ToLower();

        // Try exact & prefix match against the mapping
        foreach (var kvp in SpriteMap)
        {
            string key = kvp.Key.Replace(" ", "").ToLower();
            if (cleanName == key || cleanName.StartsWith(key))
            {
                if (s_CaveSprites.ContainsKey(kvp.Value))
                    return s_CaveSprites[kvp.Value];
            }
        }

        // Keyword fallback
        if (cleanName.Contains("grass"))
        {
            if (cleanName.Contains("left"))  return GetSprite("tile_0");
            if (cleanName.Contains("right")) return GetSprite("tile_2");
            return GetSprite("tile_1");
        }
        if (cleanName.Contains("dirt"))
        {
            if (cleanName.Contains("left"))  return GetSprite("tile_8");
            if (cleanName.Contains("right")) return GetSprite("tile_9");
            if (cleanName.Contains("down"))  return GetSprite("tile_17");
            return GetSprite("tile_16");
        }
        if (cleanName.Contains("column")) return GetSprite("tile_10");
        if (cleanName.Contains("cave"))   return GetSprite("bg32_1");

        return null;
    }

    private static Sprite GetSprite(string key)
    {
        return s_CaveSprites.ContainsKey(key) ? s_CaveSprites[key] : null;
    }

    // =================================================================
    //  General helpers
    // =================================================================

    private static void EnsureFolder(string folderPath)
    {
        if (AssetDatabase.IsValidFolder(folderPath)) return;

        string parent = Path.GetDirectoryName(folderPath).Replace('\\', '/');
        string folderName = Path.GetFileName(folderPath);

        // Ensure parent exists too
        if (!AssetDatabase.IsValidFolder(parent))
        {
            string grandParent = Path.GetDirectoryName(parent).Replace('\\', '/');
            string parentName = Path.GetFileName(parent);
            if (!AssetDatabase.IsValidFolder(grandParent))
                AssetDatabase.CreateFolder(
                    Path.GetDirectoryName(grandParent).Replace('\\', '/'),
                    Path.GetFileName(grandParent));
            AssetDatabase.CreateFolder(grandParent, parentName);
        }

        AssetDatabase.CreateFolder(parent, folderName);
    }

    private static void SetInactive(GameObject go)
    {
        SerializedObject so = new SerializedObject(go);
        SerializedProperty activeProp = so.FindProperty("m_IsActive");
        if (activeProp != null)
        {
            activeProp.boolValue = false;
            so.ApplyModifiedProperties();
        }
        else
        {
            go.SetActive(false);
        }
        EditorUtility.SetDirty(go);
    }

    private static bool IsProtected(string nameLower)
    {
        foreach (string pattern in ProtectPatterns)
        {
            if (nameLower.Contains(pattern)) return true;
        }
        return false;
    }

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
            if (sprite != null) return sprite;
        }

        return null;
    }
}
