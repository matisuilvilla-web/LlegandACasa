# Llegando a Casa

Juego arcade de acción y conducción urbana (*endless runner* táctico) ambientado en **Santiago de Chile**, desarrollado en **Unity 6 (URP)**. En el **Nivel 1 — Centro Urbano**, el jugador conduce a través de una avenida de 4 carriles esquivando tráfico, anticipando intersecciones y neutralizando amenazas para reunir `$50.000 CLP` y avanzar hacia los suburbios.

---

## Controles

| Acción | Teclado / Mouse | Detalle |
|---|---|---|
| Cambiar de carril (Izq. / Der.) | `A` / `D` (o `←` / `→`) | Desplazamiento lateral entre los 4 carriles |
| Salto de evasión | `W` o `Clic Der.` | Permite saltar obstáculos bajos (`Obstacle_Ground`) |
| Freno táctico | `S` o `Espacio` | Reduce la velocidad al `50%` durante `2.5 s` (cooldown `12 s`) |
| Disparo de despeje | `F` o `Clic Izq.` | Cargador de `4` balas con recarga pasiva cada `3.5 s` |
| Pausa / Menú | `Esc` | Pausa la partida o abre el menú de pausa |

---

## Resumen Técnico

- **Motor y Render:** Unity 6 (`6000.3.28f1`), Universal Render Pipeline (URP), cámara POV fija en `(0, 12.5, -11)`, rotación `(34°, 0°, 0°)` y FOV `46°`.
- **Entrada:** **New Input System** (`Assets/Settings/PlayerControls.inputactions`) con clase C# generada (`PlayerControls`).
- **UI:** **UI Toolkit** puro (`Assets/UI/GameHUD.uxml`, `GameHUD.uss`, `MainPanelSettings.asset`) con sprites **Kenney** en paleta gris/rojo/azul (`Assets/UI/Sprites/`) y **0 Canvas uGUI**.
- **Arquitectura y Rendimiento:**
  - **Object Pooling** para bloques de pista (`50 m`), 2 intersecciones modulares con aviso anticipado, 5 patrones de encuentro con espejo en eje `X`, y proyectiles de jugador (`6`) y enemigos.
  - **ScriptableObjects** de configuración en `Assets/ScriptableObjects/`: `PlayerConfig.asset`, `ProgressionConfig.asset`, `CombatConfig.asset`, `AudioConfig.asset`.
  - Comunicación desacoplada por **eventos C#** (`event Action`).
- **Entidades y Mecánicas del Nivel 1:**
  - **Motochorro:** roba `$5.000 CLP` al impactar (o quita `1` vida si el saldo está en `$0`); otorga `$2.000 CLP` al ser neutralizado.
  - **Carabinero:** patrulla con disparo predictivo diagonal sin láser, alerta perimetral `¡DISPARO!` en el HUD y sirena policial topada a `3.5 s`.
  - **Micro RED Metropolitana:** obstáculo vehicular urbano integrado en el tráfico y patrones del nivel.
- **Audio:** `AudioManager` con audio real en capas: `Assets/Audio/BGM_Level1.ogg` en modo **Streaming**, motor modulado y SFX (`SFX_BrakeSkid`, `SFX_CarHorn`, `SFX_Damage`, `SFX_EngineLoop`, `SFX_GameOver`, `SFX_IntersectionAlert`, `SFX_Jump`, `SFX_MoneyPickup`, `SFX_PoliceSiren`, `SFX_Shoot`, `SFX_UIError`).

---

## Cómo Abrir y Compilar

1. Abrir el proyecto en **Unity Hub** con **Unity `6000.3.28f1`**.
2. Cargar la escena principal `Assets/Scenes/SampleScene.unity`.
3. Para generar el ejecutable de **Windows x64**, usar el menú superior del Editor:
   - `Build > Build Windows x64` (definido en `Assets/Editor/BuildWindowsTool.cs`).
   - El build se exporta en `Builds/Windows/LlegandoACasa.exe` (`1920x1080`, `FullScreenWindow`).

---

## Capturas de Pantalla (`Docs/Screenshots/`)

- Menú principal con estética Kenney: [Stage4_2_KenneyMenu.png](Docs/Screenshots/Stage4_2_KenneyMenu.png)
- HUD de acción, munición y alerta perimetral: [Stage4_3_ActionHUD.png](Docs/Screenshots/Stage4_3_ActionHUD.png)
- Entidades chilenas (Micro RED, Carabinero, Motochorro): [Stage4_2_ChileanEntities.png](Docs/Screenshots/Stage4_2_ChileanEntities.png)
- HUD pulido en gameplay: [Stage4_1_HUD_Polished.png](Docs/Screenshots/Stage4_1_HUD_Polished.png)
- Pantalla de Game Over: [Stage3_4_GameOver.png](Docs/Screenshots/Stage3_4_GameOver.png)
