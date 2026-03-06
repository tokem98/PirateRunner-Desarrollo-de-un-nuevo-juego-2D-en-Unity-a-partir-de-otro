using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;

using RedRunner;

/// <summary>
/// Editor tool that replaces the background music in all level scenes
/// with "piratas del caribe.mp3" and ensures it loops continuously.
///
/// It finds the AudioManager component in each scene, sets its m_MusicClip
/// to the new audio clip, and enables looping on the music AudioSource.
///
/// Run via:  Tools > Pirate Runner > Setup Music
/// </summary>
public class SetupMusic
{
    private const string MusicClipPath = "Assets/Sounds/piratas del caribe.mp3";

    private static readonly string[] ScenePaths = new string[]
    {
        "Assets/Scenes/Level1_Beach.unity",
        "Assets/Scenes/Level2_Forest.unity",
        "Assets/Scenes/Level3_Cave.unity",
    };

    [MenuItem("Tools/Pirate Runner/Setup Music")]
    public static void Run()
    {
        if (!EditorUtility.DisplayDialog("Setup Music",
            "This will replace the background music in all level scenes\n" +
            "with 'piratas del caribe.mp3' and enable looping.\n\n" +
            "Continue?",
            "Yes", "Cancel"))
        {
            return;
        }

        EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo();

        // Load the music clip
        AudioClip newClip = AssetDatabase.LoadAssetAtPath<AudioClip>(MusicClipPath);
        if (newClip == null)
        {
            Debug.LogError("[SetupMusic] Could not load audio clip at: " + MusicClipPath);
            EditorUtility.DisplayDialog("Error",
                "Audio clip not found at:\n" + MusicClipPath +
                "\n\nMake sure the file exists and Unity has imported it.",
                "OK");
            return;
        }

        Debug.Log("[SetupMusic] Loaded audio clip: " + newClip.name +
                  " (" + newClip.length.ToString("F1") + "s)");

        int scenesConfigured = 0;

        foreach (string scenePath in ScenePaths)
        {
            if (ConfigureScene(scenePath, newClip))
                scenesConfigured++;
        }

        EditorUtility.DisplayDialog("Setup Music – Done!",
            "Background music replaced in " + scenesConfigured + " scene(s)\n" +
            "with: " + newClip.name + "\n\n" +
            "Music will loop continuously during gameplay.",
            "OK");
    }

    private static bool ConfigureScene(string scenePath, AudioClip clip)
    {
        Debug.Log("[SetupMusic] Opening " + scenePath);
        Scene scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);

        int configured = 0;
        GameObject[] roots = scene.GetRootGameObjects();

        foreach (GameObject root in roots)
        {
            // Find all AudioManager components (should be exactly one)
            AudioManager[] managers = root.GetComponentsInChildren<AudioManager>(true);
            foreach (AudioManager am in managers)
            {
                SerializedObject so = new SerializedObject(am);

                // Set the music clip
                SerializedProperty clipProp = so.FindProperty("m_MusicClip");
                if (clipProp != null)
                {
                    clipProp.objectReferenceValue = clip;
                    Debug.Log("[SetupMusic]   Set m_MusicClip = " + clip.name +
                              " on " + am.gameObject.name);
                }
                else
                {
                    Debug.LogWarning("[SetupMusic]   m_MusicClip property not found on " +
                                     am.gameObject.name);
                }

                // Find the music AudioSource and enable looping
                SerializedProperty srcProp = so.FindProperty("m_MusicAudioSource");
                if (srcProp != null && srcProp.objectReferenceValue != null)
                {
                    AudioSource musicSrc = srcProp.objectReferenceValue as AudioSource;
                    if (musicSrc != null)
                    {
                        SerializedObject srcSO = new SerializedObject(musicSrc);
                        SerializedProperty loopProp = srcSO.FindProperty("m_PlayOnAwake");
                        // We just need to set loop — use the direct approach
                        srcSO.ApplyModifiedProperties();

                        musicSrc.loop = true;
                        musicSrc.clip = clip;
                        EditorUtility.SetDirty(musicSrc);
                        Debug.Log("[SetupMusic]   Enabled loop on AudioSource: " +
                                  musicSrc.gameObject.name);
                    }
                }

                so.ApplyModifiedProperties();
                EditorUtility.SetDirty(am);
                configured++;
            }
        }

        if (configured == 0)
        {
            Debug.LogWarning("[SetupMusic]   No AudioManager found in " + scenePath);
            EditorSceneManager.SaveScene(scene);
            return false;
        }

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log("[SetupMusic]   Saved " + scenePath + " (" + configured +
                  " AudioManager(s) configured)");
        return true;
    }
}
