# Fase 4 — T02: Conteo Sincronizado 3-2-1 y Arranque Musical

## Objetivo
Implementar el flujo previo al inicio de la música con un **conteo regresivo sincronizado `3, 2, 1, ¡YA!`** para que ambos jugadores empiecen exactamente al mismo tiempo y los obstáculos aparezcan en el momento preciso.

## Especificación Técnica
* Flujo de arranque (sin enviar relojes de hardware locales por red):
  1. En el Lobby, el **Host** pulsa **INICIAR PARTIDA**.
  2. El Host cambia `EstadoActual` a `AnalizandoYConteo` y ejecuta `AnalizadorMusicalAvanzado` en `Task.Run` sobre la canción elegida.
  3. El Host calcula el instante de arranque en el reloj compartido de Netcode: `double serverStartTime = NetworkManager.ServerTime.Time + 3.2;` y envía `[Rpc(SendTo.ClientsAndHost)] IniciarConteoRpc(indiceCancion, dificultad, serverStartTime)`.
  4. Durante esos 3.2 segundos, ambos jugadores ven en pantalla **3 → 2 → 1 → ¡YA!** con animación de escala neón y pitidos ascendentes.
  5. Cada máquina convierte `serverStartTime` a su reloj de audio local (`AudioSettings.dspTime` es un reloj de hardware local y **no** puede compartirse entre PCs): `double localDspStart = AudioSettings.dspTime + Math.Max(0.05, serverStartTime - NetworkManager.ServerTime.Time);` y llama a `audioMusica.PlayScheduled(localDspStart)`.

## Pasos de Implementación
1. Implementar la corrutina/lógica de conteo basada en `NetworkManager.ServerTime.Time` (independiente de framerate y sincronizada entre Host y Cliente).
2. Sincronizar el inicio de `AudioSource` con `PlayScheduled(localDspStart)` para evitar desfases entre Host y Cliente.
3. Mostrar en el túnel el arranque de velocidad mientras ocurre el conteo `3-2-1` para generar anticipación.

## Criterios de Aceptación
- [ ] Siempre aparece el conteo **3, 2, 1, ¡YA!** antes de que empiece a sonar la canción.
- [ ] Host y Cliente arrancan la canción sincronizados sin desfase perceptible.
- [ ] El primer obstáculo llega justo con el primer golpe de la canción, nunca antes del `¡YA!`.
