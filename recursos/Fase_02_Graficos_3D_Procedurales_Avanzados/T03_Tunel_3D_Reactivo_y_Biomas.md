# Fase 2 — T03: Túnel 3D Reactivo y Biomas Armónicos

## Objetivo
Implementar `TunelNeon3D.cs` para gestionar el túnel infinito en 3D real mediante *object pooling*, curvas suaves anti-mareo, biomas de color armónicos y pulso reactivo a la música.

## Especificación Técnica
* Script: `Assets/Scripts/Visuals/TunelNeon3D.cs`.
* **Pool de Segmentos:** 14 a 18 segmentos cilíndricos reciclados continuamente en el eje Z (sin instanciar ni destruir durante la partida).
* **Curvas Anti-Mareo:**
  * Oscilación senoidal de baja frecuencia (`~0.18 Hz`) y amplitud limitada aplicada globalmente mediante `Shader.SetGlobalFloat("_IrisCurveX", ...)` y `"_IrisCurveY"`.
  * Nunca realiza giros bruscos de cámara ni sacudidas continuas.
* **5 Biomas Armónicos:**
  * *Cian Cyber*, *Azul Eléctrico*, *Violeta Synthwave*, *Magenta Neón* y *Dorado Solar (Fever)*.
  * Transición interpolada suavemente con la energía de la canción.
* **Partículas Espaciales:**
  * *Speed lines* y polvo estelar sutil en los bordes del túnel que aceleran visualmente al activar Turbo o Mega Turbo.

## Pasos de Implementación
1. Inicializar el pool de segmentos usando la malla de `GeneradorMallas3D` y el material con `IrisTunnelGrid.shader`.
2. Actualizar el avance en Z según la velocidad base + multiplicador de Turbo/Freno.
3. Inyectar en GPU cada frame las energías musicales (`_IrisBassEnergy`, `_IrisVocalEnergy`, `_IrisHighEnergy`) y el color del bioma activo.

## Criterios de Aceptación
- [ ] El túnel fluye de forma continua sin costuras visibles ni tirones de GC.
- [ ] Las curvas se sienten dinámicas y envolventes sin producir mareo.
- [ ] El túnel pulsa visiblemente con los golpes graves (*BOOM*) de la canción.
