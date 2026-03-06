using UnityEngine;
using UnityEditor;
using System.Collections.Generic;
using System.IO;

using RedRunner.TerrainGeneration;

/// <summary>
/// One-time editor utility to configure Background Colors, Tints, Sprites,
/// and HideBackgroundSprites on the TerrainGenerationSettings ScriptableObjects.
///
/// Run via:  Tools > Pirate Runner > Setup Background Themes
/// </summary>
public class SetupBackgroundThemes : EditorWindow
{

    [MenuItem("Tools/Pirate Runner/Setup Background Themes")]
    public static void Apply()
    {
        Debug.Log("=== [SetupBG] Starting Setup Background Themes ===");

        // ================================================================
        //  Beach sprites — layer 10/2.png (far), 3.png (mid), 4.png (near)
        //  The FIRST sprite in each array is used by BackgroundImageDisplay.
        // ================================================================
        string oceanRoot = "Assets/2D-Ocean theme Parallax Background/Backgrounds";

        Sprite[] beachFar  = LoadSpriteAtPath(oceanRoot + "/layer 10/2.png");
        Sprite[] beachMiddle = LoadSpriteAtPath(oceanRoot + "/layer 10/3.png");
        Sprite[] beachNear = LoadSpriteAtPath(oceanRoot + "/layer 10/4.png");

        Debug.Log("[SetupBG] Beach sprites: Far=" + beachFar.Length +
                  " Mid=" + beachMiddle.Length + " Near=" + beachNear.Length);

        // ================================================================
        //  Forest sprites — 01_Sky (far), 03_Forest (mid), 09_Bushes (near)
        // ================================================================
        string forestRoot = "Assets/FREE Parallax Forest Background HQ/Parallax Forest Background";

        Sprite[] forestFar    = LoadSpriteAtPath(forestRoot + "/01_Sky.png");
        Sprite[] forestMiddle = LoadSpriteAtPath(forestRoot + "/03_Forest.png");
        Sprite[] forestNear   = LoadSpriteAtPath(forestRoot + "/09_Bushes.png");

        Debug.Log("[SetupBG] Forest sprites: Far=" + forestFar.Length +
                  " Mid=" + forestMiddle.Length + " Near=" + forestNear.Length);

        // ================================================================
        //  Cave sprites — parallax_bg_cave_blueish tiles 01-03
        // ================================================================
        string caveRoot = "Assets/Cave Platformer Tileset/Individual PNG files/Tileset/parallax_bg_cave_blueish";

        Sprite[] caveFar    = LoadSpriteAtPath(caveRoot + "/parallax_bg_cave_blueish_tiles_01.png");
        Sprite[] caveMiddle = LoadSpriteAtPath(caveRoot + "/parallax_bg_cave_blueish_tiles_02.png");
        Sprite[] caveNear   = LoadSpriteAtPath(caveRoot + "/parallax_bg_cave_blueish_tiles_03.png");

        Debug.Log("[SetupBG] Cave sprites: Far=" + caveFar.Length +
                  " Mid=" + caveMiddle.Length + " Near=" + caveNear.Length);

        // ================================================================
        //  Apply to ScriptableObjects
        // ================================================================

        // Beach
        SetThemeFull("Gaeneration Settings Beach",
            new Color(0.53f, 0.81f, 0.92f, 1f), Color.white, false,
            beachFar, beachMiddle, beachNear);

        SetThemeFull("Generation Settings",
            new Color(0.53f, 0.81f, 0.92f, 1f), Color.white, false,
            beachFar, beachMiddle, beachNear);

        // Forest
        SetThemeFull("Generation Sesttings Forest",
            new Color(0.10f, 0.22f, 0.08f, 1f),
            new Color(0.60f, 0.80f, 0.55f, 1f), false,
            forestFar, forestMiddle, forestNear);

        // Cave — dark blue background with cave parallax sprites
        SetThemeFull("Generation Settings Cave",
            new Color(0.02f, 0.02f, 0.08f, 1f),
            new Color(0.40f, 0.45f, 0.65f, 1f), false,
            caveFar, caveMiddle, caveNear);

        AssetDatabase.SaveAssets();

        int totalSprites = beachFar.Length + beachMiddle.Length + beachNear.Length +
                           forestFar.Length + forestMiddle.Length + forestNear.Length +
                           caveFar.Length + caveMiddle.Length + caveNear.Length;

        string msg =
            "Background themes configured!\n\n" +
            "Total sprites loaded: " + totalSprites + "\n\n" +
            "Beach: Far=" + beachFar.Length + " Mid=" + beachMiddle.Length + " Near=" + beachNear.Length + "\n" +
            "Forest: Far=" + forestFar.Length + " Mid=" + forestMiddle.Length + " Near=" + forestNear.Length + "\n" +
            "Cave: Far=" + caveFar.Length + " Mid=" + caveMiddle.Length + " Near=" + caveNear.Length + "\n\n" +
            "Check Console for details.";

        Debug.Log("=== [SetupBG] Done! Total sprites: " + totalSprites + " ===");
        EditorUtility.DisplayDialog("Setup Complete", msg, "OK");
    }

