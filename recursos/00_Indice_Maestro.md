# NeonVortex 3D (Iris) — Índice Maestro del Proyecto

**Proyecto:** `c:\juegosunity\iris`  
**Motor:** Unity 6 (`6000.6.12f1`) — Universal Render Pipeline (URP 3D)  
**Alcance:** Reconstrucción total desde cero de *NeonVortex* en **3D real**, con gráficos procedurales avanzados hechos en código (shaders HLSL, mallas biseladas con coordenadas baricéntricas, *curved-world* sin mareo, Bloom HDR calibrado), motor musical multibanda con anticipación de vuelo (para que los obstáculos lleguen justo en cada *BOOM*, grito o palabra), multijugador para **2 jugadores** con Netcode for GameObjects (Host elige canción y dificultad, conteo regresivo sincronizado `3, 2, 1, ¡YA!`) y persistencia en **Firebase** reutilizando de forma segura `Lab3`.

---

## 1. Visión y Pilares de Calidad

1. **Gráficos de Excelencia en Código (Zero-PNG, Zero-Primitivas Simples):**
   * Shaders HLSL propios para URP: túnel con curvatura en vértices y grilla holográfica reactiva al audio, obstáculos con núcleo oscuro y aristas HDR baricéntricas ultra nítidas, casco metálico de nave con costuras de energía y escudo hexagonal procedural.
   * Mallas 3D procedurales biseladas en C# (`GeneradorMallas3D.cs`) para nave, túnel y los 3 obstáculos (Cubo, Pirámide y Octaedro).
   * Confort visual: curvas suaves de baja frecuencia, cámara `SmoothDamp` y FOV acotado para enamorar visualmente **sin marear**.
2. **Sincronización Musical Real (El Corazón del Juego):**
   * Pre-análisis offline mediante FFT + *Spectral Flux* en 3 bandas (**Graves/BOOM**, **Medios/Voz-Gritos**, **Agudos/Synths**).
   * Compensación exacta de tiempo de vuelo (`tiempoVuelo = distanciaSpawnZ / velocidad`) para que el obstáculo cruce al jugador en el instante exacto del golpe o palabra.
3. **Gameplay Adictivo (Listo para escalar a Play Store a futuro):**
   * Conteo `3, 2, 1, ¡YA!` sincronizado por `dspTime`.
   * Mecánica de **Near-Miss (Esquive Cercano)**, **Multiplicador de Combo (`x1` a `x5`)**, barra de energía Turbo/Mega Turbo y modo espectador en 2 jugadores.
4. **Multijugador 2 Jugadores + Firebase Seguro:**
   * Host autoritativo en canción, dificultad y generación de obstáculos; Cliente con espejo en vivo.
   * Reutilización de `Lab3` (`lab3-arenared`) con `SetOptions.MergeAll` en campos propios de Iris.
   * Arquitectura técnica validada para Unity 6 (`6000.6.12f1`) + URP `17.6.0`: RPCs modernos de NGO 2.x (`[Rpc(SendTo.Server)]` / `[Rpc(SendTo.ClientsAndHost)]`), audio sincronizado vía `NetworkManager.ServerTime` + `PlayScheduled`, pooling local de obstáculos mediante Wave RPCs, pre-análisis FFT con `DecompressOnLoad` en `Task.Run` y lectura segura `TryGetValue<long>` en Firestore.

---

## 2. Auditoría: Qué estaba mal en `NeonVortex_2D` y cómo se corrige en `iris`

