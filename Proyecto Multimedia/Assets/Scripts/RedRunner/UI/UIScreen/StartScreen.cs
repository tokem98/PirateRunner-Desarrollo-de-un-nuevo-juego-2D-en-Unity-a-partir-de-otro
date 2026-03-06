using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace RedRunner.UI
{
    /// <summary>
    /// Pantalla de inicio del juego Red Runner.
    /// Esta es la primera pantalla que ve el jugador con los botones del menú principal.
    /// Estudiante de DAM - Código explicado paso a paso.
    /// </summary>
    public class StartScreen : UIScreen
    {
        // ==================== REFERENCIAS A BOTONES ====================
        // Estos botones se asignan desde el Inspector de Unity.
        // [SerializeField] permite que sean privados pero visibles en el Inspector.
        
        [SerializeField]
        protected Button PlayButton = null; // Botón para iniciar el juego
        
        [SerializeField]
        protected Button HelpButton = null; // Botón para mostrar ayuda (opcional)
        
        [SerializeField]
        protected Button InfoButton = null; // Botón para mostrar información (opcional)
        
        [SerializeField]
        protected Button ExitButton = null; // Botón para salir del juego

        // ==================== REFERENCIA AL TÍTULO ====================
        // Esta referencia opcional permite cambiar el texto del título
        [Header("Título Personalizado")]
        [SerializeField]
        [Tooltip("Arrastra aquí el componente Text del título si quieres cambiarlo automáticamente")]
        protected Text TitleText = null; // Texto del título (opcional)

        // ==================== MÉTODO START ====================
        // Start se ejecuta una vez al iniciar el script.
        // Aquí configuramos qué hace cada botón cuando se hace clic.
        
        private void Start()
        {
            // CAMBIAR EL TÍTULO SI ESTÁ ASIGNADO
            // Si el TitleText está asignado en el Inspector, cambiar su texto
            if (TitleText != null)
            {
                // Cambiar el texto del título a "2º DE DAM"
                TitleText.text = "2º DE DAM\nMIKELUS DIEGO Y ANTONIO";
            }
            
            // CONFIGURAR BOTÓN PLAY (Iniciar Juego)
            // SetButtonAction es un método helper que asigna una función al botón
            PlayButton.SetButtonAction(() =>
            {
                // Obtener referencia al UIManager (gestor de pantallas)
                var uiManager = UIManager.Singleton;
                
                // Buscar la pantalla del juego (IN_GAME_SCREEN)
                var InGameScreen = uiManager.UISCREENS.Find(el => el.ScreenInfo == UIScreenInfo.IN_GAME_SCREEN);
                
                // Si la pantalla existe, abrirla y empezar el juego
                if (InGameScreen != null)
                {
                    // Abrir la pantalla del juego
                    uiManager.OpenScreen(InGameScreen);
                    
                    // Iniciar la lógica del juego (personaje empieza a moverse, etc.)
                    GameManager.Singleton.StartGame();
                }
            });

            // CONFIGURAR BOTÓN EXIT (Salir del Juego)
            // Cuando se hace clic, cierra la aplicación
            ExitButton.SetButtonAction(() =>
            {
                // Llamar a la función ExitGame del GameManager
                // Esto ejecuta Application.Quit() internamente
                GameManager.Singleton.ExitGame();
            });
            
            // NOTA: Los botones HelpButton e InfoButton no están configurados aquí.
            // Puedes añadirles funcionalidad si los necesitas.
        }
        
        // ==================== MÉTODO DE ACTUALIZACIÓN ====================
        /// <summary>
        /// Este método se llama cuando la pantalla se abre o se cierra.
        /// Hereda de UIScreen (clase base para todas las pantallas).
        /// </summary>
        /// <param name="open">True si se abre, False si se cierra</param>
        public override void UpdateScreenStatus(bool open)
        {
            // Llamar al método de la clase base
            // Esto maneja la lógica común de abrir/cerrar pantallas
            base.UpdateScreenStatus(open);
            
            // Aquí podrías añadir lógica adicional cuando se abre/cierra el menú
            // Por ejemplo: reproducir sonido, animaciones, etc.
        }
    }
}