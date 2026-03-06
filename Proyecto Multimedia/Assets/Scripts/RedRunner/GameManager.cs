using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

using BayatGames.SaveGameFree;
using BayatGames.SaveGameFree.Serializers;

using RedRunner.Characters;
using RedRunner.Collectables;
using RedRunner.TerrainGeneration;

namespace RedRunner
{
    public sealed class GameManager : MonoBehaviour
    {
        public delegate void AudioEnabledHandler(bool active);

        public delegate void ScoreHandler(float newScore, float highScore, float lastScore);

        public delegate void ResetHandler();

        public static event ResetHandler OnReset;
        public static event ScoreHandler OnScoreChanged;
        public static event AudioEnabledHandler OnAudioEnabled;

        private static GameManager m_Singleton;

        public static GameManager Singleton
        {
            get
            {
                return m_Singleton;
            }
        }

        [SerializeField]
        private Character m_MainCharacter;
        [SerializeField]
        [TextArea(3, 30)]
        private string m_ShareText;
        [SerializeField]
        private string m_ShareUrl;
        private float m_StartScoreX = 0f;
        private float m_HighScore = 0f;
        private float m_LastScore = 0f;
        private float m_Score = 0f;

        private bool m_GameStarted = false;
        private bool m_GameRunning = false;
        private bool m_AudioEnabled = true;

        /// <summary>
        /// This is my developed callbacks compoents, because callbacks are so dangerous to use we need something that automate the sub/unsub to functions
        /// with this in-house developed callbacks feature, we garantee that the callback will be removed when we don't need it.
        /// </summary>
        public Property<int> m_Coin = new Property<int>(0);


        #region Getters
        public bool gameStarted
        {
            get
            {
                return m_GameStarted;
            }
        }

        public bool gameRunning
        {
            get
            {
                return m_GameRunning;
            }
        }

        public bool audioEnabled
        {
            get
            {
                return m_AudioEnabled;
            }
        }
        #endregion

        void Awake()
        {
            if (m_Singleton != null)
            {
                Destroy(gameObject);
                return;
            }
            SaveGame.Serializer = new SaveGameBinarySerializer();
            m_Singleton = this;
            m_Score = 0f;

            if (SaveGame.Exists("coin"))
            {
                m_Coin.Value = SaveGame.Load<int>("coin");
            }
            else
            {
                m_Coin.Value = 0;
            }
            if (SaveGame.Exists("audioEnabled"))
            {
                SetAudioEnabled(SaveGame.Load<bool>("audioEnabled"));
            }
            else
            {
                SetAudioEnabled(true);
            }
            if (SaveGame.Exists("lastScore"))
            {
                m_LastScore = SaveGame.Load<float>("lastScore");
            }
            else
            {
                m_LastScore = 0f;
            }
            if (SaveGame.Exists("highScore"))
            {
                m_HighScore = SaveGame.Load<float>("highScore");
            }
            else
            {
                m_HighScore = 0f;
            }

        }

        void UpdateDeathEvent(bool isDead)
        {
            if (isDead)
            {
                StartCoroutine(DeathCrt());
            }
            else
            {
                StopCoroutine("DeathCrt");
            }
        }

        IEnumerator DeathCrt()
        {
            m_LastScore = m_Score;
            if (m_Score > m_HighScore)
            {
                m_HighScore = m_Score;
            }
            if (OnScoreChanged != null)
            {
                OnScoreChanged(m_Score, m_HighScore, m_LastScore);
            }

            yield return new WaitForSecondsRealtime(1.5f);

            EndGame();
            var endScreen = UIManager.Singleton.UISCREENS.Find(el => el.ScreenInfo == UIScreenInfo.END_SCREEN);
            UIManager.Singleton.OpenScreen(endScreen);
        }

        private void Start()
        {
            m_MainCharacter.IsDead.AddEventAndFire(UpdateDeathEvent, this);
            m_StartScoreX = m_MainCharacter.transform.position.x;
            Init();
        }

        public void Init()
        {
            EndGame();
            UIManager.Singleton.Init();
            StartCoroutine(Load());
        }

        void Update()
        {
            if (m_GameRunning)
            {
                if (m_MainCharacter.transform.position.x > m_StartScoreX && m_MainCharacter.transform.position.x > m_Score)
                {
                    m_Score = m_MainCharacter.transform.position.x;
                    if (OnScoreChanged != null)
                    {
                        OnScoreChanged(m_Score, m_HighScore, m_LastScore);
                    }
                }
            }
        }

        IEnumerator Load()
        {
            var startScreen = UIManager.Singleton.UISCREENS.Find(el => el.ScreenInfo == UIScreenInfo.START_SCREEN);
            yield return new WaitForSecondsRealtime(3f);
            UIManager.Singleton.OpenScreen(startScreen);
        }

