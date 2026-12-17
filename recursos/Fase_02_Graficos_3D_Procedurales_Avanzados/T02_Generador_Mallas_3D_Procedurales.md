# Fase 2 — T02: Generador de Mallas 3D Procedurales Biseladas

## Objetivo
Construir en código (`GeneradorMallas3D.cs`) todas las mallas 3D del juego con geometría biselada, normales calculadas y **coordenadas baricéntricas precalculadas**, evitando por completo primitivas básicas de Unity o sprites PNG.

## Especificación Técnica
* Script: `Assets/Scripts/Visuals/GeneradorMallas3D.cs` (utilidad estática reutilizable en runtime y en Editor).
* **Mallas a generar:**
  1. **NaveJugador3D (Multi-parte):**
     * Fuselaje principal aerodinámico con quilla y morro afilado.
     * Alas delta barridas hacia atrás con *winglets* inclinados.
     * Cabina facetada integrada.
     * Góndolas de propulsores gemelos traseros.
  2. **Obstáculo 1 — Cubo 3D Biselado (`CrearCuboBiselado`):**
     * Cubo con biseles en aristas y vértices desacoplados por triángulo para almacenar coordenadas baricéntricas `(1,0,0)`, `(0,1,0)`, `(0,0,1)` en `uv2` (`TEXCOORD1`), más un núcleo interior independiente.
  3. **Obstáculo 2 — Pirámide 3D Facetada (`CrearPiramideFacetada`):**
     * Pirámide estilizada de base cuadrada/octagonal con aristas marcadas y `uv2` baricéntricas.
  4. **Obstáculo 3 — Octaedro 3D Cristalino (`CrearOctaedroCristalino`):**
     * Doble octaedro concéntrico (capa exterior e interior contrarrotante) con `uv2` baricéntricas.
  5. **Segmento de Túnel 3D (`CrearSegmentoTunel`):**
     * Cilindro hexadecagonal (16 lados) abierto por los extremos con costillas estructurales y UVs limpias para `IrisTunnelGrid.shader`.

## Pasos de Implementación
1. Implementar utilidades de generación de triángulos con asignación automática de coordenadas baricéntricas por cara para `IrisNeonObstacle.shader`.
2. Implementar las 5 funciones generadoras devolviendo objetos `Mesh` con `RecalculateNormals()` y `RecalculateBounds()`.
3. **Persistencia obligatoria de mallas en disco:** antes de asignar cualquier malla procedural a un `.prefab`, guardarla como asset en `Assets/Prefabs/Meshes/*.asset` mediante `AssetDatabase.CreateAsset(...)` (`Nave.asset`, `CuboBiselado.asset`, `PiramideFacetada.asset`, `OctaedroCristalino.asset`, `SegmentoTunel.asset`). De lo contrario, Unity descarta las mallas en memoria al guardar el prefab (`Missing (Mesh)`).

## Criterios de Aceptación
- [ ] Ningún objeto del juego usa `cubo.png` ni primitivas `Cube`/`Sphere` sin biselar.
- [ ] Todas las mallas de obstáculos incluyen `uv2` baricéntricas válidas para renderizar aristas HDR.
- [ ] La nave tiene silueta 3D clara vista desde atrás con alas, cabina y doble propulsor.
