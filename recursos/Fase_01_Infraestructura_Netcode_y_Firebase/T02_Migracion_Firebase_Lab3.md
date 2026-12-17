# Fase 1 — T02: Migración de Firebase desde Lab3

## Objetivo
Reutilizar el SDK de Firebase 14.2.0 y los archivos de configuración de `C:\juegosunity\Lab3` dentro de `C:\juegosunity\iris` para habilitar Auth y Firestore sin crear un proyecto nuevo en Firebase Console ni repetir configuraciones externas.

## Especificación Técnica
* Origen (`Lab3`):
  * `C:\juegosunity\Lab3\Assets\Firebase`
  * `C:\juegosunity\Lab3\Assets\ExternalDependencyManager`
  * `C:\juegosunity\Lab3\Assets\Plugins`
  * `C:\juegosunity\Lab3\Assets\google_service\google-services.json`
  * `C:\juegosunity\Lab3\Assets\StreamingAssets\google-services-desktop.json`
* Destino (`iris`): rutas equivalentes bajo `C:\juegosunity\iris\Assets\`.
* Proyecto Firebase compartido: `lab3-arenared` (mismo `project_id`, cuentas de prueba y reglas de seguridad).

## Pasos de Implementación
1. Copiar de forma íntegra las carpetas `Firebase`, `ExternalDependencyManager`, `Plugins` y `google_service` desde `Lab3\Assets\` a `iris\Assets\`.
2. Copiar `google-services-desktop.json` a `iris\Assets\StreamingAssets\google-services-desktop.json`.
3. Verificar que no existan conflictos de `.meta` ni duplicados de DLLs nativas (`x86_64/FirebaseCppApp-14_2_0.dll`, `FirebaseCppAuth.dll`, `FirebaseCppFirestore.dll`).

## Criterios de Aceptación
- [ ] Todas las librerías de Firebase Auth y Firestore 14.2.0 están presentes en `iris\Assets\Firebase`.
- [ ] `google-services.json` y `google-services-desktop.json` están en sus rutas correctas.
- [ ] Unity compila sin errores de ensamblados ni conflictos de dependencias externas.
