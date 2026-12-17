# NeonVortex 3D (Iris) — Multijugador 3D Rítmico con Unity 6 y Cloud Firestore

**Proyecto Parcial 2** — Videojuego arcade 3D de estética neón procedural desarrollado en **Unity 6 (`6000.6.12f1`)** con **Universal Render Pipeline (URP)**, **Netcode for GameObjects 2.x**, **Unity Transport**, análisis musical multibanda en tiempo real (**FFT + Spectral Flux**), **Firebase Authentication** y **Cloud Firestore**.

Dos jugadores compiten simultáneamente dentro del mismo túnel 3D esquivando obstáculos geométricos generados al ritmo exacto de cada *BOOM* grave, ataque vocal o agudo de la música, con conteo sincronizado `3, 2, 1, ¡YA!`, esquives cercanos (*Near-Miss*), combos `x1`–`x5`, modo espectador automático y persistencia de puntajes en la nube.

---

## 1. Tecnologías y Versiones

| Tecnología / Paquete | Versión |
| :--- | :--- |
| **Unity Editor** | `6000.6.12f1` |
| **Universal Render Pipeline (`com.unity.render-pipelines.universal`)** | `17.6.0` |
| **Netcode for GameObjects (`com.unity.netcode.gameobjects`)** | `2.14.0` |
| **Unity Transport (`com.unity.transport`)** | `2.7.5` |
| **Multiplayer Play Mode (`com.unity.multiplayer.playmode`)** | `2.0.2` |
| **Input System (`com.unity.inputsystem`)** | `1.20.1` |
| **uGUI / TextMeshPro (`com.unity.ugui`)** | `2.6.0` |
| **Firebase Unity SDK (Auth y Firestore)** | `14.2.0` |

---

## 2. Características Principales

* **Gráficos 3D Procedurales en HLSL:** 5 shaders propios para URP (`IrisTunnelGrid`, `IrisNeonObstacle`, `IrisShipHull`, `IrisHexShield`, `IrisSpaceSkybox`), mallas 3D biseladas generadas en C# con coordenadas baricéntricas HDR, curvatura espacial en GPU y cámara trasera anti-mareo.
* **Motor Musical Multibanda (`AnalizadorMusicalAvanzado`):** Pre-análisis FFT (`1024` muestras) + *Spectral Flux* en hilo secundario que separa **Graves/BOOM** (`20–180 Hz` → Cubos 3D), **Medios/Voz** (`300–3000 Hz` → Pirámides 3D) y **Agudos** (`3000–12000 Hz` → Octaedros 3D), compensando el tiempo de vuelo (*lookahead*) para impacto exacto al ritmo.
* **Multijugador 2 Jugadores:** El **Host** elige canción y dificultad; el **Cliente** visualiza la configuración en tiempo real; conteo sincronizado vía `NetworkManager.ServerTime.Time` + `PlayScheduled`; oleadas transmitidas mediante Wave RPCs + Object Pool local.
* **Base de Datos en la Nube (Firebase):** Inicio de sesión / registro con correo y contraseña, lectura directa desde servidor (`Source.Server`) y guardado no destructivo (`SetOptions.MergeAll`) en Cloud Firestore.

---

## 3. Cómo Ejecutar y Conectar Dos Instancias

1. Inicia sesión con una cuenta de Firebase (o usa **CREAR CUENTA** en la pantalla inicial).
2. En la **Ventana 1**, pulsa **CREAR SALA (HOST)**, selecciona la canción y dificultad.
3. En la **Ventana 2** (ejecutando `Builds/Windows/Iris.exe` o mediante *Multiplayer Play Mode*), deja la IP `127.0.0.1` (o la IP LAN del Host) y pulsa **UNIRSE (CLIENTE)**.
4. En el **Host**, pulsa **INICIAR PARTIDA** para comenzar el conteo `3, 2, 1, ¡YA!`.

### Controles
* **`A / D` o `Flechas Izquierda / Derecha`:** Girar alrededor del túnel 3D.
* **`Espacio`:** Turbo.
* **`Espacio + C`:** Mega Turbo (activa escudo hexagonal 3D).
* **`S` o `Flecha Abajo`:** Freno.
* **`ESC`:** Menú de Pausa local (volumen música / SFX).

---

## 4. Repositorio

* **GitHub:** [https://github.com/JUAN13CARLOS/IRIS.git](https://github.com/JUAN13CARLOS/IRIS.git)
