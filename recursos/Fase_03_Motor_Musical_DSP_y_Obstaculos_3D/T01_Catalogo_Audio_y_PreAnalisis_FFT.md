# Fase 3 — T01: Catálogo de Audio y Pre-Análisis FFT

## Objetivo
Gestionar las canciones integradas en `Assets/Audio/` mediante `CatalogoMusica.cs` e implementar la base matemática de transformada rápida de Fourier (Cooley-Tukey FFT) en `AnalizadorMusicalAvanzado.cs` para extraer el espectro real del audio antes de iniciar la partida.

## Especificación Técnica
* **Catálogo (`Assets/Scripts/Audio/CatalogoMusica.cs`):**
  * Referencia directa a los clips en `C:\juegosunity\iris\Assets\Audio\`:
    1. `Cool for the Summer (hardstyle remix  SUPER SLOWED).mp3`
    2. `The Offspring - The Kids Aren't Alright (Official Music Video).mp3`
  * Estructura `PistaMusical`: `string titulo`, `AudioClip clip`, `float bpmEstimado` (opcional).
  * Extensible: cualquier `.mp3`, `.wav` u `.ogg` añadido a `Assets/Audio/` puede registrarse automáticamente en el Editor.
* **Pre-Análisis FFT (`Assets/Scripts/Audio/AnalizadorMusicalAvanzado.cs`):**
  * **Requisito crítico de importación:** todos los archivos de `Assets/Audio/` deben configurarse vía `AudioImporter` con `loadType = AudioClipLoadType.DecompressOnLoad` y `preloadAudioData = true` (automatizado en `IrisSetupTool`). Con los valores por defecto (`CompressedInMemory`/`Streaming`), `clip.GetData(...)` falla o devuelve ceros.
  * Lee muestras PCM con `clip.GetData(...)` en el hilo principal (mezcla a mono si es estéreo) y luego ejecuta la FFT en **hilo secundario (`Task.Run`)** para no congelar la UI ni los *heartbeats* de Netcode.
  * Ventana FFT de `1024` muestras con ventana de *Hann* / *Blackman-Harris* y salto (*hop size*) de `512` muestras (~43 Hz/bin, 2.5x más rápida que 2048).
  * Algoritmo Cooley-Tukey iterativo en C# puro + **caché del `MapaMusical`** por `AudioClip` para que las revanchas tarden `0 ms`.

## Pasos de Implementación
1. Crear `CatalogoMusica.cs` como componente de escena o `ScriptableObject` enlazado por `IrisSetupTool`.
2. Implementar la FFT iterativa + cálculo de magnitud espectral por bin de frecuencia.
3. Calcular la curva de **Spectral Flux** (diferencia positiva frame a frame) para detectar ataques percusivos y vocales con precisión de milisegundos.

## Criterios de Aceptación
- [ ] El catálogo detecta y reproduce las 2 canciones de prueba en `Assets/Audio/`.
- [ ] El pre-análisis FFT procesa una canción completa sin congelar la UI (o en < 0.5s).
- [ ] Se genera un `MapaMusical` ordenado cronológicamente con eventos etiquetados.
