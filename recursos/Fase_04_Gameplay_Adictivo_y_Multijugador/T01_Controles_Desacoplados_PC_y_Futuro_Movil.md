# Fase 4 — T01: Controles Desacoplados (PC hoy, Móvil futuro)

## Objetivo
Centralizar toda la lectura de entrada en `EntradaJugador.cs` con una interfaz limpia que soporte teclado/gamepad en PC hoy y permita conectar controles táctiles o giroscopio para Play Store en el futuro sin reescribir la nave.

## Especificación Técnica
* Script: `Assets/Scripts/Gameplay/EntradaJugador.cs`.
* Propiedades expuestas:
  * `float Giro` (`-1` a `+1`)
  * `bool Turbo`
  * `bool MegaTurbo`
  * `bool Freno`
  * `bool PausaPresionada`
* Soporte actual (Unity New Input System):
  * Giro: `A / D` o `Flecha Izquierda / Flecha Derecha` (y stick izquierdo de Gamepad).
  * Turbo: `Espacio` (o botón Sur/Gatillo).
  * Mega Turbo: `Espacio + C` (o botón dedicado).
  * Freno: `S` o `Flecha Abajo`.
  * Pausa: `ESC`.
* Hooks públicos (`SetGiroTactil(float)`, `SetTurboTactil(bool)`) listos para botones en pantalla en Android.

## Pasos de Implementación
1. Crear `EntradaJugador.cs` evitando duplicar lecturas de `Keyboard.current` en `TunelNeon3D` y `NaveJugador3D`.
2. Bloquear entrada de vuelo cuando un `TMP_InputField` está enfocado (login/IP).
3. Conectar `NaveJugador3D` y `TunelNeon3D` a `EntradaJugador`.

## Criterios de Aceptación
- [ ] Ningún otro script lee `Keyboard.current` directamente para volar.
- [ ] Escribir en campos de correo o IP no mueve la nave ni activa pausa.
- [ ] La arquitectura permite añadir controles táctiles sin tocar `NaveJugador3D`.
