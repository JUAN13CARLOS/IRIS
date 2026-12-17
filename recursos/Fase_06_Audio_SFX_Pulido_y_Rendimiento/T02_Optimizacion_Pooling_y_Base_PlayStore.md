# Fase 6 — T02: Optimización, Pooling y Base Play Store

## Objetivo
Asegurar un rendimiento fluido a 60+ FPS sin tirones (*GC spikes*) mediante pooling de objetos, bucles sin asignaciones de memoria y configuración preparada para portar el proyecto a **Android / Play Store** en el futuro.

## Especificación Técnica
* **Object Pooling:**
  * Segmentos del túnel 3D (`TunelNeon3D`) pre-instanciados al inicio.
  * Partículas/explosiones de impacto y chispas de Near-Miss recicladas desde pool.
  * Pool o reciclaje ordenado de obstáculos en red (`NetworkObject` / `NetworkObjectPool` si aplica) para evitar picos de CPU en canciones rápidas.
* **Zero-Allocation en `Update`:**
  * Reutilizar arrays de espectro (`float[512]`), `StringBuilder` en UI y caches de componentes (cero `FindObjectOfType` o `GetComponent` repetidos en `Update`).
* **Preparación futura Play Store:**
  * Compatibilidad de todos los shaders HLSL con **OpenGL ES 3.0 / Vulkan** (sin *Geometry Shaders* ni características exclusivas de DirectX11).
  * `Mobile_RPAsset` con Bloom HDR compatible y `EntradaJugador.cs` listo para recibir botones táctiles.

## Pasos de Implementación
1. Auditar todos los `Update()` de gameplay, túnel y analizador para eliminar asignaciones dinámicas (`new`, LINQ en cada frame, concatenación de strings).
2. Configurar pooling de efectos visuales y segmentos de túnel.
3. Validar que los shaders HLSL no usen instrucciones incompatibles con móviles.

## Criterios de Aceptación
- [ ] Cero `FindObjectOfType` en todo el proyecto.
- [ ] Sin tirones de *Garbage Collector* durante oleadas intensas de obstáculos.
- [ ] Shaders y pipeline URP listos tanto para PC como para futuro build Android.
