using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace RedRunner.TerrainGeneration
{

	[CreateAssetMenu (menuName = "Create Terrain Generator Settings")]
	public class TerrainGenerationSettings : ScriptableObject
	{

		[Header("Theme")]
		[SerializeField]
		protected Color m_BackgroundColor = new Color (0.53f, 0.81f, 0.92f, 1f); // default sky blue
		[SerializeField]
		protected Color m_BackgroundTint = Color.white;

		[Header("Background Sprites")]
		[Tooltip("If true, all background sprites are hidden (for Cave zone)")]
		[SerializeField]
		protected bool m_HideBackgroundSprites = false;
		[Tooltip("Sprites for Far background blocks (Block_Far_1/2/3)")]
		[SerializeField]
		protected Sprite[] m_FarSprites;
		[Tooltip("Sprites for Middle background blocks (Block_1/2/3)")]
		[SerializeField]
		protected Sprite[] m_MiddleSprites;
		[Tooltip("Sprites for Near background blocks (Block_Near_1/2/3)")]
		[SerializeField]
		protected Sprite[] m_NearSprites;

		[Header("Generation")]
		[SerializeField]
		protected float m_LevelLength = -1f;
		[SerializeField]
		protected int m_StartBlocksCount = 1;
		[SerializeField]
		protected int m_MiddleBlocksCount = -1;
		[SerializeField]
		protected int m_EndBlocksCount = 1;
		[SerializeField]
		protected Block[] m_StartBlocks;
		[SerializeField]
		protected Block[] m_MiddleBlocks;
		[SerializeField]
		protected Block[] m_EndBlocks;
		[SerializeField]
		protected BackgroundLayer[] m_BackgroundLayers;

		public Color BackgroundColor {
			get {
				return m_BackgroundColor;
			}
		}

		public Color BackgroundTint {
			get {
				return m_BackgroundTint;
			}
		}

		public bool HideBackgroundSprites {
			get {
				return m_HideBackgroundSprites;
			}
		}

		public Sprite[] FarSprites {
			get {
				return m_FarSprites;
			}
		}

		public Sprite[] MiddleSprites {
			get {
				return m_MiddleSprites;
			}
		}

		public Sprite[] NearSprites {
			get {
				return m_NearSprites;
			}
		}

		public float LevelLength {
			get {
				return m_LevelLength;
			}
		}

		public int StartBlocksCount {
			get {
				return m_StartBlocksCount;
			}
		}

		public int MiddleBlocksCount {
			get {
				return m_MiddleBlocksCount;
			}
		}

		public int EndBlocksCount {
			get {
				return m_EndBlocksCount;
			}
		}

		public Block[] StartBlocks {
			get {
				return m_StartBlocks;
			}
		}

		public Block[] MiddleBlocks {
			get {
				return m_MiddleBlocks;
			}
		}

		public Block[] EndBlocks {
			get {
				return m_EndBlocks;
			}
		}

		public BackgroundLayer[] BackgroundLayers {
			get {
				return m_BackgroundLayers;
			}
		}

	}

}