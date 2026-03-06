using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using System.Collections.Generic;

/// <summary>
/// Editor tool that places decorative Village Props prefabs as static obstacles
/// in Level1_Beach.unity and Level2_Forest.unity.
///
/// – Props are instantiated as prefab instances with BoxCollider2D
/// – Placed at regular intervals (200-400 units) along the X axis at ground level
/// – Beach uses barrel, crate, and fence prefabs
/// – Forest uses bush, tree, and barrel prefabs
///
/// Run via:  Tools > Pirate Runner > Setup Props
/// </summary>
public class SetupProps
{
    private const string PrefabRoot =
        "Assets/Cainos/Pixel Art Platformer - Village Props/Prefab/";

    // ── Beach prefabs ──────────────────────────────────────────────
    private static readonly string[] BeachPrefabs = new string[]
    {
        PrefabRoot + "PF Village Props - Barrel.prefab",
        PrefabRoot + "PF Village Props - Crate Large.prefab",
        PrefabRoot + "PF Village Props - Crate Small.prefab",
        PrefabRoot + "PF Village Props - Fence A.prefab",
        PrefabRoot + "PF Village Props - Fence B.prefab",
    };

    // ── Forest prefabs ─────────────────────────────────────────────
    private static readonly string[] ForestPrefabs = new string[]
    {
        PrefabRoot + "PF Village Props - Bush 01.prefab",
        PrefabRoot + "PF Village Props - Bush 02.prefab",
        PrefabRoot + "PF Village Props - Bush 03.prefab",
        PrefabRoot + "PF Village Props - Tree 01.prefab",
        PrefabRoot + "PF Village Props - Tree 02.prefab",
        PrefabRoot + "PF Village Props - Barrel.prefab",
    };

    // ── Placement settings ─────────────────────────────────────────
    private const float MinSpacing = 200f;
    private const float MaxSpacing = 400f;
    private const float StartX     = 50f;      // first prop position
    private const float EndX       = 3000f;    // last possible position
    private const float GroundY    = 2.0f;     // on top of platforms (platforms ~1-2 units thick)
    private const string ParentName = "Props"; // parent GameObject name

    // ================================================================

    [MenuItem("Tools/Pirate Runner/Setup Props")]
    public static void Run()
    {
        if (!EditorUtility.DisplayDialog("Setup Props",
            "This will place Village Props prefabs as static obstacles\n" +
            "in Level1_Beach and Level2_Forest.\n\n" +
            "Existing 'Props' root objects will be replaced.\n\n" +
            "Continue?",
            "Yes", "Cancel"))
        {
            return;
        }

        EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo();

        // --- Load prefab assets ---
        GameObject[] beachObjs  = LoadPrefabs(BeachPrefabs,  "Beach");
        GameObject[] forestObjs = LoadPrefabs(ForestPrefabs, "Forest");

        if (beachObjs.Length == 0 || forestObjs.Length == 0)
        {
            EditorUtility.DisplayDialog("Error",
                "Some prefabs could not be loaded. Check the Console for details.",
                "OK");
            return;
        }

        // --- Place props in each scene ---
        int beachCount  = PlacePropsInScene("Assets/Scenes/Level1_Beach.unity",  beachObjs);
        int forestCount = PlacePropsInScene("Assets/Scenes/Level2_Forest.unity", forestObjs);

        EditorUtility.DisplayDialog("Setup Props – Done!",
            "Props placed successfully!\n\n" +
            "Level1_Beach:  " + beachCount  + " props\n" +
            "Level2_Forest: " + forestCount + " props",
            "OK");
    }

    // ================================================================
    //  Load prefab assets from disk
    // ================================================================
    private static GameObject[] LoadPrefabs(string[] paths, string label)
    {
        List<GameObject> list = new List<GameObject>();

        foreach (string path in paths)
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (prefab == null)
            {
                Debug.LogError("[SetupProps] Could not load prefab: " + path);
            }
            else
            {
                list.Add(prefab);
                Debug.Log("[SetupProps] Loaded " + label + " prefab: " + prefab.name);
            }
        }

        return list.ToArray();
    }

    // ================================================================
    //  Open a scene, remove old Props parent, place new props, save
    // ================================================================
    private static int PlacePropsInScene(string scenePath, GameObject[] prefabs)
    {
        Debug.Log("[SetupProps] Opening " + scenePath);
        Scene scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);

        // Remove any existing "Props" root so the tool is idempotent
        foreach (GameObject root in scene.GetRootGameObjects())
        {
            if (root.name == ParentName)
            {
                Debug.Log("[SetupProps] Removing existing Props container");
                Object.DestroyImmediate(root);
            }
        }

        // Create a fresh parent
        GameObject parent = new GameObject(ParentName);
        parent.isStatic = true;
        SceneManager.MoveGameObjectToScene(parent, scene);

        // Deterministic pseudo-random based on scene name
        int seed = scenePath.GetHashCode();
        System.Random rng = new System.Random(seed);

        int count = 0;
        float x = StartX;

        while (x <= EndX)
        {
            // Pick a random prefab from the list
            GameObject prefab = prefabs[rng.Next(prefabs.Length)];

            // Instantiate as a proper prefab link
            GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            instance.transform.SetParent(parent.transform);
            instance.transform.position = new Vector3(x, GroundY, 0f);
            instance.isStatic = true;
            instance.name = prefab.name + "_" + count;

            // Ensure a BoxCollider2D is present for collision
            EnsureBoxCollider2D(instance);

            EditorUtility.SetDirty(instance);
            count++;

            // Advance X by a random spacing in [MinSpacing, MaxSpacing]
            float spacing = MinSpacing + (float)(rng.NextDouble() * (MaxSpacing - MinSpacing));
            x += spacing;
        }

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log("[SetupProps] Saved " + scenePath + " with " + count + " props");

        return count;
    }

    // ================================================================
    //  Add a BoxCollider2D if the prefab instance doesn't already have one
    // ================================================================
    private static void EnsureBoxCollider2D(GameObject go)
    {
        // Check root and all children
        BoxCollider2D existing = go.GetComponentInChildren<BoxCollider2D>();
        if (existing != null)
        {
            Debug.Log("[SetupProps]   " + go.name + " already has BoxCollider2D");
            return;
        }

        // Try to size the collider from the SpriteRenderer bounds
        SpriteRenderer sr = go.GetComponentInChildren<SpriteRenderer>();
        BoxCollider2D col = go.AddComponent<BoxCollider2D>();

        if (sr != null)
        {
            Bounds b = sr.bounds;
            col.offset = (Vector2)(b.center - go.transform.position);
            col.size   = (Vector2)b.size;
        }
        else
        {
            // Sensible default
            col.size = new Vector2(1f, 1f);
        }

        Debug.Log("[SetupProps]   Added BoxCollider2D to " + go.name);
    }
}
