using System.Collections;
using System.Collections.Generic;
using UnityEngine;

using RedRunner.Characters;

namespace RedRunner.TerrainGeneration
{

    /// <summary>
    /// Controls per-zone background themes by toggling the actual visible
    /// background elements: Particle Systems (clouds, sky waves, mint effects),
    /// SpriteRenderers (ocean/water), and camera background colors.
    ///
    /// The visible background in this project is NOT from Background Block prefabs.
    /// It comes from scene-hierarchy Particle Systems named:
    ///   Cloud 1/2/3 Particle System, Cloud 1/2 Far Particle System,
    ///   Mint/Mint 2 Particle System, Sky Waves Particle System
    /// and from SpriteRenderers showing ocean/water sprites.
    ///
    /// Zone behavior:
    ///   Beach  (X &lt; ForestStartX) : all particles ON,  water ON,  bright blue sky
    ///   Forest (X &lt; CaveStartX)   : clouds OFF, mint/sky waves OFF, water OFF, dark green sky
    ///   Cave   (X >= CaveStartX)  : everything OFF, black sky
    /// </summary>
    public class BackgroundThemeManager : MonoBehaviour
    {

        private static BackgroundThemeManager m_Singleton;
        public static BackgroundThemeManager Singleton { get { return m_Singleton; } }

        [Header("Zone Settings (assign your ScriptableObjects)")]
        [SerializeField] private TerrainGenerationSettings m_BeachSettings;
        [SerializeField] private TerrainGenerationSettings m_ForestSettings;
        [SerializeField] private TerrainGenerationSettings m_CaveSettings;

        [Header("Zone Distances")]
        [SerializeField] private float m_ForestStartX = 200f;
        [SerializeField] private float m_CaveStartX = 400f;

        [Header("Transition")]
        [SerializeField] private float m_TransitionSpeed = 1.5f;

        [Header("Debug")]
        [SerializeField] private bool m_DebugMode = true;

        // ---- Cached scene references ----
        private Camera[] m_AllCameras;
        private Transform m_PlayerTransform;

        // Particle systems that form the visible background
        private List<GameObject> m_CloudParticles = new List<GameObject>();    // Cloud 1/2/3, Cloud 1/2 Far
        private List<GameObject> m_EffectParticles = new List<GameObject>();   // Mint, Mint 2, Sky Waves
        private List<GameObject> m_AllBgParticles = new List<GameObject>();    // union of both

        // SpriteRenderers that show ocean/water/sea
        private List<SpriteRenderer> m_WaterRenderers = new List<SpriteRenderer>();

        // Background image display (tiled parallax sprites)
        private BackgroundImageDisplay m_BgDisplay;

        // ---- Runtime state ----
        private int m_CurrentZone = -1;
        private Color m_TargetBgColor;
        private float m_DebugLogTimer = 0f;

        // ---------------------------------------------------------------
        //  Lifecycle
        // ---------------------------------------------------------------

        void Awake()
        {
            if (m_Singleton != null) { Destroy(gameObject); return; }
            m_Singleton = this;
            GameManager.OnReset += OnReset;
        }

        void Start()
        {
            m_AllCameras = FindObjectsByType<Camera>(FindObjectsSortMode.None);
            if (m_DebugMode)
            {
                Debug.Log("[BTM] Found " + m_AllCameras.Length + " cameras");
                for (int i = 0; i < m_AllCameras.Length; i++)
                    Debug.Log("  [BTM] " + m_AllCameras[i].name + " depth=" + m_AllCameras[i].depth +
                              " clearFlags=" + m_AllCameras[i].clearFlags);
            }

            FindPlayer();
            FindBackgroundObjects();
            EnsureBackgroundDisplay();

            // Compute initial zone from player position and zone thresholds
            float startX = (m_PlayerTransform != null) ? m_PlayerTransform.position.x : 0f;
            int initialZone = GetZone(startX);
            Debug.Log("[BTM] Initial zone: " + ZoneName(initialZone) +
                      " (playerX=" + startX.ToString("F1") +
                      " ForestStartX=" + m_ForestStartX +
                      " CaveStartX=" + m_CaveStartX + ")");
            ApplyZone(initialZone, true);
        }

        void OnDestroy()
        {
            GameManager.OnReset -= OnReset;
            if (m_Singleton == this) m_Singleton = null;
        }

