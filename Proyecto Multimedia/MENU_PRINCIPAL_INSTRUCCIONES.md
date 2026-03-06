# ?? Configuración del Menú Principal - Red Runner

## ? Archivos Creados

He creado los siguientes archivos para tu menú principal:

1. **`Assets/Scripts/RedRunner/UI/MainMenu.cs`** - Script principal del menú
2. **`Assets/Scripts/RedRunner/UI/MainMenuSetup.cs`** - Script helper para crear la escena
3. **`Assets/Scenes/MainMenu.unity`** - Escena del menú principal (copiada de Play.unity)

## ?? Pasos para Configurar el Menú en Unity

### Paso 1: Abrir Unity y la Escena MainMenu
1. Abre Unity Hub y asegúrate de que el proyecto "Proyecto Multimedia" esté abierto
2. En Unity, ve a la carpeta `Assets/Scenes/`
3. Haz doble clic en `MainMenu.unity` para abrirla

### Paso 2: Limpiar la Escena
1. En la ventana Hierarchy, selecciona todos los objetos excepto:
   - Main Camera
   - Directional Light
2. Presiona `Delete` para eliminarlos

### Paso 3: Crear el Canvas
1. Clic derecho en Hierarchy ? `UI > Canvas`
2. Esto creará automáticamente:
   - Canvas
   - EventSystem

### Paso 4: Configurar el Canvas Scaler
1. Selecciona el Canvas en Hierarchy
2. En el Inspector, encuentra el componente `Canvas Scaler`
3. Cambia `UI Scale Mode` a `Scale With Screen Size`
4. Establece `Reference Resolution` a: X=1920, Y=1080

### Paso 5: Crear el Panel de Fondo (Opcional)
1. Clic derecho en Canvas ? `UI > Image`
2. Renómbralo a "Background"
3. En el Inspector, en `Rect Transform`:
   - Click en el cuadrado de anclas (arriba izquierda)
   - Selecciona la opción de stretch completo (abajo derecha)
4. Cambia el color a tu gusto

### Paso 6: Crear el Título
1. Clic derecho en Canvas ? `UI > Text`
2. Renómbralo a "Title"
3. En el Inspector:
   - Texto: "RED RUNNER"
   - Font Size: 80
   - Alignment: Center/Middle
   - Color: Rojo
4. En `Rect Transform`:
   - Pos X: 0, Pos Y: 300
   - Width: 800, Height: 150

### Paso 7: Crear el Botón "Start Game"
1. Clic derecho en Canvas ? `UI > Button`
2. Renómbralo a "StartButton"
3. En `Rect Transform`:
   - Pos X: 0, Pos Y: 50
   - Width: 400, Height: 100
4. Expande el botón en Hierarchy y selecciona su hijo "Text"
5. Cambia el texto a "START GAME"
6. Font Size: 32

### Paso 8: Crear el Botón "Quit Game"
1. Clic derecho en Canvas ? `UI > Button`
2. Renómbralo a "QuitButton"
3. En `Rect Transform`:
   - Pos X: 0, Pos Y: -100
   - Width: 400, Height: 100
4. Expande el botón y selecciona su hijo "Text"
5. Cambia el texto a "QUIT GAME"
6. Font Size: 32

### Paso 9: Crear el MenuManager
1. Clic derecho en Hierarchy ? `Create Empty`
2. Renómbralo a "MenuManager"
3. En el Inspector, haz clic en `Add Component`
4. Busca "MainMenu" y añádelo

### Paso 10: Conectar los Botones al Script
1. Selecciona "MenuManager" en Hierarchy
2. En el Inspector, verás el componente `Main Menu` con tres campos:
   - **Start Button**: Arrastra aquí el objeto "StartButton" desde Hierarchy
   - **Quit Button**: Arrastra aquí el objeto "QuitButton" desde Hierarchy
   - **Nombre Escena Juego**: Debe decir "Play" (ya está configurado)

### Paso 11: Guardar la Escena
1. Presiona `Ctrl + S` o ve a `File > Save`
2. Confirma que se guardó en `Assets/Scenes/MainMenu.unity`

### Paso 12: Añadir las Escenas a Build Settings
1. Ve a `File > Build Settings`
2. Arrastra las escenas en este orden:
   - **MainMenu.unity** (índice 0)
   - **Play.unity** (índice 1)
3. Cierra la ventana

### Paso 13: Probar el Menú
1. Asegúrate de tener abierta la escena MainMenu
2. Presiona el botón Play en Unity (arriba en el centro)
3. Haz clic en "START GAME" - debería cargar la escena Play
4. Vuelve a MainMenu y haz clic en "QUIT GAME" - debería detener el modo Play

## ?? Personalización Opcional

### Cambiar Colores de los Botones
1. Selecciona un botón
2. En el componente `Button`, expande `Colors`
3. Cambia:
   - Normal Color: Color por defecto
   - Highlighted Color: Color al pasar el mouse
   - Pressed Color: Color al hacer clic

### Añadir Imágenes de Fondo
1. Arrastra tu imagen al proyecto
2. Cambia `Texture Type` a `Sprite (2D and UI)`
3. Asígnala al componente Image del Background o botones

## ?? Solución de Problemas

**"No aparecen los botones"**
- Verifica que el EventSystem esté en la escena
- Revisa que el Canvas esté en modo Screen Space Overlay

**"El botón Start no funciona"**
- Verifica que en Build Settings la escena "Play" esté añadida
- Asegúrate de que el nombre sea exactamente "Play"

**"Error al hacer clic en Quit"**
- Es normal que no funcione en el Editor (solo detiene Play mode)
- Funcionará correctamente en una build del juego

## ?? Explicación del Código

El script `MainMenu.cs` hace lo siguiente:

1. **Variables públicas**: Guardan referencias a los botones
2. **Start()**: Se ejecuta al iniciar, añade las funciones a los botones
3. **StartGame()**: Carga la escena "Play"
4. **QuitGame()**: Cierra la aplicación
5. **OnDestroy()**: Limpia la memoria

¡Listo! Tu menú principal está completamente configurado y funcional.