| Fallo en `NeonVortex_2D` | Causa raíz en 2D | Solución en `iris` (3D) |
| :--- | :--- | :--- |
| **Detección musical imprecisa y desfasada** | `ObstaculosPorMusica` usaba `GetOutputData` (energía RMS plana sin separar frecuencias) y spawneaba *después* de oír el golpe, llegando tarde al jugador. | **Pre-análisis FFT + Spectral Flux en 3 bandas** (`20–180 Hz` BOOM, `300–3000 Hz` Voz/Gritos, `3000–12000 Hz` Agudos) + **Lookahead** por tiempo de vuelo para impacto exacto al ritmo. |
| **Hack `intervaloPatrones = 9999f`** | El generador dependía de un temporizador roto silenciado con `9999f`. | Generador dirigido por eventos de un `MapaMusical` determinista (con respaldo por BPM si faltara audio). |
| **Proyección 2D falsa y cubo PNG (`cubo.png`)** | `TunelNeon2D` proyectaba vértices 2D y `ObstaculosJefe4` usaba un `SpriteRenderer` plano. | Escena **3D real URP** con shaders HLSL, mallas biseladas procedurales y **3 obstáculos 3D puros** (Cubo, Pirámide, Octaedro). **Cero PNGs.** |
| **`Time.timeScale = 0f` en menú y pausa** | Congelaba el reloj global, incompatible con Netcode y multijugador en tiempo real. | Máquina de estados en red (`EstadoPartidaRed.cs`) sin congelar `Time.timeScale`. |
| **UI heredada con `OnGUI()`** | Difícil de estilizar, no responsiva y poco profesional. | `Canvas` + `TextMeshPro` (`1920x1080`) con estética neón glassmorphism. |
| **Colisiones aproximadas sin inmunidad** | Chequeo de distancia 2D simple que podía quitar varias vidas en un solo roce. | Colliders 3D reales + **0.8s de i-frames** + feedback de escudo/chispas. |
| **Código acoplado y obsoleto** | `FindObjectOfType` obsoleto y lectura directa de teclado repartida en múltiples scripts. | Referencias limpias, `FindObjectsByType` e interfaz `EntradaJugador.cs` desacoplada para PC hoy y táctil mañana. |

---

## 3. Estructura de Fases y Tareas