        void Update()
        {
            if (m_PlayerTransform == null)
            {
                FindPlayer();
                if (m_PlayerTransform == null) return;
            }

            float playerX = m_PlayerTransform.position.x;
            int zone = GetZone(playerX);

            if (m_DebugMode)
            {
                m_DebugLogTimer -= Time.deltaTime;
                if (m_DebugLogTimer <= 0f)
                {
                    m_DebugLogTimer = 2f;
                    Debug.Log("[BTM] playerX=" + playerX.ToString("F1") +
                              " zone=" + zone + "(" + ZoneName(zone) + ")" +
                              " targetBG=" + m_TargetBgColor);
                }
            }

            if (zone != m_CurrentZone)
                ApplyZone(zone, false);

            // Smooth camera color transition
            LerpAllCameraColors();
        }

        // ---------------------------------------------------------------
        //  Find background objects in the scene hierarchy
        // ---------------------------------------------------------------

        private void FindBackgroundObjects()
        {
            m_CloudParticles.Clear();
            m_EffectParticles.Clear();
            m_AllBgParticles.Clear();
            m_WaterRenderers.Clear();

            // Search the ENTIRE scene for GameObjects by name pattern.
            // We search all objects including inactive ones.
            GameObject[] allObjects = Resources.FindObjectsOfTypeAll<GameObject>();

            foreach (GameObject go in allObjects)
            {
                // Skip assets (prefabs on disk) — only process scene objects
                if (go.scene.name == null || go.scene.rootCount == 0)
                    continue;

                string nameLower = go.name.ToLower();

                // Cloud particle systems
                if (nameLower.Contains("cloud") && nameLower.Contains("particle"))
                {
                    m_CloudParticles.Add(go);
                    m_AllBgParticles.Add(go);
                    if (m_DebugMode) Debug.Log("[BTM] Found cloud particle: " + go.name);
                }
                // Mint particle systems
                else if (nameLower.Contains("mint") && nameLower.Contains("particle"))
                {
                    m_EffectParticles.Add(go);
                    m_AllBgParticles.Add(go);
                    if (m_DebugMode) Debug.Log("[BTM] Found mint particle: " + go.name);
                }
                // Sky Waves particle system
                else if (nameLower.Contains("sky") && nameLower.Contains("wave"))
                {
                    m_EffectParticles.Add(go);
                    m_AllBgParticles.Add(go);
                    if (m_DebugMode) Debug.Log("[BTM] Found sky waves particle: " + go.name);
                }

                // Ocean / water / sea sprite renderers
                if (nameLower.Contains("ocean") || nameLower.Contains("water") || nameLower.Contains("sea"))
                {
                    SpriteRenderer sr = go.GetComponent<SpriteRenderer>();
                    if (sr != null)
                    {
                        m_WaterRenderers.Add(sr);
                        if (m_DebugMode) Debug.Log("[BTM] Found water sprite: " + go.name);
                    }
                }
            }

            // If we didn't find particles by the composite name check, try a broader search
            if (m_AllBgParticles.Count == 0)
            {
                Debug.LogWarning("[BTM] No particle objects found with standard names. Trying broader search...");
                foreach (GameObject go in allObjects)
                {
                    if (go.scene.name == null || go.scene.rootCount == 0) continue;
                    string nameLower = go.name.ToLower();

                    // Any object whose name has "cloud" in it
                    if (nameLower.Contains("cloud"))
                    {
                        m_CloudParticles.Add(go);
                        m_AllBgParticles.Add(go);
                        if (m_DebugMode) Debug.Log("[BTM] Found (broad): " + go.name);
                    }
                    else if (nameLower.Contains("mint"))
                    {
                        m_EffectParticles.Add(go);
                        m_AllBgParticles.Add(go);
                        if (m_DebugMode) Debug.Log("[BTM] Found (broad): " + go.name);
                    }
                    else if (nameLower.Contains("sky wave") || nameLower.Contains("skywaves"))
                    {
                        m_EffectParticles.Add(go);
                        m_AllBgParticles.Add(go);
                        if (m_DebugMode) Debug.Log("[BTM] Found (broad): " + go.name);
                    }
                }
            }

            // Also look for any ParticleSystem on root-level or background-layer objects
            // that we might have missed
            ParticleSystem[] allPS = FindObjectsByType<ParticleSystem>(FindObjectsSortMode.None);
            foreach (ParticleSystem ps in allPS)
            {
                string nameLower = ps.gameObject.name.ToLower();
                if (nameLower.Contains("cloud") || nameLower.Contains("mint") ||
                    nameLower.Contains("sky") || nameLower.Contains("wave") ||
                    nameLower.Contains("fog") || nameLower.Contains("mist"))
                {
                    if (!m_AllBgParticles.Contains(ps.gameObject))
                    {
                        m_AllBgParticles.Add(ps.gameObject);
                        if (m_DebugMode) Debug.Log("[BTM] Found particle (PS scan): " + ps.gameObject.name);
                    }
                }
            }

            Debug.Log("[BTM] Total background objects found: " +
                      m_AllBgParticles.Count + " particles, " +
                      m_WaterRenderers.Count + " water sprites");
        }

