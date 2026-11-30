\# SPEC\_TECNICA.md — Proyecto: "Llegando a Casa"



\## 1. Motor y Estándar de APIs (Estricto)

\- \*\*Versión:\*\* Unity 6 (`6000.3.28f1`), plantilla Universal 3D (URP).

\- \*\*APIs Obligatorias:\*\* Usar exclusivamente APIs modernas de Unity 6 (`Rigidbody.linearVelocity`, `FindFirstObjectByType`, `FindObjectsByType`). \*\*PROHIBIDO\*\* usar APIs deprecadas (`Rigidbody.velocity`, `FindObjectOfType`).

\- \*\*Sistema de Entrada:\*\* \*\*New Input System\*\* (`UnityEngine.InputSystem`) mediante un asset `.inputactions` ubicado en `Assets/Settings/PlayerControls.inputactions` con la opción \*Generate C# Class\* habilitada. Prohibido usar `Input.GetKeyDown` o el Legacy Input Manager.

\- \*\*Idioma del código:\*\* Clases, métodos, variables y nombres de archivos en \*\*inglés\*\* (PascalCase para clases/métodos, camelCase para variables, `\_camelCase` para campos privados). Comentarios breves en español.



\## 2. Modelo de Movimiento y Geometría Matemática

\- \*\*Eje de desplazamiento:\*\* El jugador permanece fijo en \*\*`Z = 0`\*\*. Todos los bloques de pista, obstáculos y recolectables se desplazan hacia \*\*`-Z`\*\* a la velocidad dictada por el controlador global (`WorldSpeed`).

\- \*\*Frenado Táctico:\*\* Al presionar el input (si no está frenando ni en cooldown), reduce `WorldSpeed` al `50%` (`baseWorldSpeed * 0.5f`) durante una duración limitada (`2.5 s` configurable); al finalizar regresa suavemente a la velocidad base e inicia un cooldown de `12` segundos.

\- \*\*Unidades (1 unidad = 1 metro):\*\*

&#x20; - Ancho de carril: \*\*`4.0f` metros\*\*.

&#x20; - \*\*Fase 1 — Centro Urbano (0 a 1.500 pts | 4 carriles):\*\* Coordenadas exactas `X = -6f, -2f, +2f, +6f` (calzada de 16 m).

&#x20; - \*\*Fase 2 — Condominios Residenciales (1.501 a 3.500 pts | 2 carriles):\*\* Coordenadas exactas `X = -2f, +2f` (calzada de 8 m). Si el jugador está en `-6f` o `+6f` al ocurrir la transición, se reubica suavemente a `-2f` o `+2f`.

&#x20; - Largo de bloque modular (\*chunk\*) de pista: \*\*`50.0f` metros\*\* en Z (4 bloques activos en \*Object Pool\*).

&#x20; - Alcance del proyectil de despeje: \*\*`25.0f` metros\*\* hacia `+Z`.

\- \*\*Cámara:\*\* Cenital inclinada (\*Top-Down\*) fija en `Position (0, 18, -8)` y `Rotation (60, 0, 0)` mirando al origen `Z = 0`.



\## 3. Físicas y Colisiones

\- \*\*Enfoque 100% Cinemático:\*\* `JugadorPepito` se controla exclusivamente vía `Transform` en código (interpolación suave lateral entre carriles y curva de altura/escala en el salto).

\- \*\*Componentes físicos del Jugador:\*\* `BoxCollider` con `isTrigger = true` y `Rigidbody` con `isKinematic = true`, `useGravity = false`.

\- \*\*Salto de Evasión:\*\* Eleva la malla visual en el eje `Y` (y/o aplica un ligero aumento de escala) durante un tiempo fijo y activa un estado `IsJumping = true` que ignora colisiones con objetos etiquetados `Obstacle\_Ground`.



\## 4. Controles del Jugador (New Input System)

\- \*\*Cambio de carril (Izquierda/Derecha):\*\* `A` / `D` y `Flecha Izquierda` / `Flecha Derecha`.

\- \*\*Frenado Táctico (Presionar):\*\* `Espacio` o `S` (duración limitada al 50 % y cooldown de 12 segundos).

\- \*\*Salto de Evasión (Presionar):\*\* `W` o `Clic Derecho`.

\- \*\*Disparo de Despeje (Presionar):\*\* `F` o `Clic Izquierdo` (con cooldown configurable).



\## 5. Reglas de Juego y Progresión Continua

\- \*\*Salud del Motor:\*\* 3 puntos de impacto. Al llegar a `0`, se dispara `Game Over`.

\- \*\*Dinero / Puntos:\*\* Recurso acumulativo que define la progresión de biomas:

&#x20; - `0 – 1.500 pts`: Centro Urbano (4 carriles).

&#x20; - `1.501 – 3.500 pts`: Condominios Residenciales (2 carriles + aparición del Control Policial).

&#x20; - `>= 3.500 pts`: Victoria (transición a escena/pantalla final).



\## 6. Arquitectura de Datos, Comunicación y UI

\- \*\*Configuración:\*\* Todo parámetro de balanceo (velocidades, duración de salto, cooldown de disparo, salud máxima, umbrales de puntaje) debe residir en \*\*ScriptableObjects\*\* (`Assets/ScriptableObjects/`).

\- \*\*Desacoplamiento:\*\* Comunicación entre sistemas mediante \*\*Eventos C# (`event Action`)\*\*. El jugador nunca referencia directamente a la UI ni al `AudioManager`.

\- \*\*Sistema de UI:\*\* Exclusivamente \*\*UI Toolkit\*\* (`.uxml` y `.uss` en `Assets/UI/`). Prohibido crear Canvas de uGUI.



\## 7. Diccionario de Tags y Estructura de Carpetas

\- \*\*Tags obligatorios:\*\* `Player`, `Obstacle\_Ground`, `Obstacle\_Solid`, `Enemy\_Destructible`, `Collectible\_Money`, `Projectile\_Player`.

\- \*\*Carpetas en `Assets/`:\*\* `Scripts/Player`, `Scripts/World`, `Scripts/Combat`, `Scripts/Core`, `Scripts/UI`, `ScriptableObjects`, `Prefabs`, `Materials`, `Models`, `Audio`, `UI`, `Settings`, `Scenes`.



\## 8. Protocolo de Trabajo para el Agente

1\. Leer este documento antes de crear o modificar scripts o escenas.

2\. Trabajar de forma atómica: modificar únicamente el alcance solicitado en el prompt actual.

3\. Tras cada cambio en C#, esperar recompilación y leer la Consola de Unity vía MCP hasta confirmar \*\*0 errores y 0 advertencias críticas\*\*.

