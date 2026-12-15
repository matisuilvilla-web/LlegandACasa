# SPEC_TECNICA.md — Proyecto: "Llegando a Casa"

## 1. Motor y Estándar de APIs (Estricto)

- **Versión:** Unity 6 (`6000.3.28f1`), plantilla Universal 3D (URP).
- **APIs Obligatorias:** Usar exclusivamente APIs modernas de Unity 6 (`Rigidbody.linearVelocity`, `FindFirstObjectByType`, `FindObjectsByType`). **PROHIBIDO** usar APIs deprecadas (`Rigidbody.velocity`, `FindObjectOfType`).
- **Sistema de Entrada:** **New Input System** (`UnityEngine.InputSystem`) mediante un asset `.inputactions` ubicado en `Assets/Settings/PlayerControls.inputactions` con la opción *Generate C# Class* habilitada. Prohibido usar `Input.GetKeyDown` o el Legacy Input Manager.
- **Idioma del código:** Clases, métodos, variables y nombres de archivos en **inglés** (PascalCase para clases/métodos, camelCase para variables, `_camelCase` para campos privados). Comentarios breves en español.

## 2. Modelo de Movimiento y Geometría Matemática

- **Eje de desplazamiento:** El jugador permanece fijo en **`Z = 0`**. Todos los bloques de pista, obstáculos y recolectables se desplazan hacia **`-Z`** a la velocidad dictada por el controlador global (`WorldSpeed`).
- **Frenado Táctico:** Al presionar el input (si no está frenando ni en cooldown), reduce `WorldSpeed` al `50%` (`baseWorldSpeed * 0.5f`) durante una duración limitada (`2.5 s` configurable); al finalizar regresa suavemente a la velocidad base e inicia un cooldown de `12` segundos.
- **Aviso Anticipado de Intersección (`OnIntersectionWarning`):** El sistema emite el evento `GameManager.OnIntersectionWarning(float distanceMeters)` (vía `TriggerIntersectionWarning(float distanceMeters)`) **2–3 chunks antes** (100–150 m de anticipación) de una intersección o evento crítico de velocidad, permitiendo al jugador administrar el cooldown de `12` segundos del freno táctico con margen de decisión.
- **Unidades (1 unidad = 1 metro):**
  - Ancho de carril: **`4.0f` metros**.
  - **Nivel 1 — Centro Urbano (`0` a `49.999 CLP` | 4 carriles):** Coordenadas exactas `X = -6f, -2f, +2f, +6f` (calzada de 16 m).
  - **Nivel 2 — Suburbios — En Desarrollo (`>= 50.000 CLP` | 2 carriles):** Coordenadas exactas `X = -2f, +2f` (calzada de 8 m). Si el jugador está en `-6f` o `+6f` al ocurrir la transición, se reubica suavemente a `-2f` o `+2f`.
  - Largo de bloque modular (*chunk*) de pista: **`50.0f` metros** en Z (4 bloques activos en *Object Pool*).
  - **2 intersecciones modulares:** `Chunk_Urban_Intersection_A` y `Chunk_Urban_Intersection_B` con tráfico cruzado (`CrossTrafficMover`) y aviso anticipado (`OnIntersectionWarning`, 2 chunks antes).
  - **5 patrones de encuentro con espejo en eje X:** `EncounterDirector` + `EncounterPattern` alternan 5 patrones (`Pattern_01_Warmup_1k` a `Pattern_05_RushHour_Micros`) en *Object Pool* con soporte de inversión especular en `X`.
  - Alcance del proyectil de despeje: **`30.0f` metros** hacia `+Z` (velocidad `45.0f` m/s, pool pre-instanciado de `6` proyectiles, definido en `CombatConfigSO`).
- **Cámara (`Main Camera`):** Perspectiva cenital-persecución fija calibrada en:
  - **Position:** `(0, 12.5, -11)`
  - **Rotation:** `(34, 0, 0)`
  - **Field of View (FOV):** `46°`
  - **Encuadre validado:** `JugadorPepito` ubicado en el tercio inferior (~18–20 % inferior de pantalla), ~53 m de visibilidad frontal hacia `+Z` (garantiza >35–40 m y ventana de reacción superior a 1,5 s a 20 m/s) y bordes izquierdo/derecho cerrados sobre los edificios laterales bloqueando el fondo vacío sin tapar ninguno de los 4 carriles.

## 3. Físicas y Colisiones

- **Enfoque 100% Cinemático:** `JugadorPepito` se controla exclusivamente vía `Transform` en código (interpolación suave lateral entre carriles y curva de altura/escala en el salto).
- **Componentes físicos del Jugador:** `BoxCollider` con `isTrigger = true` y `Rigidbody` con `isKinematic = true`, `useGravity = false`.
- **Salto de Evasión:** Eleva la malla visual en el eje `Y` (y/o aplica un ligero aumento de escala) durante un tiempo fijo y activa un estado `IsJumping = true` que ignora colisiones con objetos etiquetados `Obstacle_Ground` (y `HazardEntity` con `IgnoresWhenJumping = true`).

## 4. Controles del Jugador (New Input System)

- **Cambio de carril (Izquierda/Derecha):** `A` / `D` y `Flecha Izquierda` / `Flecha Derecha`.
- **Frenado Táctico (Presionar):** `Espacio` o `S` (duración limitada al 50 % y cooldown de 12 segundos).
- **Salto de Evasión (Presionar):** `W` o `Clic Derecho`.
- **Disparo de Despeje (Presionar):** `F` o `Clic Izquierdo` (cargador de `4` balas con recarga pasiva cada `3.5 s`, más cooldown entre disparos configurable en `PlayerConfigSO`).
- **Pausa / Menú (Presionar):** `Esc`.