        // ---------------------------------------------------------------
        //  Zone logic
        // ---------------------------------------------------------------

        private int GetZone(float playerX)
        {
            if (playerX >= m_CaveStartX) return 2;
            if (playerX >= m_ForestStartX) return 1;
            return 0;
        }

        private string ZoneName(int zone)
        {
            switch (zone)
            {
                case 0: return "Beach";
                case 1: return "Forest";
                case 2: return "Cave";
                default: return "Unknown";
            }
        }

        private TerrainGenerationSettings GetSettings(int zone)
        {
            switch (zone)
            {
                case 0: return m_BeachSettings;
                case 1: return m_ForestSettings;
                case 2: return m_CaveSettings;
                default: return m_BeachSettings;
            }
        }

        private void ApplyZone(int zone, bool instant)
        {
            m_CurrentZone = zone;
            TerrainGenerationSettings settings = GetSettings(zone);

            if (settings != null)
            {
                m_TargetBgColor = settings.BackgroundColor;
            }
            else
            {
                Debug.LogError("[BTM] No settings for zone " + zone + "!");
                // Fallback colors
                switch (zone)
                {
                    case 0: m_TargetBgColor = new Color(0.53f, 0.81f, 0.92f); break;
                    case 1: m_TargetBgColor = new Color(0.10f, 0.22f, 0.08f); break;
                    case 2: m_TargetBgColor = new Color(0.05f, 0.05f, 0.08f); break;
                }
            }

            Debug.Log("[BTM] ===== ZONE -> " + ZoneName(zone) + " ===== bgColor=" + m_TargetBgColor);

            if (instant)
                SetAllCameraColorsImmediate(m_TargetBgColor);

            // --- Toggle particles and water per zone ---
            switch (zone)
            {
                case 0: // BEACH — everything ON
                    SetGameObjectsActive(m_AllBgParticles, true);
                    SetWaterVisible(true);
                    Debug.Log("[BTM] Beach: all particles ON, water ON");
                    break;

                case 1: // FOREST — all cloud/effect particles OFF, water OFF
                    SetGameObjectsActive(m_AllBgParticles, false);
                    SetWaterVisible(false);
                    Debug.Log("[BTM] Forest: all particles OFF, water OFF");
                    break;

                case 2: // CAVE — everything OFF
                    SetGameObjectsActive(m_AllBgParticles, false);
                    SetWaterVisible(false);
                    Debug.Log("[BTM] Cave: all particles OFF, water OFF");
                    break;
            }

            // --- Update background image display ---
            if (m_BgDisplay != null && settings != null)
                m_BgDisplay.ApplySettings(settings);
            else if (m_BgDisplay != null)
                m_BgDisplay.SetVisible(zone != 2); // hide in cave

            // Notify terrain generator
            if (settings != null && TerrainGenerator.Singleton != null)
                TerrainGenerator.Singleton.SwitchSettings(settings);

            // Also tint/hide any Background Block sprite renderers
            ApplyBackgroundBlockVisibility(zone);
        }

        // ---------------------------------------------------------------
        //  Toggle helpers
        // ---------------------------------------------------------------

        private void SetGameObjectsActive(List<GameObject> objects, bool active)
        {
            for (int i = 0; i < objects.Count; i++)
            {
                if (objects[i] != null)
                {
                    objects[i].SetActive(active);
                    if (m_DebugMode)
                        Debug.Log("[BTM]   " + (active ? "ENABLED" : "DISABLED") + " -> " + objects[i].name);
                }
            }
        }

        private void SetWaterVisible(bool visible)
        {
            for (int i = 0; i < m_WaterRenderers.Count; i++)
            {
                if (m_WaterRenderers[i] != null)
                {
                    m_WaterRenderers[i].enabled = visible;
                    m_WaterRenderers[i].gameObject.SetActive(visible);
                    if (m_DebugMode)
                        Debug.Log("[BTM]   Water " + (visible ? "SHOW" : "HIDE") + " -> " + m_WaterRenderers[i].name);
                }
            }
        }