    // ------------------------------------------------------------------
    //  Sprite loading helpers
    // ------------------------------------------------------------------

    /// <summary>
    /// Load a single sprite from a specific asset path.
    /// Tries multiple approaches: direct load, sub-asset search, reimport.
    /// Returns a single-element array (or empty if failed).
    /// </summary>
    private static Sprite[] LoadSpriteAtPath(string path)
    {
        Debug.Log("[SetupBG] Trying to load: " + path);

        // Check if file exists on disk first
        string fullPath = Path.Combine(Application.dataPath, "..", path).Replace('\\', '/');
        if (!File.Exists(fullPath))
        {
            // Also try swapping separators
            string altPath = path.Replace('/', '\\');
            string altFull = Path.GetFullPath(Path.Combine(Application.dataPath, "..", altPath));
            if (!File.Exists(altFull))
            {
                Debug.LogWarning("[SetupBG]   FILE NOT FOUND on disk: " + path);
                Debug.LogWarning("[SetupBG]   Checked: " + fullPath);
                Debug.LogWarning("[SetupBG]   Checked: " + altFull);
                return new Sprite[0];
            }
        }
        Debug.Log("[SetupBG]   File exists on disk: OK");

        // Ensure texture is imported as Sprite BEFORE trying to load
        EnsureSpriteImport(path);

        // Approach 1: Direct load
        Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
        if (sprite != null)
        {
            Debug.Log("[SetupBG]   SUCCESS (direct): " + sprite.name);
            return new Sprite[] { sprite };
        }
        Debug.Log("[SetupBG]   Direct load returned null, trying sub-assets...");

        // Approach 2: Load all sub-assets and find the Sprite
        Object[] allAssets = AssetDatabase.LoadAllAssetsAtPath(path);
        Debug.Log("[SetupBG]   LoadAllAssetsAtPath returned " + allAssets.Length + " objects");
        foreach (Object asset in allAssets)
        {
            Debug.Log("[SetupBG]     Sub-asset: " + asset.GetType().Name + " -> " + asset.name);
            if (asset is Sprite s)
            {
                Debug.Log("[SetupBG]   SUCCESS (sub-asset): " + s.name);
                return new Sprite[] { s };
            }
        }

        // Approach 3: Load as Texture2D and create a Sprite reference
        Texture2D tex = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        if (tex != null)
        {
            Debug.Log("[SetupBG]   Found Texture2D: " + tex.name + " (" + tex.width + "x" + tex.height + ")");
            // Force reimport as Sprite
            EnsureSpriteImport(path);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);

            // Try again after forced reimport
            sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (sprite != null)
            {
                Debug.Log("[SetupBG]   SUCCESS (after reimport): " + sprite.name);
                return new Sprite[] { sprite };
            }

            // Last resort: check sub-assets again
            allAssets = AssetDatabase.LoadAllAssetsAtPath(path);
            foreach (Object asset in allAssets)
            {
                if (asset is Sprite s2)
                {
                    Debug.Log("[SetupBG]   SUCCESS (sub-asset after reimport): " + s2.name);
                    return new Sprite[] { s2 };
                }
            }

            Debug.LogError("[SetupBG]   FAILED: Texture exists but cannot get Sprite: " + path);
        }
        else
        {
            Debug.LogError("[SetupBG]   FAILED: Cannot load even as Texture2D: " + path);
        }

