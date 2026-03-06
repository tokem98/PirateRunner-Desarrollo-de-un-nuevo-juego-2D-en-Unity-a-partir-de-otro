#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public class ReplaceTreeSprites : EditorWindow
{
    private const string TARGET_SCENE = "Level1_Beach";
    private const string SPRITE_PATH  = "Assets/Cave Platformer Tileset/Individual PNG files/Tileset/trees-trunk-dark-28.png";

    [MenuItem("Tools/Replace Tree Sprites (Level1_Beach only)")]
    public static void ReplaceSprites()
    {
        // ── 1. Check we are in the right scene ──────────────────────────
        Scene active = SceneManager.GetActiveScene();
        if (active.name != TARGET_SCENE)
        {
            EditorUtility.DisplayDialog(
                "Wrong Scene",
                $"This tool only works in '{TARGET_SCENE}'.\nCurrent scene: '{active.name}'",
                "OK");
            return;
        }

        // ── 2. Load the replacement sprite ──────────────────────────────
        Sprite newSprite = AssetDatabase.LoadAssetAtPath<Sprite>(SPRITE_PATH);
        if (newSprite == null)
        {
            // Ensure texture is imported as Sprite and retry
            TextureImporter importer = AssetImporter.GetAtPath(SPRITE_PATH) as TextureImporter;
            if (importer != null && importer.textureType != TextureImporterType.Sprite)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.SaveAndReimport();
                newSprite = AssetDatabase.LoadAssetAtPath<Sprite>(SPRITE_PATH);
            }
        }
        if (newSprite == null)
        {
            EditorUtility.DisplayDialog(
                "Sprite Not Found",
                $"Could not find sprite at:\n{SPRITE_PATH}\n\nCheck that the path is correct.",
                "OK");
            return;
        }

        // ── 3. Find every GameObject named "Tree" (including inactive) ──
        GameObject[] allObjects = Resources.FindObjectsOfTypeAll<GameObject>();
        int replaced = 0;

        foreach (GameObject go in allObjects)
        {
            // Only scene objects (skip prefab assets on disk)
            if (string.IsNullOrEmpty(go.scene.name)) continue;
            if (go.scene.name != TARGET_SCENE) continue;
            if (go.name != "Tree") continue;

            // Replace sprite on the object itself and all its children
            SpriteRenderer[] renderers = go.GetComponentsInChildren<SpriteRenderer>(true);
            foreach (SpriteRenderer sr in renderers)
            {
                Undo.RecordObject(sr, "Replace Tree Sprite");
                sr.sprite = newSprite;
                EditorUtility.SetDirty(sr);
                replaced++;
            }
        }

        // ── 4. Save the scene ───────────────────────────────────────────
        EditorSceneManager.MarkSceneDirty(active);
        EditorSceneManager.SaveScene(active);

        Debug.Log($"[ReplaceTreeSprites] Done — replaced {replaced} SpriteRenderer(s) in '{TARGET_SCENE}'.");
        EditorUtility.DisplayDialog(
            "Done!",
            $"Replaced {replaced} SpriteRenderer(s) in '{TARGET_SCENE}'.\nCtrl+Z to undo.",
            "OK");
    }
}
#endif