        /// <summary>
        /// For Cave zone: also hide any Background Block sprite renderers.
        /// For Beach/Forest: ensure they are visible (the terrain generator spawns them).
        /// </summary>
        private void ApplyBackgroundBlockVisibility(int zone)
        {
            if (TerrainGenerator.Singleton == null) return;

            bool hide = (zone == 2); // hide in Cave

            foreach (var kvp in TerrainGenerator.Singleton.BackgroundBlocksDict)
            {
                BackgroundBlock block = kvp.Value;
                if (block == null) continue;

                SpriteRenderer[] renderers = block.GetComponentsInChildren<SpriteRenderer>(true);
                for (int i = 0; i < renderers.Length; i++)
                    renderers[i].enabled = !hide;
            }
        }

        // ---------------------------------------------------------------
        //  Camera color
        // ---------------------------------------------------------------

        private void LerpAllCameraColors()
        {
            if (m_AllCameras == null) return;
            for (int i = 0; i < m_AllCameras.Length; i++)
            {
                if (m_AllCameras[i] == null) continue;
                m_AllCameras[i].backgroundColor = Color.Lerp(
                    m_AllCameras[i].backgroundColor,
                    m_TargetBgColor,
                    Time.deltaTime * m_TransitionSpeed);
            }
        }

        private void SetAllCameraColorsImmediate(Color color)
        {
            if (m_AllCameras == null) return;
            for (int i = 0; i < m_AllCameras.Length; i++)
            {
                if (m_AllCameras[i] == null) continue;
                m_AllCameras[i].backgroundColor = color;
            }
            if (m_DebugMode) Debug.Log("[BTM] All cameras -> " + color);
        }

        // ---------------------------------------------------------------
        //  Player finding
        // ---------------------------------------------------------------

        private void FindPlayer()
        {
            // Try Character component first
            Character[] characters = FindObjectsByType<Character>(FindObjectsSortMode.None);
            if (characters.Length > 0)
            {
                m_PlayerTransform = characters[0].transform;
                if (m_DebugMode) Debug.Log("[BTM] Player: " + characters[0].name);
                return;
            }

            // Try Player tag
            GameObject player = GameObject.FindGameObjectWithTag("Player");
            if (player != null)
            {
                m_PlayerTransform = player.transform;
                if (m_DebugMode) Debug.Log("[BTM] Player (tag): " + player.name);
                return;
            }

            // Broad name search
            GameObject[] roots = UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects();
            foreach (GameObject go in roots)
            {
                string n = go.name.ToLower();
                if (n.Contains("red") || n.Contains("pirate") || n.Contains("character") || n.Contains("player"))
                {
                    m_PlayerTransform = go.transform;
                    if (m_DebugMode) Debug.Log("[BTM] Player (name): " + go.name);
                    return;
                }
            }

            if (m_DebugMode) Debug.LogWarning("[BTM] Player not found!");
        }

        // ---------------------------------------------------------------
        //  Reset
        // ---------------------------------------------------------------

        private void OnReset()
        {
            m_AllCameras = FindObjectsByType<Camera>(FindObjectsSortMode.None);
            m_PlayerTransform = null;
            FindPlayer();
            FindBackgroundObjects();
            EnsureBackgroundDisplay();

            float startX = (m_PlayerTransform != null) ? m_PlayerTransform.position.x : 0f;
            int initialZone = GetZone(startX);
            Debug.Log("[BTM] OnReset -> " + ZoneName(initialZone) +
                      " (playerX=" + startX.ToString("F1") +
                      " ForestStartX=" + m_ForestStartX +
                      " CaveStartX=" + m_CaveStartX + ")");
            ApplyZone(initialZone, true);
        }

        // ---------------------------------------------------------------
        //  Background Image Display
        // ---------------------------------------------------------------

        /// <summary>
        /// Find or create the BackgroundImageDisplay GameObject.
        /// </summary>
        private void EnsureBackgroundDisplay()
        {
            if (m_BgDisplay != null) return;

            // Try to find existing
            m_BgDisplay = FindAnyObjectByType<BackgroundImageDisplay>();
            if (m_BgDisplay != null)
            {
                Debug.Log("[BTM] Found existing BackgroundImageDisplay");
                return;
            }

            // Create new
            GameObject go = new GameObject("BackgroundImageDisplay");
            m_BgDisplay = go.AddComponent<BackgroundImageDisplay>();
            Debug.Log("[BTM] Created BackgroundImageDisplay");
        }

    }

}
