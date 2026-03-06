using UnityEngine;
using UnityEditor;

using RedRunner.TerrainGeneration;

/// <summary>
/// Verifies and fixes the "Generation Settings Cave" ScriptableObject
/// to ensure HideBackgroundSprites = true and BackgroundColor = black.
///
/// Run via:  Tools > Pirate Runner > Verify Cave Settings
/// </summary>
public class VerifyCaveSettings
{
    [MenuItem("Tools/Pirate Runner/Verify Cave Settings")]
    public static void Run()
    {
        string[] guids = AssetDatabase.FindAssets("Generation Settings Cave t:TerrainGenerationSettings");
        if (guids.Length == 0)
        {
            // Broader search
            guids = AssetDatabase.FindAssets("Generation Settings Cave");
        }

        bool found = false;
        foreach (string guid in guids)
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            TerrainGenerationSettings settings = AssetDatabase.LoadAssetAtPath<TerrainGenerationSettings>(path);
            if (settings == null) continue;
            if (!path.ToLower().Contains("cave")) continue;

            found = true;
            SerializedObject so = new SerializedObject(settings);

            // Check and fix BackgroundColor
            SerializedProperty bgColor = so.FindProperty("m_BackgroundColor");
            if (bgColor != null)
            {
                Color current = bgColor.colorValue;
                Debug.Log("[VerifyCave] BackgroundColor = " + current);
                Color target = new Color(0.02f, 0.02f, 0.08f, 1f);
                if (Mathf.Abs(current.r - target.r) > 0.01f ||
                    Mathf.Abs(current.g - target.g) > 0.01f ||
                    Mathf.Abs(current.b - target.b) > 0.01f)
                {
                    bgColor.colorValue = target;
                    Debug.Log("[VerifyCave] FIXED BackgroundColor -> dark blue (0.02, 0.02, 0.08)");
                }
                else
                {
                    Debug.Log("[VerifyCave] BackgroundColor OK");
                }
            }

            // Check and fix HideBackgroundSprites (should be false — we now show cave sprites)
            SerializedProperty hideProp = so.FindProperty("m_HideBackgroundSprites");
            if (hideProp != null)
            {
                Debug.Log("[VerifyCave] HideBackgroundSprites = " + hideProp.boolValue);
                if (hideProp.boolValue)
                {
                    hideProp.boolValue = false;
                    Debug.Log("[VerifyCave] FIXED HideBackgroundSprites -> false");
                }
                else
                {
                    Debug.Log("[VerifyCave] HideBackgroundSprites OK");
                }
            }

            // Check BackgroundTint
            SerializedProperty tintProp = so.FindProperty("m_BackgroundTint");
            if (tintProp != null)
            {
                Debug.Log("[VerifyCave] BackgroundTint = " + tintProp.colorValue);
            }

            so.ApplyModifiedProperties();
            EditorUtility.SetDirty(settings);
            AssetDatabase.SaveAssets();
            Debug.Log("[VerifyCave] Saved: " + path);
        }

        if (!found)
        {
            Debug.LogError("[VerifyCave] Could not find 'Generation Settings Cave' asset!");
            EditorUtility.DisplayDialog("Error", "Could not find 'Generation Settings Cave' ScriptableObject.", "OK");
            return;
        }

        EditorUtility.DisplayDialog("Verify Cave Settings",
            "Cave settings verified and fixed if needed.\nCheck Console for details.", "OK");
    }
}
