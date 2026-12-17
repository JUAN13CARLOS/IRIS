# Fase 4 — T04: Multijugador Autoritativo, Espectador y Ganador

## Objetivo
Garantizar una experiencia sólida para 2 jugadores (Host + Cliente) donde el Host decide canción y dificultad, ambos compiten en el mismo túnel 3D y existe transición limpia a **Modo Espectador** y pantalla de **Ganador**.

## Especificación Técnica
* **Autoridad del Host:**
  * Solo el Host modifica `IndiceCancion`, `Dificultad`, spawnea obstáculos y declara el fin de la partida.
  * Permite jugar también en solitario iniciando únicamente como Host.
* **Dinámica de 2 Jugadores en el Túnel:**
  * Ambas naves vuelan en el mismo túnel 3D (J1 Cian, J2 Magenta/Dorado) sin colisionar entre sí para no frustrar al esquivar.
  * Cada jugador ve en tiempo real las vidas y el puntaje del rival.
* **Modo Espectador:**
  * Si un jugador pierde sus `20` vidas mientras el otro sigue vivo en la canción, su nave se oculta con una explosión y `CamaraSeguimiento3D` pasa automáticamente a seguir al jugador sobreviviente hasta que termine la canción o caigan ambos.
* **Condición de Fin de Partida:**
  * Termina cuando **todos los jugadores conectados pierden sus vidas** o cuando **finaliza la canción** (bonus de supervivencia por completar el tema).
  * Ganador: último sobreviviente o mayor puntaje si ambos completan la canción.

## Pasos de Implementación
1. Implementar en `EstadoPartidaRed` el seguimiento de jugadores vivos y detección de fin de canción.
2. Añadir cambio automático de objetivo en `CamaraSeguimiento3D` al entrar en modo espectador.
3. Manejar desconexión inesperada del Cliente o Host regresando de forma segura al Lobby con mensaje claro.

## Criterios de Aceptación
- [ ] El Host controla canción y dificultad; el Cliente los ve en tiempo real sin poder alterarlos.
- [ ] Si muere un jugador, pasa a modo espectador del compañero sin cortar la partida.
- [ ] Al terminar la canción o caer ambos, los dos ven la pantalla de resultados con el ganador correcto.
