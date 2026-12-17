# Fase 2 — T04: Nave 3D, Cámara Anti-Mareo y VFX

## Objetivo
Implementar `NaveJugador3D.cs` y `CamaraSeguimiento3D.cs` para que el control de la nave se sienta preciso, fluido y visualmente espectacular tanto en solo como en 2 jugadores.

## Especificación Técnica
* **Nave (`Assets/Scripts/Gameplay/NaveJugador3D.cs` — `NetworkBehaviour`):**
  * Órbita suave sobre el radio interior del túnel (`radioOrbita ~ 4.1f`) controlada por ángulo sincronizado.
  * Inclinación (*banking*) lateral suave al girar + micro flotación orgánica.
  * **Iluminación dinámica:** `PointLight` de color neón acoplada a la nave que ilumina las paredes cercanas del túnel 3D.
  * **VFX:** conos de plasma aditivos en los 2 propulsores (escala reactiva a Turbo/Freno), `TrailRenderer` HDR en ambas puntas de las alas, sistema de partículas de plasma y escudo hexagonal 3D (`IrisHexShield.shader`) en Mega Turbo.
  * **Identidad Multijugador:** Jugador 1 en **Cian (`#00F5FF`)** y Jugador 2 en **Magenta/Dorado (`#FF2A9D`)**.
* **Cámara (`Assets/Scripts/Visuals/CamaraSeguimiento3D.cs`):**
  * Seguimiento trasero con `Vector3.SmoothDamp` y `Quaternion.Slerp`.
  * *Roll* de cámara muy sutil (máx. 8°–10°) para acompañar sin marear.
  * Cambio gradual de FOV (`62°` normal → `72°` Turbo → `78°` Mega Turbo).
  * *Micro screen-shake* amortiguado de `0.2s` solo al recibir daño.

## Pasos de Implementación
1. Construir la jerarquía de la nave 3D (casco, cabina, propulsores, trails, luz, escudo).
2. Sincronizar ángulo orbital, estado de turbo/mega-turbo, vidas, puntaje y combo mediante `NetworkVariable`.
3. Conectar `CamaraSeguimiento3D` automáticamente al `PlayerObject` local (o al compañero en modo espectador).

## Criterios de Aceptación
- [ ] La nave se controla con respuesta inmediata e inclinación realista.
- [ ] La luz de la nave refleja sobre las paredes del túnel 3D.
- [ ] La cámara se siente cinematográfica y cómoda durante partidas completas sin causar fatiga visual.