## 5. Reglas de Juego, Economía Nivel 1 y Progresión Continua

- **Salud del Motor (`PlayerHealth` / `CombatConfigSO`):** `3` puntos de impacto (`maxHealth = 3`), con `1.0 s` de invulnerabilidad temporal tras daño no fatal (`invulnerabilityDuration = 1.0f`). Al llegar a `0`, se dispara `OnPlayerDied` -> `GameManager` activa `IsGameOver = true`, detiene `WorldSpeedController` a `0`, bloquea el control del jugador y emite `OnGameOver`.
- **Dinero (CLP) y Progresión de Niveles (`ProgressionConfig.asset`):**
  - `0 – 49.999 CLP`: **Nivel 1 — Centro Urbano** (4 carriles).
  - `>= 50.000 CLP` (`_residentialThreshold = 50000`): **Nivel 2 — Suburbios (En Desarrollo)** (2 carriles + aparición del Control Policial).
- **Economía de Billetes de Nivel 1 (CLP):**
  - **`$1.000`:** Ruta guía simple con ventana de reacción cómoda (`1 – 1,5 s`).
  - **`$5.000`:** Recompensa por encadenar una secuencia de **3 habilidades** en `0,5 – 1 s`.
  - **`$10.000`:** Ubicado en un bolsillo estrecho de **`7,5 – 8,5 m`** entre dos autos estacionados, sorteable con el freno táctico (`S` / `Espacio`) activo.
  - **`$20.000` (real):** Requiere neutralizar amenaza (`Enemy_Destructible`) + evasión/maniobra.
  - **`$20.000` (cebo):** Emboscada (`-1` vida) o trampa mortal (`InstantKill`) identificable mediante una pista visual sutil.
- **Combate y Amenazas Nivel 1 (valores base en `CombatConfigSO`):**
  - **Cargador del Jugador (`PlayerCombat`):** `4` balas máximas (`MaxAmmo = 4`) con recarga pasiva cada `3.5 s` (`AmmoRechargeInterval = 3.5f`) y pool de `6` proyectiles.
  - **Motochorro (`Enemy_Destructible`):** al impactar roba `$5.000` CLP (`defaultMotochorroSteal = 5000`) o quita `1` vida si el jugador está en `$0` CLP; al neutralizarlo otorga `$2.000` CLP (`defaultMotochorroKillReward = 2000`).
  - **Carabinero (`PolicePredictiveShooter`):** disparo predictivo diagonal **sin láser**, acompañado de alerta perimetral **`¡DISPARO!`** en el HUD y sirena policial topada a **`3.5 s`** (`PoliceSirenMaxDuration = 3.5f`).
  - **Micro RED Metropolitana:** obstáculo vehicular chileno integrado en los patrones y el tráfico urbano del Nivel 1.

## 6. Arquitectura de Datos, Comunicación y UI

- **Configuración:** Todo parámetro de balanceo (velocidades, duración de salto, cooldown de disparo, salud máxima, combate, audio, umbrales de dinero) reside en **ScriptableObjects** (`Assets/ScriptableObjects/`): `PlayerConfig.asset`, `ProgressionConfig.asset`, `CombatConfig.asset`, `AudioConfig.asset`.
- **Desacoplamiento:** Comunicación entre sistemas mediante **Eventos C# (`event Action`)**. El jugador nunca referencia directamente a la UI ni al `AudioManager`.
- **Sistema de UI:** Exclusivamente **UI Toolkit** (`Assets/UI/GameHUD.uxml`, `GameHUD.uss`, `MainPanelSettings.asset`) estilizado con **sprites Kenney** en paleta gris/rojo/azul (`Assets/UI/Sprites/`). **0 Canvas uGUI**.
- **Audio Real en Capas (`AudioManager` / `AudioConfig.asset`):** música `Assets/Audio/BGM_Level1.ogg` configurada en modo **Streaming**, motor en bucle (`SFX_EngineLoop.wav`) modulado por velocidad/freno, sirena policial limitada a `3.5 s` (`SFX_PoliceSiren.wav`) y SFX reales (`SFX_BrakeSkid`, `SFX_CarHorn`, `SFX_Damage`, `SFX_GameOver`, `SFX_IntersectionAlert`, `SFX_Jump`, `SFX_MoneyPickup`, `SFX_Shoot`, `SFX_UIError`).

## 7. Diccionario de Tags y Estructura de Carpetas

- **Tags obligatorios:** `Player`, `Obstacle_Ground`, `Obstacle_Solid`, `Enemy_Destructible`, `Collectible_Money`, `Projectile_Player`.
- **Carpetas en `Assets/`:** `Scripts/Player`, `Scripts/World`, `Scripts/Combat`, `Scripts/Core`, `Scripts/UI`, `ScriptableObjects`, `Prefabs`, `Materials`, `Models`, `Audio`, `UI`, `Settings`, `Scenes`.

## 8. Protocolo de Trabajo para el Agente

1. Leer este documento antes de crear o modificar scripts o escenas.
2. Trabajar de forma atómica: modificar únicamente el alcance solicitado en el prompt actual.
3. Tras cada cambio en C#, esperar recompilación y leer la Consola de Unity vía MCP hasta confirmar **0 errores y 0 advertencias críticas**.
