using System.Collections;
using UnityEngine;

using RedRunner.Collectables;

namespace RedRunner
{
    /// <summary>
    /// Lightweight runtime component that replaces all Coin sprites with random
    /// diamond sprites.  Attached to Level1_Beach and Level2_Forest scenes by
    /// the SetupDiamonds editor tool.
    ///
    /// It periodically scans for active Coin components (including newly spawned
    /// ones from procedurally-generated blocks) and swaps their SpriteRenderer
    /// sprite + disables the Animator so the idle coin animation doesn't
    /// override the diamond visual.  The Collect() logic is unchanged —
    /// score, sound, and particle effects all still work.
    /// </summary>
    public class DiamondReplacer : MonoBehaviour
    {
        [SerializeField]
        private Sprite[] m_DiamondSprites;

        [SerializeField]
        [Tooltip("How often (seconds) to scan for new coins to replace.")]
        private float m_ScanInterval = 0.5f;

        private void Start()
        {
            if (m_DiamondSprites == null || m_DiamondSprites.Length == 0)
            {
                Debug.LogWarning("[DiamondReplacer] No diamond sprites assigned — disabling.");
                enabled = false;
                return;
            }

            StartCoroutine(ScanLoop());
        }

        private IEnumerator ScanLoop()
        {
            // Initial pass — catch coins already in the scene
            ReplaceCoinSprites();

            while (true)
            {
                yield return new WaitForSeconds(m_ScanInterval);
                ReplaceCoinSprites();
            }
        }

        private void ReplaceCoinSprites()
        {
            Coin[] coins = FindObjectsByType<Coin>(FindObjectsSortMode.None);
            foreach (Coin coin in coins)
            {
                if (coin == null) continue;

                SpriteRenderer sr = coin.SpriteRenderer;
                if (sr == null || !sr.enabled) continue;

                // If this coin already has a diamond sprite assigned and the
                // animator hasn't overridden it, skip re-rolling a new random.
                if (sr.sprite != null && sr.sprite.name.StartsWith("Diamonds"))
                    continue;

                // Pick a random diamond sprite
                int idx = Random.Range(0, m_DiamondSprites.Length);
                sr.sprite = m_DiamondSprites[idx];

                // We do NOT disable the Animator — Coin.Collect() needs it to
                // call SetTrigger("Collect").  Instead we re-apply the sprite
                // each scan so the idle animation can't override it.
            }
        }
    }
}
