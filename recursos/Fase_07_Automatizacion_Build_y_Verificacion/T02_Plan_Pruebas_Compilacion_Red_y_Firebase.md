# Fase 7 — T02: Plan de Pruebas: Compilación, Red y Firebase

## Objetivo
Validar de extremo a extremo el juego terminado en Unity `6000.6.12f1`: compilación limpia, calidad visual 3D, sincronización musical real, multijugador 2 jugadores y persistencia segura en Firebase.

## Especificación Técnica y Batería de Pruebas

### 1. Compilación y Escena
- [ ] Compilación en Unity `6000.6.12f1` con **0 errores** en consola.
- [ ] Verificación de shaders HLSL en URP (sin errores de shader magenta ni advertencias críticas).

### 2. Pruebas Visuales y Musicales (Solo Host)
- [ ] Probar **`Cool for the Summer (hardstyle remix  SUPER SLOWED).mp3`**:
  * Conteo `3, 2, 1, ¡YA!` antes de empezar.
  * Los **Cubos 3D Neón** llegan al plano de la nave exactamente en cada *BOOM* / drop de graves.
  * El túnel pulsa con el bajo y las curvas suaves no marean.
- [ ] Probar **`The Offspring - The Kids Aren't Alright (Official Music Video).mp3`**:
  * Las **Pirámides 3D** y **Octaedros 3D** responden a los ataques vocales, gritos y ritmo rápido sin saturar ni cerrar el paso.
- [ ] Verificar Near-Miss, Combo `x1`–`x5`, Mega Turbo con escudo hexagonal e *i-frames* de `0.8s`.

### 3. Pruebas Multijugador (2 Jugadores: Host + Cliente)
- [ ] Conectar Host y Cliente (`127.0.0.1:7777` vía Multiplayer Play Mode o Build Windows + Editor).
- [ ] Confirmar que el **Host** elige canción y dificultad y el **Cliente** lo ve en vivo sin poder editarlo.
- [ ] Confirmar conteo `3-2-1-¡YA!` sincronizado, música arrancando al unísono y mismos obstáculos 3D en ambos clientes.
- [ ] Probar **Modo Espectador** cuando un jugador pierde sus 20 vidas y pantalla de **Ganador** al finalizar.

### 4. Pruebas Firebase (Reutilizando `Lab3`)
- [ ] Iniciar sesión con cuenta existente de `Lab3`.
- [ ] Guardar resultado al finalizar partida y recargar `mejorPuntajeIris`.
- [ ] Verificar que el campo `puntos` de `Lab3` en Firestore no fue alterado.

## Criterios de Aceptación
- [ ] Todas las pruebas anteriores superadas sin excepciones ni desincronizaciones.
