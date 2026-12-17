# Fase 7 — T01: Herramienta de Editor IrisSetupTool

## Objetivo
Crear un constructor automático en Editor (`Assets/Editor/IrisSetupTool.cs`, inspirado en `Lab3SetupTool.cs`) que genere y enlace de forma reproducible la escena completa, materiales, mallas, prefabs de red, catálogo de audio y UI.

## Especificación Técnica
* Script: `Assets/Editor/IrisSetupTool.cs`.
* Menú de Unity: `Tools > Iris > Construir Proyecto Completo`.
* Acciones automatizadas:
  1. Generar y **guardar en disco** las mallas procedurales de `GeneradorMallas3D.cs` en `Assets/Prefabs/Meshes/*.asset` vía `AssetDatabase.CreateAsset` antes de crear los prefabs.
  2. Crear materiales URP con los shaders HLSL propios (`Mat_TunelNeon`, `Mat_NaveJ1`, `Mat_NaveJ2`, `Mat_EscudoHex`, `Mat_CuboNeon`, `Mat_PiramideNeon`, `Mat_OctaedroNeon`, `Mat_SkyboxIris`) en `Assets/Materials/`.
  3. Crear y enlazar `Assets/Settings/IrisNeonProfile.asset` al `Volume` global, y habilitar HDR Color Grading + MSAA `4x` en `PC_RPAsset.asset`.
  4. Configurar las capas de física (`Nave`, `Obstaculo`, `NearMiss`) en `TagManager.asset` y su matriz de colisión.
  5. Construir los prefabs (`NaveJugador3D.prefab` como `NetworkPrefab`, y `CuboNeon3D.prefab`, `PiramideNeon3D.prefab`, `OctaedroNeon3D.prefab` para el pool local vía Wave RPCs), registrando `NaveJugador3D.prefab` en `Assets/DefaultNetworkPrefabs.asset` y `NetworkManager`.
  6. Configurar `AudioImporter` (`DecompressOnLoad` y `preloadAudioData = true`) en todos los archivos de `Assets/Audio/` y poblar `CatalogoMusica`.
  7. Construir el `Canvas` completo (Login, Lobby, Conteo 3-2-1, HUD, Pausa, Resultados) con `InputSystemUIInputModule` en el `EventSystem` (nunca `StandaloneInputModule`) y todas sus referencias serializadas conectadas.
  8. Guardar la escena `Assets/Scenes/IrisGame.unity` y añadirla como escena principal en `EditorBuildSettings`.

## Pasos de Implementación
1. Escribir `IrisSetupTool.cs` con manejo de errores claro y creación idempotente (puede ejecutarse varias veces sin duplicar objetos).
2. Ejecutar el menú/método estático en Unity 6 y verificar que la escena quede 100% armada.

## Criterios de Aceptación
- [ ] Ejecutar `Tools > Iris > Construir Proyecto Completo` genera toda la escena `IrisGame.unity` sin errores.
- [ ] No queda ninguna referencia nula en el Inspector de `ControladorUIIris`, `NetworkManager`, `CatalogoMusica` o `GeneradorObstaculosRed3D`.
- [ ] Las 2 canciones de `Assets/Audio/` quedan automáticamente asignadas.
