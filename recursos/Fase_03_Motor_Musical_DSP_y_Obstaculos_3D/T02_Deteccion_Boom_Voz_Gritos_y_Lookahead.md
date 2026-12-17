# Fase 3 — T02: Detección de BOOM, Voz/Gritos y Lookahead

## Objetivo
Separar con precisión los distintos elementos musicales de cada canción (**BOOM/graves**, **palabras/gritos/medios**, **agudos**) y compensar el tiempo de vuelo de los obstáculos para que **lleguen al jugador exactamente en el golpe o palabra**.

## Especificación Técnica
* **3 Bandas de Frecuencia:**
  1. **Banda Graves / Sub-graves (`20 – 180 Hz`) — "BOOM" / Bombo / Drops:**
     * Dispara patrones de **Cubo 3D Neón** + pulso fuerte en el túnel.
  2. **Banda Medios / Rango Vocal (`300 – 3000 Hz`) — Gritos, palabras y ataque del cantante:**
     * Dispara patrones de **Pirámide 3D Neón** (espirales o puertas rítmicas).
  3. **Banda Agudos (`3000 – 12000 Hz`) — Hi-hats, platillos y synths rápidos:**
     * Dispara patrones ágiles de **Octaedro 3D Neón**.
* **Peak-Picking Adaptativo:**
  * Umbral dinámico basado en media móvil local + desviación (`umbral = mediaLocal * factorDificultad`).
  * Control de enfriamiento (*cooldown*) por banda según dificultad (`FACIL`, `NORMAL`, `DIFICIL`, `MUY DIFICIL`) para evitar saturación en canciones muy densas (como *The Offspring* o *Hardstyle*).
* **Compensación de Tiempo de Vuelo (Lookahead):**
  * `tiempoVuelo = (distanciaSpawnZ - zJugador) / velocidadObstaculo`.
  * El Host emite el evento cuando `tiempoCancionActual >= evento.tiempo - tiempoVuelo`.
* **Reactividad en Vivo:**
  * `AudioSource.GetSpectrumData` alimenta cada frame `_IrisBassEnergy`, `_IrisVocalEnergy` y `_IrisHighEnergy` para los shaders.

## Pasos de Implementación
1. Definir la estructura `EventoMusical { float tiempo; BandaMusical banda; float intensidad; }`.
2. Implementar la detección de picos por banda con umbral adaptativo y fusión de eventos simultáneos.
3. Conectar el reloj de `AudioSettings.dspTime` para disparar los spawns con `tiempoVuelo` exacto.

## Criterios de Aceptación
- [ ] Al sonar un *BOOM* en el remix hardstyle, un Cubo 3D cruza la posición de la nave en ese instante exacto.
- [ ] Al entrar la voz o un grito en *The Kids Aren't Alright*, las Pirámides 3D responden al fraseo vocal.
- [ ] Si se prueba sin clip asignado, existe un respaldo rítmico por BPM para nunca bloquear el juego.
