using UnityEngine;

namespace RedRunner.TerrainGeneration
{

    /// <summary>
    /// Displays tiled parallax background sprites that follow the camera.
    /// Creates 3 layers (far, mid, near). Each layer is a row of tiled
    /// SpriteRenderers that scroll with parallax and wrap infinitely.
    ///
    /// Managed by BackgroundThemeManager — call ApplySettings() to swap
    /// sprites per zone. Call SetVisible(false) for Cave.
    /// </summary>
    public class BackgroundImageDisplay : MonoBehaviour
    {

        // ---------------------------------------------------------------
        //  Configuration
        // ---------------------------------------------------------------

        [Header("Layer Z Positions (higher = further behind)")]
        [SerializeField] private float m_FarZ = 50f;
        [SerializeField] private float m_MidZ = 40f;
        [SerializeField] private float m_NearZ = 30f;

        [Header("Parallax (0 = stays in world, 1 = locked to camera)")]
        [SerializeField] private float m_FarParallax = 0.95f;
        [SerializeField] private float m_MidParallax = 0.80f;
        [SerializeField] private float m_NearParallax = 0.60f;

        [Header("Vertical Parallax (how much Y follows camera)")]
        [SerializeField] private float m_FarVertParallax = 0.95f;
        [SerializeField] private float m_MidVertParallax = 0.90f;
        [SerializeField] private float m_NearVertParallax = 0.80f;

        [Header("Tiles per layer (more = wider coverage)")]
        [SerializeField] private int m_TileCount = 5;

        [Header("Sorting")]
        [SerializeField] private int m_FarSortOrder = -300;
        [SerializeField] private int m_MidSortOrder = -200;
        [SerializeField] private int m_NearSortOrder = -100;

        // ---------------------------------------------------------------
        //  Runtime state
        // ---------------------------------------------------------------

        private SpriteRenderer[] m_FarTiles;
        private SpriteRenderer[] m_MidTiles;
        private SpriteRenderer[] m_NearTiles;

        private Transform m_FarParent;
        private Transform m_MidParent;
        private Transform m_NearParent;

        private Camera m_MainCamera;
        private bool m_Visible = true;

        private float m_FarTileWidth;
        private float m_MidTileWidth;
        private float m_NearTileWidth;

        private float m_FarScale = 1f;
        private float m_MidScale = 1f;
        private float m_NearScale = 1f;

        // ---------------------------------------------------------------
        //  Lifecycle
        // ---------------------------------------------------------------

        void Awake()
        {
            m_MainCamera = Camera.main;
            CreateLayers();
        }

        void LateUpdate()
        {
            if (!m_Visible || m_MainCamera == null) return;

            float camX = m_MainCamera.transform.position.x;
            float camY = m_MainCamera.transform.position.y;

            UpdateLayer(m_FarTiles, m_FarTileWidth, camX, camY, m_FarParallax, m_FarVertParallax, m_FarZ);
            UpdateLayer(m_MidTiles, m_MidTileWidth, camX, camY, m_MidParallax, m_MidVertParallax, m_MidZ);
            UpdateLayer(m_NearTiles, m_NearTileWidth, camX, camY, m_NearParallax, m_NearVertParallax, m_NearZ);
        }

        // ---------------------------------------------------------------
        //  Setup
        // ---------------------------------------------------------------

        private void CreateLayers()
        {
            m_FarParent = MakeChild("BG_Far");
            m_MidParent = MakeChild("BG_Mid");
            m_NearParent = MakeChild("BG_Near");

            m_FarTiles = MakeTiles(m_FarParent, "Far", m_FarSortOrder, m_FarZ);
            m_MidTiles = MakeTiles(m_MidParent, "Mid", m_MidSortOrder, m_MidZ);
            m_NearTiles = MakeTiles(m_NearParent, "Near", m_NearSortOrder, m_NearZ);
        }

        private Transform MakeChild(string name)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(transform, false);
            return go.transform;
        }

        private SpriteRenderer[] MakeTiles(Transform parent, string prefix, int sortOrder, float z)
        {
            SpriteRenderer[] tiles = new SpriteRenderer[m_TileCount];
            for (int i = 0; i < m_TileCount; i++)
            {
                GameObject go = new GameObject(prefix + "_Tile_" + i);
                go.transform.SetParent(parent, false);
                go.transform.localPosition = new Vector3(0f, 0f, z);

                SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
                sr.sortingOrder = sortOrder;
                sr.enabled = false;
                tiles[i] = sr;
            }
            return tiles;
        }

        // ---------------------------------------------------------------
        //  Public API
        // ---------------------------------------------------------------

