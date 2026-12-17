# Fase 1 — T04: Arquitectura de Carpetas y Máquina de Estados en Red

## Objetivo
Establecer la estructura modular de carpetas de `iris` e implementar `EstadoPartidaRed.cs` para coordinar el flujo completo de partida entre Host y Cliente **sin usar nunca `Time.timeScale = 0f`**.

## Especificación Técnica
* Carpetas bajo `C:\juegosunity\iris\Assets\`:
  * `Scripts/Core`, `Scripts/Network`, `Scripts/Audio`, `Scripts/Gameplay`, `Scripts/Visuals`, `Scripts/UI`
  * `Shaders`, `Materials`, `Prefabs`, `Editor`, `Scenes`
* Script: `Assets/Scripts/Network/EstadoPartidaRed.cs` (`NetworkBehaviour`).
* Enum `EstadoJuego`: `EsperandoEnLobby`, `AnalizandoYConteo`, `Jugando`, `Finalizada`.
* `NetworkVariable<EstadoJuego> EstadoActual` (`NetworkVariableWritePermission.Server`, `NetworkVariableReadPermission.Everyone`).
* `NetworkVariable<int> IndiceCancion` y `NetworkVariable<int> Dificultad` (0=Fácil, 1=Normal, 2=Difícil, 3=Muy Difícil — escritura Server).
* `NetworkVariable<int> SemillaAleatoria` para reproducibilidad visual/patrones (escritura Server).
* **Permisos explícitos en `NaveJugador3D`:** estado de movimiento/visual (`Angulo`, `Turbo`, `MegaTurbo`) con `NetworkVariableWritePermission.Owner`; estado autoritativo de partida (`Vidas`, `Puntaje`, `Combo`) con `NetworkVariableWritePermission.Server` actualizado mediante `[Rpc(SendTo.Server)]`.

## Pasos de Implementación
1. Crear todas las carpetas del proyecto bajo `Assets/`.
2. Implementar `EstadoPartidaRed.cs` con eventos C# (`OnEstadoCambiado`, `OnConfiguracionCambiada`, `OnConteoActualizado`) para desacoplar la UI y el gameplay.
3. Exponer métodos usando la sintaxis moderna de **Netcode for GameObjects 2.x**: `[Rpc(SendTo.Server)]` y `[Rpc(SendTo.ClientsAndHost)]` (nunca los atributos obsoletos `[ServerRpc]` / `[ClientRpc]` de NGO 1.x) para cambiar canción, dificultad, iniciar conteo y finalizar partida.

## Criterios de Aceptación
- [ ] Estructura de carpetas limpia y ordenada.
- [ ] Al cambiar canción o dificultad en el Host, el Cliente recibe el cambio en tiempo real.
- [ ] Ningún script de menú o pausa modifica `Time.timeScale`, manteniendo estable la conexión Netcode.
