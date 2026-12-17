# Fase 1 — T01: Paquetes URP y Netcode

## Objetivo
Instalar y validar en `c:\juegosunity\iris` los paquetes oficiales de multijugador de Unity 6 necesarios para el modo 2 jugadores, manteniendo intacta la configuración URP 3D e Input System.

## Especificación Técnica
* Archivo a modificar: `C:\juegosunity\iris\Packages\manifest.json`.
* Paquetes a incorporar (compatibles con Unity `6000.6.12f1` y alineados con `Lab3`):
  * `com.unity.netcode.gameobjects`: `2.14.0`
  * `com.unity.transport`: `2.7.5`
  * `com.unity.multiplayer.playmode`: `2.0.2`
* **New Input System exclusivo (`activeInputHandler: 1`):** `iris` tiene deshabilitado el Input Manager clásico (`UnityEngine.Input` y `StandaloneInputModule` lanzan excepción en runtime). El `EventSystem` debe usar obligatoriamente `InputSystemUIInputModule`.
* **URP HDR y MSAA:** `PC_RPAsset.asset` actualmente tiene `m_SupportsHDR: 1`, `m_MSAA: 1` (desactivado) y `m_ColorGradingMode: 0` (LDR). Se debe actualizar a MSAA `4x` y `ColorGradingMode.HighDynamicRange` (`1`) para Bloom HDR + ACES limpios.
* **TextMeshPro:** `iris\Assets\TextMesh Pro` aún no está importado; copiar/importar *TMP Essential Resources* (por ejemplo desde `Lab3\Assets\TextMesh Pro` o Package Manager) para que `TMP_Text` / `TMP_InputField` no queden sin fuente.

## Pasos de Implementación
1. Leer `C:\juegosunity\iris\Packages\manifest.json`.
2. Añadir las entradas de Netcode, Transport y Multiplayer Play Mode en el bloque `"dependencies"`.
3. Importar/copiar `TextMesh Pro` (Essential Resources) en `iris\Assets\`.
4. Actualizar `PC_RPAsset.asset` (HDR Color Grading + MSAA 4x) y verificar `Mobile_RPAsset.asset` y `InputSystemUIInputModule`.

## Criterios de Aceptación
- [ ] `manifest.json` contiene `com.unity.netcode.gameobjects`, `com.unity.transport` y `com.unity.multiplayer.playmode`.
- [ ] Unity resuelve los paquetes sin errores en consola ni advertencias de incompatibilidad.
- [ ] `TextMesh Pro` está disponible, `InputSystemUIInputModule` está activo y el soporte HDR + Color Grading HDR en URP está habilitado.
