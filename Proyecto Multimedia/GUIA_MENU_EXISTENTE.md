# ?? Menú Principal Red Runner - Guía para Estudiantes DAM

## ? LO QUE YA EXISTE EN TU PROYECTO

Tu proyecto Red Runner **ya tiene un menú principal completamente funcional**. No necesitas crear uno nuevo desde cero.

### ?? Archivos del Menú Existente:

1. **`Assets/Scripts/RedRunner/UI/UIScreen/StartScreen.cs`**
   - Es la pantalla del menú principal
   - Controla los botones Play y Exit
   - ? **Ahora con comentarios explicativos en español**

2. **`Assets/Scripts/RedRunner/GameManager.cs`**
   - Gestor principal del juego
   - Controla StartGame(), ExitGame(), pausas, etc.
   - ? **Ahora con comentarios explicativos en español**

3. **`Assets/Scenes/Play.unity`**
   - Escena principal del juego
   - Ya tiene configurado todo el menú

## ?? Cómo Funciona el Menú (Explicado Paso a Paso)

### 1. StartScreen.cs - La Pantalla de Inicio

```csharp
// Este script controla la pantalla de inicio del juego
public class StartScreen : UIScreen
{
    // Referencias a los botones (se asignan en el Inspector)
    protected Button PlayButton;  // Botón "Play"
    protected Button ExitButton;  // Botón "Exit"
    
    void Start()
    {
        // Configurar qué hace cada botón cuando se hace clic
        
        // BOTÓN PLAY: Abre la pantalla del juego e inicia la partida
        PlayButton.SetButtonAction(() => {
            var InGameScreen = uiManager.UISCREENS.Find(...);
            uiManager.OpenScreen(InGameScreen);
            GameManager.Singleton.StartGame();
        });
        
        // BOTÓN EXIT: Cierra el juego
        ExitButton.SetButtonAction(() => {
            GameManager.Singleton.ExitGame();
        });
    }
}
```

**¿Cómo funciona?**
1. `Start()` se ejecuta cuando se carga el menú
2. `SetButtonAction()` asigna una función a cada botón
3. Cuando haces clic en Play:
   - Se busca la pantalla del juego (`IN_GAME_SCREEN`)
   - Se abre esa pantalla
   - Se llama a `StartGame()` para iniciar el juego
4. Cuando haces clic en Exit:
   - Se llama a `ExitGame()` que cierra la aplicación

### 2. GameManager.cs - El Gestor del Juego

```csharp
// Este script controla toda la lógica del juego
public class GameManager : MonoBehaviour
{
    // INICIAR EL JUEGO
    public void StartGame()
    {
        m_GameStarted = true;  // Marcar que empezó
        ResumeGame();          // Activar el tiempo del juego
    }
    
    // SALIR DEL JUEGO
    public void ExitGame()
    {
        Application.Quit();  // Cerrar la aplicación
    }
    
    // PAUSAR EL JUEGO
    public void StopGame()
    {
        m_GameRunning = false;
        Time.timeScale = 0f;  // Congelar el tiempo
    }
    
    // REANUDAR EL JUEGO
    public void ResumeGame()
    {
        m_GameRunning = true;
        Time.timeScale = 1f;  // Tiempo normal
    }
    
    // TERMINAR EL JUEGO
    public void EndGame()
    {
        m_GameStarted = false;
        m_GameRunning = false;
        Reset();                    // Resetear puntuación
        RespawnMainCharacter();     // Reiniciar personaje
    }
}
```

**¿Cómo funciona?**
- `StartGame()`: Activa el juego (el personaje empieza a correr)
- `ExitGame()`: Cierra completamente la aplicación
- `StopGame()`: Pausa todo (usado para el menú de pausa)
- `ResumeGame()`: Despausa el juego
- `EndGame()`: Termina la partida y reinicia todo

## ?? Flujo del Menú Principal

```
1. El juego carga ? Escena "Play.unity"
2. Se muestra "Loading Screen" por 3 segundos
3. Se abre "StartScreen" (menú principal)
4. Usuario hace clic en "Play"
5. Se abre "InGameScreen"
6. GameManager.StartGame() se ejecuta
7. El personaje empieza a correr
8. Si el personaje muere ? Se abre "EndScreen"
9. Usuario puede reiniciar o volver al menú
```

## ?? Modificaciones Realizadas

He añadido **comentarios explicativos en español** a:

### ? StartScreen.cs
- Explicación de cada botón
- Qué hace cada método
- Cómo funcionan los eventos onClick

### ? GameManager.cs
- Explicación de StartGame()
- Explicación de ExitGame()
- Explicación de StopGame() y ResumeGame()
- Explicación de EndGame()
- Qué hace Time.timeScale
- Diferencia entre Editor y Build

## ?? Conceptos Clave para DAM

### 1. **Singleton Pattern**
```csharp
public static GameManager Singleton { get; }
```
- Es un patrón de diseño
- Garantiza que solo existe UNA instancia de GameManager
- Se puede acceder desde cualquier lugar: `GameManager.Singleton`

### 2. **Lambda Expressions (=>)**
```csharp
PlayButton.SetButtonAction(() => {
    // Código que se ejecuta al hacer clic
});
```
- Es una función anónima (sin nombre)
- Se ejecuta cuando ocurre el evento (clic en el botón)

### 3. **Time.timeScale**
```csharp
Time.timeScale = 0f;  // Pausa
Time.timeScale = 1f;  // Normal
Time.timeScale = 2f;  // Doble velocidad
```
- Controla la velocidad del tiempo en Unity
- 0 = todo congelado (pausa)
- 1 = velocidad normal
- 2 = el doble de rápido

### 4. **Application.Quit()**
```csharp
Application.Quit();  // Cierra el juego
```
- En el Editor: Solo detiene el modo Play
- En Build: Cierra completamente la aplicación

## ?? Cómo Probar el Menú

1. Abre Unity
2. Abre la escena `Assets/Scenes/Play.unity`
3. Presiona Play (botón arriba en el centro)
4. Espera 3 segundos (loading screen)
5. Verás el menú principal con los botones
6. Haz clic en "Play" para jugar
7. Haz clic en "Exit" para salir

## ?? Para Aprender Más

### Archivos que puedes explorar:
- `UIManager.cs` - Controla todas las pantallas del juego
- `UIScreen.cs` - Clase base para todas las pantallas
- `EndScreen.cs` - Pantalla de fin de juego
- `PauseScreen.cs` - Pantalla de pausa
- `InGameScreen.cs` - Pantalla durante el juego

### Conceptos Unity importantes:
- **Canvas**: Contenedor de UI
- **Button**: Componente de botón
- **EventSystem**: Sistema de eventos de UI
- **SceneManager**: Para cambiar escenas
- **Time.timeScale**: Para controlar el tiempo

## ?? Notas Importantes

1. **No necesitas crear un menú nuevo** - Ya existe y funciona
2. **Los archivos MainMenu.cs que creé** se pueden eliminar si quieres
3. **El proyecto ya tiene su propia arquitectura** de menús usando UIManager
4. **Todos los scripts ahora tienen comentarios** en español para aprender

## ?? Ejercicios para Practicar

1. **Añade un botón "Help"** en StartScreen que muestre una pantalla de ayuda
2. **Añade un botón "Settings"** para configurar el volumen del audio
3. **Modifica el texto de los botones** en Unity Inspector
4. **Añade un efecto de sonido** al hacer clic en los botones
5. **Cambia los colores** de los botones cuando el mouse pasa sobre ellos

---

¡Ahora tienes toda la información para entender cómo funciona el menú principal! ??