        /// <summary>
        /// Apply background sprites from a TerrainGenerationSettings asset.
        /// Uses FarSprites[0], MiddleSprites[0], NearSprites[0].
        /// If HideBackgroundSprites is true, hides everything.
        /// </summary>
        public void ApplySettings(TerrainGenerationSettings settings)
        {
            if (settings == null)
            {
                SetVisible(false);
                return;
            }

            if (settings.HideBackgroundSprites)
            {
                SetVisible(false);
                Debug.Log("[BGDisplay] Hidden (HideBackgroundSprites=true)");
                return;
            }

            Sprite farSprite = (settings.FarSprites != null && settings.FarSprites.Length > 0)
                                 ? settings.FarSprites[0] : null;
            Sprite midSprite = (settings.MiddleSprites != null && settings.MiddleSprites.Length > 0)
                                 ? settings.MiddleSprites[0] : null;
            Sprite nearSprite = (settings.NearSprites != null && settings.NearSprites.Length > 0)
                                  ? settings.NearSprites[0] : null;

            SetSprites(farSprite, midSprite, nearSprite);
            SetVisible(true);
        }

        /// <summary>
        /// Directly assign one sprite per layer. Pass null to hide a layer.
        /// </summary>
        public void SetSprites(Sprite farSprite, Sprite midSprite, Sprite nearSprite)
        {
            m_FarScale = ApplySpriteToLayer(m_FarTiles, farSprite, ref m_FarTileWidth);
            m_MidScale = ApplySpriteToLayer(m_MidTiles, midSprite, ref m_MidTileWidth);
            m_NearScale = ApplySpriteToLayer(m_NearTiles, nearSprite, ref m_NearTileWidth);

            Debug.Log("[BGDisplay] Sprites set — far=" +
                      (farSprite != null ? farSprite.name : "null") + " (w=" + m_FarTileWidth.ToString("F1") + ")" +
                      " mid=" + (midSprite != null ? midSprite.name : "null") + " (w=" + m_MidTileWidth.ToString("F1") + ")" +
                      " near=" + (nearSprite != null ? nearSprite.name : "null") + " (w=" + m_NearTileWidth.ToString("F1") + ")");
        }

        /// <summary>Show or hide the entire background display.</summary>
        public void SetVisible(bool visible)
        {
            m_Visible = visible;
            if (m_FarParent != null) m_FarParent.gameObject.SetActive(visible);
            if (m_MidParent != null) m_MidParent.gameObject.SetActive(visible);
            if (m_NearParent != null) m_NearParent.gameObject.SetActive(visible);
        }

        // ---------------------------------------------------------------
        //  Internal
        // ---------------------------------------------------------------

        /// <summary>
        /// Apply a sprite to all tiles in a layer. Auto-scales to fill the
        /// camera viewport height. Returns the computed uniform scale, and
        /// sets tileWidth to the world-space width of one tile.
        /// </summary>
        private float ApplySpriteToLayer(SpriteRenderer[] tiles, Sprite sprite, ref float tileWidth)
        {
            if (sprite == null || tiles == null)
            {
                if (tiles != null)
                    foreach (var sr in tiles) sr.enabled = false;
                tileWidth = 0f;
                return 1f;
            }

            // Calculate scale so sprite fills the camera's viewport height
            float camHeight = m_MainCamera != null ? m_MainCamera.orthographicSize * 2f : 10f;
            float spriteHeight = sprite.rect.height / sprite.pixelsPerUnit;
            float scale = camHeight / spriteHeight;

            // Apply at least 1.1x so there's a tiny margin (no sub-pixel gaps)
            scale *= 1.05f;

            tileWidth = (sprite.rect.width / sprite.pixelsPerUnit) * scale;

            foreach (var sr in tiles)
            {
                sr.sprite = sprite;
                sr.transform.localScale = new Vector3(scale, scale, 1f);
                sr.enabled = true;
            }

            return scale;
        }

        /// <summary>
        /// Position tiles in a layer so they always cover the visible area
        /// with infinite horizontal tiling and parallax scrolling.
        /// </summary>
        private void UpdateLayer(SpriteRenderer[] tiles, float tileWidth,
                                  float camX, float camY,
                                  float hParallax, float vParallax, float z)
        {
            if (tiles == null || tileWidth <= 0.001f) return;

            // Parallax: how far the layer appears to lag behind the camera
            float parallaxX = camX * hParallax;
            float parallaxY = camY * vParallax;

            // The camera moves by (camX), the layer moves by (parallaxX).
            // The "drift" the camera sees = camX - parallaxX.
            float drift = camX - parallaxX;

            // Wrap the drift into one tile to keep numbers small
            float wrapOffset = drift % tileWidth;
            if (wrapOffset < 0f) wrapOffset += tileWidth;

            // Start placing tiles so the group is centered on the camera X
            int half = m_TileCount / 2;
            float startX = camX - wrapOffset - half * tileWidth;

            for (int i = 0; i < tiles.Length; i++)
            {
                float tx = startX + i * tileWidth;
                tiles[i].transform.position = new Vector3(tx, parallaxY, z);
            }
        }

    }

}
