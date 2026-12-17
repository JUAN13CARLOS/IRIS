# Fase 5 — T02: Pantallas de Login, Registro y Lobby

## Objetivo
Implementar las pantallas previas al vuelo: **Inicio de Sesión / Registro con Firebase** y **Lobby Multijugador** donde el Host elige canción y dificultad y el Cliente se conecta viendo la configuración en vivo.

## Especificación Técnica
* **Pantalla 1 — Login Firebase (`PanelLogin`):**
  * `TMP_InputField` para **Correo** y **Contraseña** (compatible con cuentas de `Lab3`).
  * Botón **Iniciar Sesión** y botón **Crear Cuenta** (opcional, para nuevos jugadores).
  * Botón **Consultar Mi Récord** (muestra `mejorPuntajeIris` de Firestore).
  * Texto de estado claro con manejo de timeouts.
* **Pantalla 2 — Lobby Multijugador (`PanelLobby`):**
  * Campo **IP del Host** (por defecto `127.0.0.1`, puerto `7777`).
  * Botones **Crear Sala (Host)** y **Unirse a Sala (Cliente)**.
  * **Selector de Canción** (lista de `CatalogoMusica`: las 2 canciones de `Assets/Audio/` y las que se agreguen).
  * **Selector de Dificultad** (`FÁCIL`, `NORMAL`, `DIFÍCIL`, `MUY DIFÍCIL`).
  * **Regla de rol:** los selectores son interactivos **solo para el Host**; el **Cliente** ve en tiempo real la canción y dificultad elegidas por el Host en modo solo lectura.
  * Lista de jugadores conectados (`Jugador 1 [Host]`, `Jugador 2 [Cliente]`) y botón **INICIAR PARTIDA** (solo Host).

## Pasos de Implementación
1. Enlazar `PanelLogin` con `ResultadosFirebaseIris.cs`.
2. Enlazar `PanelLobby` con `NetworkManager`, `UnityTransport` y `EstadoPartidaRed`.
3. Suscribirse a `OnConfiguracionCambiada` para reflejar al instante en el Cliente cualquier cambio del Host.

## Criterios de Aceptación
- [ ] Login funciona con cuentas existentes de `Lab3` y permite registrar nuevas.
- [ ] Solo el Host puede cambiar canción/dificultad y pulsar Iniciar; el Cliente lo ve reflejado al instante.
- [ ] Se puede jugar tanto en solitario (solo Host) como con 2 jugadores (Host + Cliente).