        void OnApplicationQuit()
        {
            if (m_Score > m_HighScore)
            {
                m_HighScore = m_Score;
            }
            SaveGame.Save<int>("coin", m_Coin.Value);
            SaveGame.Save<float>("lastScore", m_Score);
            SaveGame.Save<float>("highScore", m_HighScore);
        }

        // ==================== MÉTODO PARA SALIR DEL JUEGO ====================
        /// <summary>
        /// Cierra la aplicación del juego.
        /// NOTA: En el Editor de Unity solo detendrá el modo Play.
        /// En una build del juego, cerrará la aplicación completamente.
        /// </summary>
        public void ExitGame()
        {
            // Application.Quit() es la función de Unity para cerrar el juego
            Application.Quit();
            
            // Esta línea solo funciona en el Editor de Unity
            // Detiene el modo Play cuando estás probando el juego
            #if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
            #endif
        }

        // ==================== MÉTODO PARA ALTERNAR EL AUDIO ====================
        /// <summary>
        /// Activa o desactiva el audio del juego.
        /// </summary>
        public void ToggleAudioEnabled()
        {
            SetAudioEnabled(!m_AudioEnabled);
        }

        // ==================== MÉTODO PARA CONFIGURAR EL AUDIO ====================
        /// <summary>
        /// Activa o desactiva el audio del juego.
        /// </summary>
        /// <param name="active">True para activar, False para desactivar</param>
        public void SetAudioEnabled(bool active)
        {
            m_AudioEnabled = active;
            // AudioListener.volume controla el volumen global del juego
            // 1f = volumen completo, 0f = silencio
            AudioListener.volume = active ? 1f : 0f;
            
            // Notificar a otros sistemas que el audio cambió
            if (OnAudioEnabled != null)
            {
                OnAudioEnabled(active);
            }
        }

        // ==================== MÉTODO PARA INICIAR EL JUEGO ====================
        /// <summary>
        /// Inicia el juego. El personaje empieza a moverse y la puntuación cuenta.
        /// Este método es llamado desde StartScreen cuando se hace clic en "Play".
        /// </summary>
        public void StartGame()
        {
            m_GameStarted = true; // Marcar que el juego ha iniciado
            ResumeGame();         // Reanudar el tiempo del juego
        }

        // ==================== MÉTODO PARA DETENER EL JUEGO ====================
        /// <summary>
        /// Pausa el juego. Congela todo el movimiento.
        /// Usado cuando se abre el menú de pausa.
        /// </summary>
        public void StopGame()
        {
            m_GameRunning = false;
            // Time.timeScale controla la velocidad del tiempo en Unity
            // 0f = tiempo congelado (pausa)
            // 1f = tiempo normal
            Time.timeScale = 0f;
        }

        // ==================== MÉTODO PARA REANUDAR EL JUEGO ====================
        /// <summary>
        /// Reanuda el juego después de una pausa.
        /// </summary>
        public void ResumeGame()
        {
            m_GameRunning = true;
            Time.timeScale = 1f; // Restaurar el tiempo normal
        }

        // ==================== MÉTODO PARA TERMINAR EL JUEGO ====================
        /// <summary>
        /// Finaliza el juego actual y prepara todo para empezar de nuevo.
        /// Reinicia el personaje y la puntuación.
        /// </summary>
        public void EndGame()
        {
            // Detener el juego
            m_GameStarted = false;
            m_GameRunning = false;
            
            // Reiniciar la puntuación y el juego
            Reset();
            
            // Reiniciar la posición del personaje
            RespawnMainCharacter();
        }

        public void RespawnMainCharacter()
        {
            RespawnCharacter(m_MainCharacter);
        }

        public void RespawnCharacter(Character character)
        {
            Block block = TerrainGenerator.Singleton.GetCharacterBlock();
            if (block != null)
            {
                Vector3 position = block.transform.position;
                position.y += 2.56f;
                position.x += 1.28f;
                character.transform.position = position;
                character.Reset();
            }
        }

        public void Reset()
        {
            m_Score = 0f;
            if (OnReset != null)
            {
                OnReset();
            }
        }

        public void ShareOnTwitter()
        {
            Share("https://twitter.com/intent/tweet?text={0}&url={1}");
        }

        public void ShareOnGooglePlus()
        {
            Share("https://plus.google.com/share?text={0}&href={1}");
        }

        public void ShareOnFacebook()
        {
            Share("https://www.facebook.com/sharer/sharer.php?u={1}");
        }

        public void Share(string url)
        {
            Application.OpenURL(string.Format(url, m_ShareText, m_ShareUrl));
        }

        [System.Serializable]
        public class LoadEvent : UnityEvent
        {

        }

    }

}