# Fase 6 — T01: Diseño Sonoro SFX Procedural

## Objetivo
Crear `SintetizadorSFX.cs` para generar en código efectos de sonido arcade/synthwave nítidos y reactivos sin depender de archivos externos de SFX, elevando la sensación adictiva de cada acción.

## Especificación Técnica
* Script: `Assets/Scripts/Audio/SintetizadorSFX.cs`.
* Clips generados en memoria (`AudioClip.Create`) al iniciar:
  1. **Beep Conteo (`3`, `2`, `1`):** tono senoidal/triangular limpio con envolvente rápida (`440 Hz`, `523 Hz`, `659 Hz`).
  2. **Beep `¡YA!`:** acorde/barrido ascendente brillante (`880 Hz`).
  3. **Near-Miss (*Whoosh*):** ruido filtrado con barrido rápido de tono para sensación de pasar rozando a alta velocidad.
  4. **Combo Up:** arpegio corto ascendente según nivel (`x2`..`x5`).
  5. **Turbo / Mega Turbo:** pulso grave + brillo sintético al activar.
  6. **Impacto / Daño:** explosión arcade grave con decaimiento exponencial.
  7. **Click / Hover UI:** clic futurista corto y sutil.

## Pasos de Implementación
1. Implementar generadores de ondas (senoidal, triangular, diente de sierra, ruido filtrado) con envolventes ADSR simples.
2. Exponer una API estática o singleton (`SintetizadorSFX.Instancia.ReproducirNearMiss()`, etc.) respetando el slider de volumen SFX.
3. Conectar cada evento de gameplay y UI a su SFX correspondiente.

## Criterios de Aceptación
- [ ] Todos los eventos clave (conteo `3-2-1-¡YA!`, Near-Miss, Combo, Turbo, Impacto, UI) tienen sonido propio y limpio.
- [ ] No hay saturación ni *clipping* al sonar varios efectos junto con la música.
- [ ] El volumen de SFX se controla independientemente desde el menú de Pausa.
