# Fase 1 — T03: Servicio Firebase Auth, Firestore y Ranking

## Objetivo
Implementar `ResultadosFirebaseIris.cs` para autenticación de usuarios y guardado/consulta de récords de *NeonVortex 3D (Iris)* en Firestore, sin sobrescribir ni afectar los datos del proyecto `Lab3`.

## Especificación Técnica
* Script: `Assets/Scripts/Core/ResultadosFirebaseIris.cs`.
* Autenticación (`FirebaseAuth`):
  * `IniciarSesionAsync(string correo, string clave)` con `SignInWithEmailAndPasswordAsync`.
  * `RegistrarCuentaAsync(string correo, string clave)` con `CreateUserWithEmailAndPasswordAsync` (opcional desde la UI de Login).
* Persistencia (`FirebaseFirestore`):
  * Colección: `resultados`, Documento: `{auth.CurrentUser.UserId}` (reutilizando exactamente las reglas de `Lab3`).
  * Escritura no destructiva mediante `SetAsync(datos, SetOptions.MergeAll)`.
  * Campos exclusivos de Iris:
    * `puntosIris` (int)
    * `mejorPuntajeIris` (int — solo se actualiza si supera el récord previo)
    * `comboMaxIris` (int)
    * `dificultadIris` (string)
    * `cancionIris` (string)
    * `actualizadoIrisEn` (`FieldValue.ServerTimestamp`)
  * Lectura: `CargarMejorPuntajeAsync()` con `Source.Server` usando **`documento.TryGetValue<long>("mejorPuntajeIris", out long val)`** (ya que Firestore almacena enteros como `Int64`/`long`, y los usuarios existentes de `Lab3` tienen `puntos` pero aún no `mejorPuntajeIris`; usar `GetValue<int>` directo lanzaría excepción). Si el campo no existe, retornar `null`.
  * **Hilo principal de Unity:** asegurar que las continuaciones `await` vuelvan al `SynchronizationContext` del hilo principal de Unity antes de actualizar UI o `NetworkVariable`s.

## Pasos de Implementación
1. Inicializar `FirebaseApp.CheckAndFixDependenciesAsync()`, `FirebaseAuth` y `FirebaseFirestore` con `PersistenceEnabled = false` (como en `Lab3`).
2. Implementar métodos asíncronos con manejo claro de excepciones y timeouts.
3. Escribir la lógica de comparación para preservar `mejorPuntajeIris` histórico y no tocar el campo `puntos` de `Lab3`.

## Criterios de Aceptación
- [ ] Un usuario de `Lab3` puede iniciar sesión y también se puede crear una cuenta nueva.
- [ ] Al guardar una partida de Iris, `puntos` de `Lab3` permanece intacto en Firestore.
- [ ] `mejorPuntajeIris` solo aumenta cuando se supera el récord personal.
