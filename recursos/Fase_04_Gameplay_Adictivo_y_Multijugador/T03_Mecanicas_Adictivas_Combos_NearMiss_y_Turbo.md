# Fase 4 — T03: Mecánicas Adictivas: Combos, Near-Miss y Turbo

## Objetivo
Incorporar mecánicas de riesgo-recompensa que hagan que el juego sea altamente rejugable y adictivo: **Esquive Cercano (Near-Miss)**, **Multiplicador de Combo (`x1` a `x5`)**, **Modo Fever** y gestión estratégica de **Turbo / Mega Turbo**.

## Especificación Técnica
* **Near-Miss (Esquive Cercano):**
  * Cada obstáculo tiene una zona trigger exterior (`radio ~ 1.45x` del collider de daño).
  * Si la nave entra en esa zona y sale sin recibir daño cuando el obstáculo pasa atrás de Z:
    * Otorga `+150 * multiplicador` puntos.
    * Recarga energía de Turbo/Mega Turbo (`+15%`).
    * Dispara pop-up en HUD (`¡ESQUIVE +300!`), chispas laterales y sonido *whoosh*.
* **Multiplicador de Combo (`x1` a `x5`):**
  * Sube cada `2` esquives cercanos o cada `10s` de supervivencia limpia sin daño.
  * Al llegar a `x5` activa un aura visual **FEVER** más brillante en los propulsores y túnel.
  * Se reinicia a `x1` al recibir daño.
* **Turbo y Mega Turbo:**
  * Turbo normal (`Espacio`): duplica velocidad de avance/giro y da `1.5x` puntaje por supervivencia.
  * Mega Turbo (`Espacio + C`): consume barra de energía (recargada por tiempo y Near-Misses), activa el escudo hexagonal 3D y da `2.5x` puntaje.

## Pasos de Implementación
1. Añadir detector de Near-Miss en `NaveJugador3D` / `ObstaculoRed3D` evitando contar el mismo obstáculo dos veces.
2. Implementar cálculo de puntaje, combo máximo y energía de Turbo en `NaveJugador3D` con `NetworkVariable`s.
3. Conectar eventos de Near-Miss y Combo Up con SFX y pop-ups del HUD.

## Criterios de Aceptación
- [ ] Pasar rozando un obstáculo sin chocar da puntos extra, carga turbo y suena el *whoosh*.
- [ ] El multiplicador sube hasta `x5` y vuelve a `x1` al chocar.
- [ ] El juego premia activamente jugar agresivo con Turbo y esquives cercanos.
