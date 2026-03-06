using UnityEngine;
using UnityEngine.SceneManagement; // Necesario para cambiar entre escenas
using UnityEngine.UI; // Necesario para trabajar con botones y elementos de UI

/// <summary>
/// Script para el menú principal del juego Red Runner.
/// Este script gestiona los botones de inicio y salida del juego.
/// Creado para estudiantes de DAM - Código simple y bien comentado.
/// </summary>
public class MainMenu : MonoBehaviour
{
    // ==================== VARIABLES PÚBLICAS ====================
    // Estas variables se pueden asignar desde el Inspector de Unity
    
    [Header("Botones del Menú")]
    [Tooltip("Arrastra aquí el botón de Start Game desde el Inspector")]
    public Button startButton; // Botón para iniciar el juego
    
    [Tooltip("Arrastra aquí el botón de Quit Game desde el Inspector")]
    public Button quitButton;  // Botón para salir del juego

    [Header("Configuración de Escenas")]
    [Tooltip("Nombre de la escena que se cargará al iniciar el juego")]
    public string nombreEscenaJuego = "Play"; // Nombre de la escena del nivel 1

    // ==================== MÉTODOS DE UNITY ====================
    
    /// <summary>
    /// Start se ejecuta una vez cuando el objeto se activa por primera vez.
    /// Aquí configuramos los eventos de los botones.
    /// </summary>
    void Start()
    {
        // Verificar que los botones están asignados antes de usarlos
        if (startButton != null)
        {
            // AddListener añade una función que se ejecutará cuando se haga clic en el botón
            startButton.onClick.AddListener(StartGame);
        }
        else
        {
            // Mostrar advertencia en la consola si falta el botón
            Debug.LogWarning("El botón Start no está asignado en el Inspector");
        }

        if (quitButton != null)
        {
            // Añadir el evento de clic al botón de salir
            quitButton.onClick.AddListener(QuitGame);
        }
        else
        {
            Debug.LogWarning("El botón Quit no está asignado en el Inspector");
        }
    }

    // ==================== FUNCIONES DEL MENÚ ====================
    
    /// <summary>
    /// Función que inicia el juego cargando la escena principal.
    /// Se ejecuta cuando el jugador hace clic en "Start Game".
    /// </summary>
    void StartGame()
    {
        // Imprimir mensaje en consola para verificar que funciona
        Debug.Log("Iniciando el juego...");
        
        // Cargar la escena del juego usando SceneManager
        // El nombre debe coincidir con el de Build Settings
        SceneManager.LoadScene(nombreEscenaJuego);
    }

    /// <summary>
    /// Función que cierra el juego.
    /// Se ejecuta cuando el jugador hace clic en "Quit Game".
    /// </summary>
    void QuitGame()
    {
        // Imprimir mensaje en consola
        Debug.Log("Saliendo del juego...");
        
        // Application.Quit() cierra la aplicación
        // NOTA: En el Editor de Unity, esto solo detendrá el modo Play
        // En una build compilada, cerrará el juego completamente
        Application.Quit();
        
        // Esta línea es opcional, solo para probar en el Editor de Unity
        #if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
        #endif
    }

    // ==================== FUNCIONES OPCIONALES ====================
    
    /// <summary>
    /// Función opcional para destruir los listeners cuando el objeto se destruye.
    /// Esto previene errores y libera memoria.
    /// </summary>
    void OnDestroy()
    {
        // Remover los listeners para evitar errores
        if (startButton != null)
        {
            startButton.onClick.RemoveListener(StartGame);
        }
        
        if (quitButton != null)
        {
            quitButton.onClick.RemoveListener(QuitGame);
        }
    }
}
