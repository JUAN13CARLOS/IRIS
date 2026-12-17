# Fase 2 — T01: Shaders HLSL para Túnel, Obstáculos, Nave y Skybox

## Objetivo
Programar shaders HLSL personalizados para URP que logren una estética neón de nivel comercial, con iluminación reactiva a la música, bordes baricéntricos ultra nítidos y curvatura espacial en GPU.

## Especificación Técnica
Ubicación: `Assets/Shaders/`. Todos compatibles con URP (`RenderPipeline = "UniversalPipeline"`) y con los siguientes requisitos obligatorios para evitar shaders magenta, fallos en móvil o desincronización de colisiones:
* `#pragma target 3.5` (obligatorio para derivadas `fwidth` en OpenGL ES 3.0 / Vulkan / DX11).
* `Tags { "RenderPipeline" = "UniversalPipeline" "LightMode" = "UniversalForward" }` (y `"Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox"`, `ZWrite Off Cull Off` en `IrisSpaceSkybox.shader`).
* `CBUFFER_START(UnityPerMaterial) ... CBUFFER_END` para compatibilidad con el **SRP Batcher**.
* **Curved-World + Sincronización de Colliders:** la curvatura en vértices debe calcularse con `float dz = max(0.0, positionWS.z - _IrisPlayerZ);` (con `_IrisPlayerZ = 0.0`), garantizando **desplazamiento exactamente cero en el plano del jugador (`z <= 0`)** para que la malla visual y los colliders 3D coincidan al 100% al momento del impacto. Además, expandir los `bounds` de las mallas del túnel para evitar *frustum culling* prematuro.

1. **`IrisTunnelGrid.shader`**
   * **Curved-World en Vertex Shader:** desplaza `positionWS.xy` en función de `(z * z)` usando parámetros globales `_IrisCurveX` y `_IrisCurveY`.
   * **Grilla Holográfica Procedural:** líneas longitudinales y anillos anti-aliased (`fwidth`) sin depender de texturas.
   * **Reactividad Musical:** `_IrisBassEnergy`, `_IrisVocalEnergy`, `_IrisHighEnergy` modulan la intensidad HDR de las líneas y el pulso de los anillos.
   * **Niebla de Profundidad:** mezcla suave hacia `_FogColor` (`#0A0514`) según la distancia Z.

2. **`IrisNeonObstacle.shader`**
   * **Núcleo Oscuro + Aristas Baricéntricas HDR:** usa coordenadas baricéntricas almacenadas en `TEXCOORD1` y derivadas `fwidth` para dibujar bordes neón de grosor constante en pantalla sobre un núcleo obsidiana metálico.
   * **Efecto Fresnel + Materialización:** `_SpawnProgress` (`0..1`) hace aparecer el obstáculo con un barrido de energía desde el fondo sin *popping* brusco.

3. **`IrisShipHull.shader` e `IrisHexShield.shader`**
   * `IrisShipHull.shader`: casco metálico oscuro con costuras de energía HDR (`_AccentColor`), Fresnel sutil y `_DamageFlash` para feedback de impacto.
   * `IrisHexShield.shader`: shader aditivo de campo hexagonal procedural animado para el escudo de Mega Turbo.

4. **`IrisSpaceSkybox.shader`**
   * Cielo espacial procedural con capas de estrellas y nebulosa synthwave sutil.

## Pasos de Implementación
1. Escribir los 5 archivos `.shader` en `Assets/Shaders/` usando `HLSLPROGRAM` y `Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl`.
2. Verificar que compilen correctamente en URP tanto en PC como en perfil Mobile (sin instrucciones no soportadas).
3. Exponer propiedades globales (`Shader.SetGlobalFloat` / `SetGlobalColor`) para controlar curvatura y energía musical en un solo llamado por frame.

## Criterios de Aceptación
- [ ] Los 5 shaders compilan sin errores ni advertencias en Unity 6 URP.
- [ ] Las aristas baricéntricas de los obstáculos se ven nítidas a cualquier distancia y ángulo.
- [ ] La curvatura del túnel se deforma suavemente en GPU sin recalcular vértices en CPU.