### [Fase 1 — Infraestructura, Netcode y Firebase](file:///C:/juegosunity/iris/recursos/Fase_01_Infraestructura_Netcode_y_Firebase)
* [T01 — Paquetes URP y Netcode](file:///C:/juegosunity/iris/recursos/Fase_01_Infraestructura_Netcode_y_Firebase/T01_Paquetes_URP_y_Netcode.md)
* [T02 — Migración de Firebase desde Lab3](file:///C:/juegosunity/iris/recursos/Fase_01_Infraestructura_Netcode_y_Firebase/T02_Migracion_Firebase_Lab3.md)
* [T03 — Servicio Firebase Auth, Firestore y Ranking](file:///C:/juegosunity/iris/recursos/Fase_01_Infraestructura_Netcode_y_Firebase/T03_Servicio_Firebase_Auth_Firestore_y_Ranking.md)
* [T04 — Arquitectura de Carpetas y Máquina de Estados en Red](file:///C:/juegosunity/iris/recursos/Fase_01_Infraestructura_Netcode_y_Firebase/T04_Arquitectura_y_Maquina_Estados_Red.md)

### [Fase 2 — Gráficos 3D Procedurales Avanzados](file:///C:/juegosunity/iris/recursos/Fase_02_Graficos_3D_Procedurales_Avanzados)
* [T01 — Shaders HLSL para Túnel, Obstáculos, Nave y Skybox](file:///C:/juegosunity/iris/recursos/Fase_02_Graficos_3D_Procedurales_Avanzados/T01_Shaders_HLSL_Tunel_Obstaculos_y_Nave.md)
* [T02 — Generador de Mallas 3D Procedurales Biseladas](file:///C:/juegosunity/iris/recursos/Fase_02_Graficos_3D_Procedurales_Avanzados/T02_Generador_Mallas_3D_Procedurales.md)
* [T03 — Túnel 3D Reactivo y Biomas Armónicos](file:///C:/juegosunity/iris/recursos/Fase_02_Graficos_3D_Procedurales_Avanzados/T03_Tunel_3D_Reactivo_y_Biomas.md)
* [T04 — Nave 3D, Cámara Anti-Mareo y VFX](file:///C:/juegosunity/iris/recursos/Fase_02_Graficos_3D_Procedurales_Avanzados/T04_Nave_3D_Camara_AntiMareo_y_VFX.md)
* [T05 — Iluminación URP y Post-Procesado Calibrado](file:///C:/juegosunity/iris/recursos/Fase_02_Graficos_3D_Procedurales_Avanzados/T05_Iluminacion_URP_y_PostProcesado.md)

### [Fase 3 — Motor Musical DSP y Obstáculos 3D](file:///C:/juegosunity/iris/recursos/Fase_03_Motor_Musical_DSP_y_Obstaculos_3D)
* [T01 — Catálogo de Audio y Pre-Análisis FFT](file:///C:/juegosunity/iris/recursos/Fase_03_Motor_Musical_DSP_y_Obstaculos_3D/T01_Catalogo_Audio_y_PreAnalisis_FFT.md)
* [T02 — Detección de BOOM, Voz/Gritos y Lookahead](file:///C:/juegosunity/iris/recursos/Fase_03_Motor_Musical_DSP_y_Obstaculos_3D/T02_Deteccion_Boom_Voz_Gritos_y_Lookahead.md)
* [T03 — Obstáculos 3D Neón y Patrones Justos](file:///C:/juegosunity/iris/recursos/Fase_03_Motor_Musical_DSP_y_Obstaculos_3D/T03_Obstaculos_3D_Neon_y_Patrones_Justos.md)
* [T04 — Colisiones 3D, I-Frames y Destrucción](file:///C:/juegosunity/iris/recursos/Fase_03_Motor_Musical_DSP_y_Obstaculos_3D/T04_Colisiones_3D_IFrames_y_Destruccion.md)

### [Fase 4 — Gameplay Adictivo y Multijugador](file:///C:/juegosunity/iris/recursos/Fase_04_Gameplay_Adictivo_y_Multijugador)
* [T01 — Controles Desacoplados (PC hoy, Móvil futuro)](file:///C:/juegosunity/iris/recursos/Fase_04_Gameplay_Adictivo_y_Multijugador/T01_Controles_Desacoplados_PC_y_Futuro_Movil.md)
* [T02 — Conteo Sincronizado 3-2-1 y Arranque Musical](file:///C:/juegosunity/iris/recursos/Fase_04_Gameplay_Adictivo_y_Multijugador/T02_Conteo_Sincronizado_3_2_1_y_Arranque_Musical.md)
* [T03 — Mecánicas Adictivas: Combos, Near-Miss y Turbo](file:///C:/juegosunity/iris/recursos/Fase_04_Gameplay_Adictivo_y_Multijugador/T03_Mecanicas_Adictivas_Combos_NearMiss_y_Turbo.md)
* [T04 — Multijugador Autoritativo, Espectador y Ganador](file:///C:/juegosunity/iris/recursos/Fase_04_Gameplay_Adictivo_y_Multijugador/T04_Multijugador_Autoritativo_Espectador_y_Ganador.md)

### [Fase 5 — UI/UX Neón y Flujo Completo](file:///C:/juegosunity/iris/recursos/Fase_05_UI_UX_Neon_y_Flujo_Completo)
* [T01 — Sistema UI Canvas Neón y Animaciones](file:///C:/juegosunity/iris/recursos/Fase_05_UI_UX_Neon_y_Flujo_Completo/T01_Sistema_UI_Canvas_Neon_y_Animaciones.md)
* [T02 — Pantallas de Login, Registro y Lobby](file:///C:/juegosunity/iris/recursos/Fase_05_UI_UX_Neon_y_Flujo_Completo/T02_Pantallas_Login_Registro_y_Lobby.md)
* [T03 — HUD, Conteo 3-2-1, Pausa y Resultados](file:///C:/juegosunity/iris/recursos/Fase_05_UI_UX_Neon_y_Flujo_Completo/T03_HUD_Conteo_Pausa_y_Resultados.md)

### [Fase 6 — Audio SFX, Pulido y Rendimiento](file:///C:/juegosunity/iris/recursos/Fase_06_Audio_SFX_Pulido_y_Rendimiento)
* [T01 — Diseño Sonoro SFX Procedural](file:///C:/juegosunity/iris/recursos/Fase_06_Audio_SFX_Pulido_y_Rendimiento/T01_Diseno_Sonoro_SFX_Procedural.md)
* [T02 — Optimización, Pooling y Base Play Store](file:///C:/juegosunity/iris/recursos/Fase_06_Audio_SFX_Pulido_y_Rendimiento/T02_Optimizacion_Pooling_y_Base_PlayStore.md)

### [Fase 7 — Automatización, Build y Verificación](file:///C:/juegosunity/iris/recursos/Fase_07_Automatizacion_Build_y_Verificacion)
* [T01 — Herramienta de Editor IrisSetupTool](file:///C:/juegosunity/iris/recursos/Fase_07_Automatizacion_Build_y_Verificacion/T01_Herramienta_Editor_IrisSetupTool.md)
* [T02 — Plan de Pruebas: Compilación, Red y Firebase](file:///C:/juegosunity/iris/recursos/Fase_07_Automatizacion_Build_y_Verificacion/T02_Plan_Pruebas_Compilacion_Red_y_Firebase.md)
