# Fase 3 — T03: Obstáculos 3D Neón y Patrones Justos

## Objetivo
Implementar los 3 prefabs de obstáculos 3D neón (`CuboNeon3D`, `PiramideNeon3D`, `OctaedroNeon3D`) y el generador de patrones musicales (`GeneradorObstaculosRed3D.cs`) garantizando **siempre un corredor de escape justo**.

## Especificación Técnica
* **Scripts:**
  * `Assets/Scripts/Gameplay/Obstaculo3D.cs` (controlado por pool local determinista)
  * `Assets/Scripts/Network/GeneradorObstaculosRed3D.cs` (`NetworkBehaviour`)
* **Arquitectura de Red sin Jitter ni Saturación (Wave RPCs + Pool Local):**
  * En lugar de spawnear cada obstáculo como `NetworkObject` con `NetworkTransform` (lo que saturaría el ancho de banda con ~15 spawns/seg en canciones rápidas), el Host envía un **Wave RPC compacto** (~28 bytes): `[Rpc(SendTo.ClientsAndHost)] SpawnOleadaRpc(byte tipo, byte patron, float anguloBase, float velocidad, float velAngular, float escala, double serverSpawnTime)`.
  * Tanto Host como Cliente extraen los obstáculos de su **Object Pool local** y calculan su posición exacta determinista usando `(NetworkManager.ServerTime.Time - serverSpawnTime)`. Resultado: **cero jitter de red**, 100% paridad visual y mínimo consumo de ancho de banda.
* **3 Obstáculos 3D Puros (Cero PNGs):**
  1. **Cubo 3D Neón:** malla biselada + núcleo interior pulsante, rotación pesada, color neón violeta/rojo en *BOOMs*.
  2. **Pirámide 3D Neón:** tetraedro/pirámide facetada rotando sobre su eje, color neón magenta/naranja en ataques vocales.
  3. **Octaedro 3D Neón:** doble octaedro cristalino contrarrotante, color neón cian/eléctrico en agudos.
* **Librería de Patrones Musicales:**
  * *Puerta (Gate):* 2–3 obstáculos dejando un arco libre amplio.
  * *Espiral:* secuencia rápida guiando el giro en una dirección.
  * *Anillo Parcial:* aro de obstáculos con hueco garantizado de al menos `75°–110°` según dificultad.
  * *Onda Alternada:* izquierda-derecha sincronizada con el compás.
* **Movimiento Curved-World:**
  * Posición lógica en `(angulo, radioOrbita, z)` sincronizada; el shader o transform aplica la misma curvatura del túnel para coherencia visual total.

## Pasos de Implementación
1. Crear `ObstaculoRed3D.cs` con `NetworkVariable` para ángulo inicial, velocidad, velocidad angular y tipo de escala.
2. Implementar `GeneradorObstaculosRed3D.cs` solo-servidor para consumir el `MapaMusical` y spawnear `NetworkObject`s desde pool o prefabs registrados.
3. Validar que ningún patrón cierre el 360° del túnel (siempre existe ruta de escape).

## Criterios de Aceptación
- [ ] Los 3 obstáculos son mallas 3D neón reales sin ningún sprite 2D ni PNG.
- [ ] Todos los patrones son esquivables con la velocidad de giro de la nave en todas las dificultades.
- [ ] Host y Cliente ven los mismos obstáculos en las mismas posiciones y ángulos.
