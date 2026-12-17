# Fase 2 — T05: Iluminación URP y Post-Procesado Calibrado

## Objetivo
Configurar el perfil de Volume URP (`IrisNeonProfile.asset`) y la iluminación de escena para maximizar el brillo neón de los shaders sin quemar la imagen ni perjudicar la legibilidad de los obstáculos.

## Especificación Técnica
* Asset: `Assets/Settings/IrisNeonProfile.asset`.
* **Parámetros del Volume Global:**
  * **Bloom:** Threshold `1.10`, Intensity `0.85`, Scatter `0.65`, High Quality Filtering activado. (Solo brillan los colores HDR > 1.1).
  * **Tonemapping:** Mode = `ACES`.
  * **Vignette:** Color `#05020A`, Intensity `0.28`, Smoothness `0.45`.
  * **Chromatic Aberration:** Intensity `0.0` en reposo; sube hasta `0.25` solo en picos de Mega Turbo o impacto.
* **Iluminación y Niebla:**
  * `RenderSettings.fog = true`, Mode `ExponentialSquared` o `Linear` hacia `#0A0514`.
  * Luz direccional tenue fría para dar volumen a los biseles 3D de la nave y obstáculos.

## Pasos de Implementación
1. Crear `IrisNeonProfile.asset` y asignarlo a un `Volume` global en la escena.
2. Ajustar `PC_RPAsset.asset` activando `m_SupportsHDR: 1`, `ColorGradingMode.HighDynamicRange` (`m_ColorGradingMode: 1`) y **MSAA 4x** (actualmente `m_MSAA: 1` y `m_ColorGradingMode: 0`), y `Mobile_RPAsset.asset` con HDR y MSAA 2x/off.
3. Verificar contraste entre fondo, túnel, nave y obstáculos a distintas distancias.

## Criterios de Aceptación
- [ ] Los bordes neón brillan con halo limpio y sin saturación excesiva.
- [ ] Los obstáculos se distinguen perfectamente desde que aparecen en la niebla hasta que cruzan al jugador.
- [ ] Funciona correctamente tanto en `PC_RPAsset` como en `Mobile_RPAsset`.