        return new Sprite[0];
    }

    /// <summary>
    /// Load all sprites matching a filename filter from a folder path.
    /// </summary>
    private static Sprite[] LoadAllSpritesFromFolder(string folderPath, string fileNameFilter)
    {
        Debug.Log("[SetupBG] Loading from folder: " + folderPath + " filter=" + fileNameFilter);

        List<Sprite> result = new List<Sprite>();

        // Check folder exists
        string fullFolder = Path.GetFullPath(Path.Combine(Application.dataPath, "..", folderPath));
        if (!Directory.Exists(fullFolder))
        {
            Debug.LogWarning("[SetupBG]   FOLDER NOT FOUND: " + fullFolder);
            return result.ToArray();
        }

        // Find all .png files in the folder
        string[] pngFiles = Directory.GetFiles(fullFolder, "*.png", SearchOption.TopDirectoryOnly);
        Debug.Log("[SetupBG]   Found " + pngFiles.Length + " .png files in " + folderPath);

        foreach (string diskPath in pngFiles)
        {
            string fileName = Path.GetFileNameWithoutExtension(diskPath).ToLower();

            // Apply filter if specified
            if (!string.IsNullOrEmpty(fileNameFilter) && !fileName.Contains(fileNameFilter.ToLower()))
                continue;

            // Convert disk path to Unity asset path
            string assetPath = diskPath.Replace('\\', '/');
            int assetsIndex = assetPath.IndexOf("Assets/");
            if (assetsIndex < 0)
            {
                Debug.LogWarning("[SetupBG]   Cannot resolve asset path for: " + diskPath);
                continue;
            }
            assetPath = assetPath.Substring(assetsIndex);

            Sprite[] loaded = LoadSpriteAtPath(assetPath);
            result.AddRange(loaded);
        }

        Debug.Log("[SetupBG]   Total loaded from " + folderPath + ": " + result.Count);
        return result.ToArray();
    }

    /// <summary>
    /// Ensure a texture is imported as Sprite type.
    /// </summary>
    private static void EnsureSpriteImport(string assetPath)
    {
        TextureImporter importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
        if (importer == null) return;

        if (importer.textureType != TextureImporterType.Sprite)
        {
            Debug.Log("[SetupBG]   Reimporting as Sprite: " + assetPath);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.SaveAndReimport();
        }
    }

    // ------------------------------------------------------------------
    //  ScriptableObject configuration
    // ------------------------------------------------------------------

    private static void SetThemeFull(string assetName, Color bgColor, Color tint,
                                      bool hideSprites,
                                      Sprite[] farSprites, Sprite[] middleSprites, Sprite[] nearSprites)
    {
        // Try exact type search first
        string[] guids = AssetDatabase.FindAssets(assetName + " t:TerrainGenerationSettings");
        if (guids.Length == 0)
        {
            // Fallback: search by name only
            guids = AssetDatabase.FindAssets(assetName);
        }

        bool anyFound = false;

        foreach (string guid in guids)
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            TerrainGenerationSettings settings = AssetDatabase.LoadAssetAtPath<TerrainGenerationSettings>(path);
            if (settings == null)
                continue;

            anyFound = true;
            SerializedObject so = new SerializedObject(settings);

            SetColorProp(so, "m_BackgroundColor", bgColor);
            SetColorProp(so, "m_BackgroundTint", tint);

            SerializedProperty hideProp = so.FindProperty("m_HideBackgroundSprites");
            if (hideProp != null) hideProp.boolValue = hideSprites;

            SetSpriteArrayProp(so, "m_FarSprites", farSprites);
            SetSpriteArrayProp(so, "m_MiddleSprites", middleSprites);
            SetSpriteArrayProp(so, "m_NearSprites", nearSprites);

            so.ApplyModifiedProperties();
            EditorUtility.SetDirty(settings);

            Debug.Log("[SetupBG] Configured: " + path +
                      " BG=" + bgColor + " Tint=" + tint + " Hide=" + hideSprites +
                      " Far=" + farSprites.Length + " Mid=" + middleSprites.Length +
                      " Near=" + nearSprites.Length);
        }

        if (!anyFound)
            Debug.LogWarning("[SetupBG] Could not find asset: " + assetName);
    }

    private static void SetColorProp(SerializedObject so, string propName, Color color)
    {
        SerializedProperty prop = so.FindProperty(propName);
        if (prop != null) prop.colorValue = color;
    }

    private static void SetSpriteArrayProp(SerializedObject so, string propName, Sprite[] sprites)
    {
        SerializedProperty prop = so.FindProperty(propName);
        if (prop == null)
        {
            Debug.LogWarning("[SetupBG] Property not found: " + propName);
            return;
        }

        prop.arraySize = sprites.Length;
        for (int i = 0; i < sprites.Length; i++)
        {
            SerializedProperty element = prop.GetArrayElementAtIndex(i);
            element.objectReferenceValue = sprites[i];
        }
    }

}

// Helper extension to combine Sprite arrays
public static class SpriteArrayExtensions
{
    public static Sprite[] CombineWith(this Sprite[] a, Sprite[] b)
    {
        Sprite[] result = new Sprite[a.Length + b.Length];
        a.CopyTo(result, 0);
        b.CopyTo(result, a.Length);
        return result;
    }
}
