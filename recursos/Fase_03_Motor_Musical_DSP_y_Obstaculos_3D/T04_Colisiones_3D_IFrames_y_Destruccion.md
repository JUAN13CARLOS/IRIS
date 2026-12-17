# Fase 3 — T04: Colisiones 3D, I-Frames y Destrucción

## Objetivo
Implementar detección de colisiones 3D precisa entre nave y obstáculos, inmunidad temporal (*i-frames*) tras cada impacto y efectos visuales/sonoros de destrucción.

## Especificación Técnica
* **Colliders 3D Reales y Separación de Triggers:**
  * Nave: `SphereCollider` / `CapsuleCollider` ajustado al casco (`isTrigger = true`, Layer `Nave`) + **`Rigidbody` (`isKinematic = true`, `useGravity = false`)** obligatorio para que Unity dispare eventos `OnTriggerEnter` de forma fiable.
  * Obstáculo: collider 3D de daño en el objeto raíz (`Layer: Obstaculo`, ligeramente menor que el borde visual para sensación *arcade* justa), y un segundo collider exterior más grande en un **GameObject hijo dedicado** (`ZonaNearMiss`, `Layer: NearMiss`) con su propio componente `DetectorNearMiss` para no confundir nunca daño con esquive cercano.
* **Invulnerabilidad (`i-frames`):**
  * Duración: `0.80s` tras recibir daño.
  * Feedback visual: parpadeo del material de la nave (`_DamageFlash`) y pausa breve del daño para evitar perder múltiples vidas con un solo obstáculo.
* **Escudo de Mega Turbo:**
  * Si el Mega Turbo está activo, el escudo hexagonal absorbe un impacto sin perder vida (rompiendo el obstáculo en partículas) o reduce el daño.

## Pasos de Implementación
1. Configurar capas de física dedicadas (`Nave`, `Obstaculo`, `NearMiss`) en `TagManager.asset` y su matriz de colisión en `Physics`.
2. Implementar `OnTriggerEnter` en `NaveJugador3D` (`IsOwner`) para respuesta instantánea al instante de chocar, notificando al servidor mediante `[Rpc(SendTo.Server)] ReportarImpactoServerRpc()` para descontar `Vidas` autoritativas y reiniciar `Combo`.
3. Instanciar explosión de chispas 3D neón y reproducir SFX de impacto + micro *screen-shake*.

## Criterios de Aceptación
- [ ] Un impacto quita exactamente 1 vida (nunca 2 o 3 por el mismo objeto).
- [ ] Durante los `0.8s` de *i-frames* la nave parpadea claramente y no recibe daño adicional.
- [ ] Las colisiones se sienten justas respecto al tamaño visual del obstáculo 3D.
