# Fase 5 — T03: HUD, Conteo 3-2-1, Pausa y Resultados

## Objetivo
Construir la interfaz durante el vuelo (conteo regresivo `3-2-1-¡YA!`, HUD de alto contraste, menú de pausa local que no rompe la red) y la pantalla final de resultados con guardado en Firebase.

## Especificación Técnica
* **Overlay Conteo (`OverlayConteo`):**
  * Texto gigante central animado: `3`, `2`, `1`, `¡YA!` + subtítulo con nombre de la canción y dificultad elegida por el Host.
* **HUD en Partida (`HUDPartida`):**
  * Barra de **Vidas** (`20 / 20`) + barra de **Energía Mega Turbo**.
  * **Puntaje actual**, indicador grande de **Combo (`x1` a `x5`)** y pop-up flotante para **Near-Miss (`+150 ESQUIVE!`)**.
  * **Barra de Progreso de Canción** en la parte superior.
  * Panel compacto del **Rival** (vidas y puntaje en vivo en modo 2 jugadores) + banner **"MODO ESPECTADOR"** si el jugador local cayó antes.
* **Pausa Local (`PanelPausa` con `ESC`):**
  * Sliders de **Volumen Música** y **Volumen SFX**, botón **Continuar** y botón **Salir al Lobby**.
  * **Nunca** congela `Time.timeScale` para no desconectar Netcode.
* **Resultados (`PanelResultados`):**
  * Anuncio de **Ganador** (o fin de canción / nave destruida).
  * Tabla comparativa: Puntaje final, Combo máximo y Near-Misses de J1 y J2.
  * Botón **Guardar Resultado en Firebase**, **Jugar de Nuevo** (Host) y **Volver al Lobby**.

## Pasos de Implementación
1. Conectar el HUD a las `NetworkVariable`s del `PlayerObject` local y del rival.
2. Implementar animación por código del conteo `3-2-1-¡YA!` y de los pop-ups de Near-Miss.
3. Enlazar el botón de guardado con `ResultadosFirebaseIris.GuardarResultadoAsync(...)` mostrando confirmación o error.

## Criterios de Aceptación
- [ ] El conteo `3, 2, 1, ¡YA!` es claro, fluido y sincronizado.
- [ ] El HUD muestra vidas, combo, energía turbo, progreso de canción y estado del rival sin tapar el centro del túnel.
- [ ] Abrir Pausa con `ESC` no desincroniza la partida ni desconecta al Cliente.
- [ ] Guardar resultado en Firebase actualiza el récord y mantiene intactos los datos de `Lab3`.
