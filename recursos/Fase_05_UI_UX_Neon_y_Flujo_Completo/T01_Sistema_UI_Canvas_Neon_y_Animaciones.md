# Fase 5 — T01: Sistema UI Canvas Neón y Animaciones

## Objetivo
Reemplazar el 100% de la interfaz heredada (`OnGUI()` de `NeonVortex_2D`) por un sistema `Canvas` + `TextMeshPro` moderno, escalable (`1920x1080`) y con estética neón glassmorphism.

## Especificación Técnica
* Script principal: `Assets/Scripts/UI/ControladorUIIris.cs`.
* `CanvasScaler`: `Scale With Screen Size`, referencia `1920 x 1080`, Match `0.5`.
* Estilo visual:
  * Paneles oscuros translúcidos (`#080B1AE6`) con bordes finos emisivos en Cian/Magenta.
  * Tipografía `TextMeshPro` legible, jerarquía clara de títulos y botones con feedback de hover/click.
  * Transiciones suaves con `CanvasGroup.alpha` y escala (sin bloqueos bruscos).

## Pasos de Implementación
1. Diseñar la jerarquía de paneles exclusivos (`PanelLogin`, `PanelLobby`, `OverlayConteo`, `HUDPartida`, `PanelPausa`, `PanelResultados`).
2. Implementar helpers de transición entre pantallas y actualización reactiva mediante eventos de `EstadoPartidaRed`.
3. Verificar que no exista ningún `OnGUI()` en todo el proyecto `iris`.

## Criterios de Aceptación
- [ ] Cero llamadas a `OnGUI()` en `iris`.
- [ ] La UI se escala limpiamente en `16:9`, `16:10` y resoluciones panorámicas/móviles.
- [ ] Todos los botones responden con feedback visual y sonoro.
