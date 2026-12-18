\# APPCHECK — Estado del Proyecto



\*\*Última actualización:\*\* 06 de Noviembre de 2026, 23:00 hrs

\*\*Estado global:\*\* 🟢 MVP end-to-end funcional en local. Listo para deploy a VPS.

\*\*Hito actual:\*\* Reconocimiento facial con IA real (FaceONNX) validado con 16/16 pruebas.



\---



\## 1. ¿Qué es Appcheck?



Sistema de control de asistencia (reloj checador) que usa el \*\*celular del empleado como kiosko de lectura\*\*. Evita gastar en dispositivos biométricos dedicados aprovechando los celulares que ya tiene la empresa o el personal.



\### Componentes del ecosistema



| Componente | Tecnología | Dominio |

|------------|------------|---------|

| \*\*API\*\* | .NET 10 + SQL Server + EF Core | `https://api.appcheck.com.mx` |

| \*\*Admin\*\* | Flutter Web | `https://admin.appcheck.com.mx` |

| \*\*Kiosko\*\* | Flutter (Android APK) | Distribución directa |



\### Repositorios GitHub

\- API: https://github.com/rfvaldezv/Appcheck-API

\- Kiosko: https://github.com/rfvaldezv/Appcheck-Kiosko

\- Admin: https://github.com/rfvaldezv/Appcheck-Admin



\---



\## 2. Estado de los repos



| Repo | Rama | Último commit | Estado |

|------|------|---------------|--------|

| \*\*`Appcheck-API`\*\* | `main` | `3bf29de` — feat: reconocimiento facial con IA real | ✅ Sincronizado |

| \*\*`Appcheck-Kiosko`\*\* | `main` | `30f8afc` — fix: nombres canonicos + compresion | ✅ Sincronizado |

| \*\*`Appcheck-Admin`\*\* | `main` | `2696fd0` — fix: timeout de 120s | ✅ Sincronizado |



\---



\## 3. 🏆 HITO — Reconocimiento Facial con IA Real (06/Nov/2026)



\### ✅ Completado en esta sesión



\#### 3.1 Pipeline de reconocimiento facial (API .NET 10)

\- \*\*Detector:\*\* YOLOv5s-face (`yolov5s-face.onnx`, 30 MB) con `FaceDetectorModel.Yolov5`

\- \*\*Alineación:\*\* `Face5Landmarks.RotationAngle` + `FaceProcessingExtensions.Align()`

\- \*\*Embeddings:\*\* `recognition\_resnet27.onnx` (127 MB), input `"input"` 128x128, output 512D

\- \*\*Normalización:\*\* L2 (norma = 1.0)

\- \*\*Métrica:\*\* Coseno escalado `(dot + 1) / 2 \* 100`

\- \*\*Umbral producción:\*\* 70%

\- \*\*Tiempo por foto:\*\* 130-190 ms



\#### 3.2 Defensa en profundidad (EmployeeController)

\- Lista canónica `MetodosValidos = \[PIN, QR, PIN+Rostro, QR+Rostro, Rostro]`

\- Validación al alta y edición de empleados

\- Si la foto no detecta rostro → `400 Bad Request` (antes guardaba null silencioso)

\- Response incluye `tieneRostro` para verificar registro exitoso



\#### 3.3 Fix de nombres canónicos (Kiosko Flutter)

\- \*\*Bug crítico:\*\* `pin\_screen.dart` usaba `'PIN+Facial'` y `'Facial'` (no canónicos)

&#x20; - La API devuelve `'PIN+Rostro'` → el empleado se quedaba atorado en "Método no soportado"

&#x20; - Ahora maneja los 5 métodos canónicos correctamente

\- \*\*Bug latente:\*\* `facial\_screen.dart` default era `'Mix'` (inválido)

&#x20; - Ahora default es `'Rostro'`

\- \*\*Bug crítico:\*\* Se enviaba `'PIN+Facial'` a la API → la API NO validaba rostro

&#x20; - Ahora envía `'PIN+Rostro'` correcto



\#### 3.4 Compresión de foto (Kiosko Flutter)

\- Foto capturada se comprime a \*\*300x300 JPG q80\*\* antes de enviar

\- Antes: 2-5 MB por foto → Ahora: 30-50 KB

\- Dependencia agregada: `image: ^4.12.0`



\#### 3.5 Fix de timeout (Admin Flutter)

\- Timeout de \*\*120s\*\* en alta/edición de empleados (antes era 60s por defecto)

\- Problema: la generación de embedding tarda 1-10s según la foto

\- Resultado del bug: empleados duplicados al reintentar por timeout falso



\### 📊 Validación empírica — 16/16 pruebas correctas



\*\*Misma persona (4 fotos distintas: ropa, fondo, luz, expresión):\*\*



| Par | Similitud |

|-----|-----------|

| vvfr ↔ vvrf | 79.25% ✅ |

| frvv ↔ vvrf | 82.78% ✅ |

| rfvv ↔ vvrf | 77.98% ✅ |

| rfvv ↔ frvv | 76.37% ✅ |

| vvfr ↔ rfvv | 76.43% ✅ |

| vvfr ↔ frvv | 74.14% ✅ (el más apretado) |



\*\*Personas distintas (7 pares):\*\*



| Categoría | Rango |

|-----------|-------|

| Todas las parejas | 47.70% - 54.37% ❌ (todas rechazadas) |



\### 🎯 Estadísticas finales





## 🚀 HITO — Deploy a Producción + End-to-End Validado (06/Nov/2026)

**Estado:** 🟢 MVP funcionando en `https://api.appcheck.com.mx`

### ✅ Validación end-to-end en producción

| Prueba | Endpoint | Resultado |
|--------|----------|-----------|
| Health check | `GET /api/health` | ✅ 200 — BD conectada |
| Login SuperAdmin | `POST /api/Auth/login` | ✅ 200 — JWT válido |
| Crear empleado con foto | `POST /api/Employee` | ✅ 200 — `tieneRostro: true` |
| Embedding facial | `POST /api/facial/embedding` | ✅ 200 — 512D, norma 1.0, 607ms |
| Compare facial (misma persona) | `POST /api/facial/compare` | ✅ 74-78% |
| Compare facial (distintas) | `POST /api/facial/compare` | ✅ 49% |
| **Checada exitosa** | `POST /api/Checada` (foto correcta) | ✅ **200 OK** — 1419ms |
| **Checada rechazada** | `POST /api/Checada` (foto incorrecta) | ✅ **401 Unauthorized** |

### 📊 Datos de prueba creados
- **Empleado:** `TEST001` — Empleado Prueba (PIN+Rostro, con rostro)
- **Kiosko:** "Kiosko de Prueba" (token `TOKEN_PRUEBA_1234567890`)
- **Checada:** 1 registro de Entrada en `RegistrosJornada`

### 🎯 Resultados en producción (idénticos a local)
| Par | Local | Producción |
|-----|-------|------------|
| rfvv ↔ vvrf | 77.98% | 77.98% ✅ |
| frvv ↔ vvfr | 74.14% | 74.14% ✅ |
| rfvv ↔ frvv | 76.37% | 76.37% ✅ |
| rfvv ↔ iav | 49.13% | 49.13% ✅ |

### 🖥️ Infraestructura
- **API:** `https://api.appcheck.com.mx` (IIS + .NET 10 self-contained)
- **Ruta VPS:** `C:\inetpub\wwwroot\appcheck_api\`
- **BD:** SQL Server Express (`AppcheckAPI`)
- **Deploy:** RDP + ZIP de ~300 MB (con modelos ONNX)
- **Backup pre-reset:** `C:\Backups\AppcheckAPI_antes_reset_20261106.bak`

### 🐛 Bugs corregidos en esta sesión
1. **Nombres canónicos:** `'PIN+Facial'` → `'PIN+Rostro'` (Kiosko)
2. **Default de método:** `'Mix'` → `'Rostro'` (FacialScreen)
3. **Timeout en Admin:** 60s → 120s (alta/edición con foto)
4. **Validación de métodos:** lista canónica en `EmployeeController`
5. **Si foto no detecta rostro:** `400 Bad Request` (antes guardaba null)

### 🔧 Pendientes después de este hito
- [ ] **Build APK del Kiosko** (para probar desde celular real)
- [ ] **Deploy del Admin Web** (si aún no está en producción)
- [ ] **Registrar más empleados** (los 0 actuales)
- [ ] **Prueba con las 4 fotos de la misma persona** (todas deben pasar)
- [ ] **Anti-fraude:** liveness, device binding, geofence (Sprint B)

---

## 🏆 HITO — MVP End-to-End Validado en Producción (06/Nov/2026)

**Estado:** 🟢 Backend 100% funcional. Listo para instalar APK en celular.

### ✅ Validación end-to-end (9/9 pasos)

| # | Prueba | Resultado |
|---|--------|-----------|
| 1 | Health check | ✅ 200 — BD conectada |
| 2 | Login SuperAdmin | ✅ 200 — JWT válido |
| 3 | Crear empleado con foto | ✅ 200 — `tieneRostro: true` |
| 4 | Embedding facial | ✅ 200 — 512D, norma 1.0, 607ms |
| 5 | Compare misma persona | ✅ 74-78% |
| 6 | Compare distintas personas | ✅ 49% |
| 7 | Checada con kiosko real | ✅ **200 OK** — 1419ms |
| 8 | Prueba negativa (foto incorrecta) | ✅ **401 Unauthorized** |
| 9 | Alternancia Entrada/Salida | ✅ Funcionando |

### 🐛 Bugs corregidos en esta sesión

| # | Bug | Fix |
|---|-----|-----|
| 1 | `'PIN+Facial'` no canónico | → `'PIN+Rostro'` en `pin_screen.dart` |
| 2 | Default `'Mix'` inválido | → `'Rostro'` en `facial_screen.dart` |
| 3 | Timeout 60s insuficiente | → 120s en `api_service.dart` (Admin) |
| 4 | Sin validación de métodos | Lista canónica en `EmployeeController` |
| 5 | **Token del kiosko no hasheado** | **SHA-256 en `ChecadaController`** |

### 🖥️ Infraestructura en producción

- **API:** `https://api.appcheck.com.mx`
- **Ruta VPS:** `C:\inetpub\wwwroot\appcheck_api\`
- **BD:** SQL Server Express (`AppcheckAPI`)
- **Backup pre-reset:** `C:\Backups\AppcheckAPI_antes_reset_20261106.bak`
- **Modelos ONNX:** 157 MB (excluidos de Git, viven en el VPS)

### 📊 Datos de prueba en producción

| Dato | Valor |
|------|-------|
| Empleado prueba | `TEST001` — Empleado Prueba (PIN+Rostro) |
| Kiosko prueba | "Kiosko de Prueba" (token `TOKEN_PRUEBA_1234567890`) |
| Kiosko físico | "Celular Fisico" (device `S2RUBS32.51-15-3-19`) |
| Checadas registradas | 2+ (Entrada + Salida + Entrada) |

### 🎯 Pendientes para cerrar el MVP

- [ ] **Instalar APK en celular físico** (WhatsApp → instalar)
- [ ] **Verificar que recupera token automáticamente** (`/api/Kiosko/recuperar`)
- [ ] **Probar checada con cámara real** del celular
- [ ] **Verificar en BD** que se registró la checada desde celular

### 🗺️ Roadmap post-MVP

- [ ] **Admin Web deploy** (si no está en producción)
- [ ] **Anti-fraude:** liveness, device binding, geofence
- [ ] **Registrar más empleados** (los 0 actuales)
- [ ] **Migrar a ArcFace/InsightFace** (opcional, si se necesita mejor precisión)

---


## 🏆 HITO FINAL — MVP 100% Validado en Celular Real (06/Nov/2026)

**Estado:** 🟢 MVP completo y funcional en producción. Listo para piloto.

### ✅ Validación final (última checada desde celular físico)


**La checada se registró desde el celular físico "Celular Fisico" (deviceId S2RUBS32.51-15-3-19).**

### ✅ Historial completo del día (4 checadas)

| # | Timestamp (UTC) | Tipo | Método |
|---|-----------------|------|--------|
| 4 | 20:11:34 | Salida | PIN+Rostro (celular físico) |
| 3 | 20:00:27 | Entrada | PIN+Rostro |
| 2 | 19:44:24 | Salida | PIN+Rostro |
| 1 | 19:23:55 | Entrada | PIN+Rostro |

**Alternancia correcta: Entrada → Salida → Entrada → Salida** ✅

### 🐛 Bug adicional corregido

| Bug | Fix |
|-----|-----|
| `keyboardType: number` bloqueaba IDs alfanuméricos (`TEST001`, `AIM003`, etc.) | → `keyboardType: text` en `pin_screen.dart` línea 159 |

### 🎯 Flujo completo validado (13 pasos)

1. App arranca en celular físico
2. Llama a `/api/Kiosko/recuperar` con `deviceId` registrado
3. Backend genera token nuevo + actualiza hash
4. App guarda token en `flutter_secure_storage`
5. Va al scanner (sin pedir código)
6. Toca "Usar PIN"
7. Ingresa `TEST001` + PIN `1234`
8. App valida PIN (`/api/Employee/validar-pin`)
9. Abre `FacialScreen` con `metodoUsado = 'PIN+Rostro'`
10. Cámara captura foto → comprime a 300x300 JPG
11. Envía a `/api/Checada` con `fotoBase64`
12. Backend: valida token → detecta rostro → genera embedding → compara (>70%) → registra
13. App muestra "Salida exitosa" (pantalla amarilla)

### 📊 Estado del ecosistema

| Componente | Estado |
|------------|--------|
| **API** | ✅ `https://api.appcheck.com.mx` |
| **BD** | ✅ SQL Express (`AppcheckAPI`) |
| **Facial** | ✅ FaceONNX + ResNet-27 (600ms/foto) |
| **Empleados** | ✅ TEST001 con rostro registrado |
| **Kioskos** | ✅ 4 registrados (1 en uso en celular físico) |
| **APK** | ✅ Instalado en celular físico |
| **Checadas** | ✅ 4 registradas (alternancia correcta) |

### 🗺️ Roadmap post-MVP

#### Corto plazo (próxima sesión)
- [ ] Registrar más empleados (reales)
- [ ] Deploy del Admin Web (`admin.appcheck.com.mx`) si no está
- [ ] Probar los 5 métodos de checada en celular real
- [ ] Actualizar `PROJECT_STATUS.md` con cada método validado

#### Mediano plazo (Sprint B — Anti-fraude)
- [ ] **Liveness detection** (detectar foto impresa/video)
- [ ] **Device binding** (un empleado = un dispositivo)
- [ ] **Geofence** (validar ubicación para oficina)
- [ ] **Regla "Rostro solo prohibido en remoto"** en `ChecadaController`

#### Largo plazo (Sprint C — Escala)
- [ ] Múltiples embeddings por empleado (3-5 fotos, promedio)
- [ ] Migrar a ArcFace/InsightFace (si se necesita más precisión)
- [ ] Modo offline con cola local
- [ ] Panel admin con reportes y analytics

### 🏆 Hitos del día (06/Nov/2026)

1. ✅ Reconocimiento facial con IA real (FaceONNX)
2. ✅ 16/16 pruebas de validación (misma persona 74-83%, distintas 48-54%)
3. ✅ 5 bugs corregidos (detector, alineación, input name, dimensiones, métrica)
4. ✅ Defensa en profundidad (validación de métodos canónicos)
5. ✅ Deploy a producción (`api.appcheck.com.mx`)
6. ✅ BD limpia + backup pre-reset
7. ✅ Empleado TEST001 con rostro registrado
8. ✅ Checada end-to-end desde PowerShell (1419ms)
9. ✅ Prueba negativa (foto incorrecta → 401)
10. ✅ Bug del token hasheado corregido y desplegado
11. ✅ APK instalado en celular físico
12. ✅ Bug del `keyboardType` corregido
13. ✅ **Checada real desde celular físico (pantalla amarilla de éxito)**

**MVP cerrado. El producto está listo para piloto real.** 🎯

---


## 🏆 HITO FINAL — MVP 100% Funcional en Celular Real (06-07/Nov/2026)

**Estado:** 🟢 **MVP COMPLETADO Y VALIDADO EN PRODUCCIÓN.**

### ✅ Métodos validados end-to-end en celular físico real

| Método | Probado | Notas |
|--------|---------|-------|
| **ID + Rostro** | ✅ | Ingresando número de empleado |
| **QR + Rostro** | ✅ | Escaneando gafete (con lentes puestos) |
| **QR** | ⏳ | Pendiente de probar |
| **ID + PIN** | ⏳ | Pendiente de probar |
| **Rostro solo** | ⏳ | Pendiente (requiere búsqueda 1-N) |

### 📊 Checadas registradas en producción (5)


## 🏆 HITO FINAL — GPS en APK + PWA, Ciclo Completo Cerrado (09/Nov/2026)

**Estado:** 🟢 **MVP MULTIPLATAFORMA COMPLETO CON GPS.**

### ✅ Validación end-to-end en producción

| Origen | GPS | Checada |
|--------|-----|---------|
| **APK Android** (Kiosko) | ✅ 20.634066, -103.419420 | ✅ Registrada |
| **PWA iPhone** (Safari) | ✅ 20.634245, -103.419400 | ✅ Registrada |
| **PWA Android** (Chrome) | ✅ | ✅ Registrada |
| **Chrome desktop** | ⚠️ (sin GPS en desktop) | ✅ Registrada |

**5 checadas registradas hoy:**
- 4 desde PWA (iPhone/Android)
- 1 desde APK (Kiosko físico)
- 2 con GPS capturado
- 3 sin GPS (permiso denegado, pero checada OK)

### 🎯 Lo que se logró

- **Backend:** endpoint público `/api/Checada/empleado` + GPS en `/api/Checada`
- **APK Kiosko:** captura GPS con timeout de 8s
- **PWA Empleado:** captura GPS con timeout de 8s (iOS Safari bloquea requestPermission)
- **BD:** `PuntoLecturaId` nullable, `Latitud`/`Longitud` opcionales
- **Seguridad:** par `(NumeroEmpleado + PIN)` único global

### 🐛 Bugs corregidos en esta sesión

| # | Bug | Fix |
|---|-----|-----|
| 1 | `AndroidManifest.xml` con permisos dentro de `<application>` | Movidos antes de `<application>` |
| 2 | `StorageService.borrarToken` no existía en Kiosko | Agregado |
| 3 | Warning `unnecessary_null_comparison` | Removido `deviceId != null` |
| 4 | `PuntoLecturaId` no aceptaba NULL | `ALTER COLUMN ... NULL` en BD |
| 5 | `RegistroJornada.PuntoLecturaId` no era nullable en C# | `Guid?` |

### 🖥️ Infraestructura completa

| Componente | URL |
|------------|-----|
| API | `https://api.appcheck.com.mx` |
| PWA Empleado | `https://app.appcheck.com.mx` |
| Admin Web | `https://admin.appcheck.com.mx` |
| APK Kiosko | Distribución directa (WhatsApp) |

### 📊 Repos sincronizados

| Repo | Último commit |
|------|---------------|
| `Appcheck-API` | (pendiente push) |
| `Appcheck-Kiosko` | (pendiente push) |
| `Appcheck-Admin` | `f28f0d1` |
| `Appcheck-App` | (primer commit) |

### 🗺️ Roadmap post-MVP

#### Corto plazo
- [ ] Probar los 3 métodos faltantes en PWA (`QR`, `ID+PIN`, `Rostro`)
- [ ] Verificar Admin Web en producción
- [ ] Registrar empleados reales
- [ ] Documentar instalación (APK + PWA)

#### Mediano plazo (Sprint B — Anti-fraude)
- [ ] Liveness detection
- [ ] Device binding
- [ ] Geofence (validar ubicación)
- [ ] Regla "Rostro solo prohibido en remoto"

#### Largo plazo (Sprint C — Escala)
- [ ] Múltiples embeddings por empleado
- [ ] Migrar a ArcFace/InsightFace
- [ ] Reportes y analytics
- [ ] Notificaciones push

---


## 🏆 HITO FINAL — 6 Métodos de Checada (09/Nov/2026)

**Estado:** 🟢 **MVP COMPLETO con 6 métodos.**

### ✅ Métodos soportados

| # | Método | Kiosko (APK) | PWA |
|---|--------|--------------|-----|
| 1 | **QR** | ✅ | ✅ |
| 2 | **QR + Rostro** | ✅ | ✅ |
| 3 | **ID + PIN** | ✅ | ✅ |
| 4 | **ID + Rostro** | ✅ | ✅ |
| 5 | **Rostro** | ✅ | ✅ |
| 6 | **Huella** | ✅ (local_auth) | ⚠️ Próximamente (WebAuthn) |

### ✅ Validación end-to-end

**APK (Kiosko):**
- 6 métodos funcionando
- Huella con `local_auth` (requiere huella registrada en el celular)
- Backend valida `PuedeUsarHuella` por empleado

**PWA (iPhone/Android):**
- 5 métodos funcionando
- Huella muestra "Próximamente" (WebAuthn pendiente Sprint C)
- GPS capturado (con timeout de 8s para iOS Safari)

### 🐛 Bugs corregidos en esta sesión

| # | Bug | Fix |
|---|-----|-----|
| 1 | Falta coma en lista de métodos | `"Rostro",` |
| 2 | `PuedeUsarHuella` duplicado en BD | Verificar antes de agregar |
| 3 | `AppTheme` no existe en Kiosko | Crear `lib/theme/app_theme.dart` |
| 4 | `AuthenticationOptions` no existe en `local_auth` 3.x | Quitar `options` de `authenticate` |
| 5 | `MainActivity.kt` no era `FlutterFragmentActivity` | Cambiar (requerido por `local_auth`) |
| 6 | Permisos `USE_BIOMETRIC` faltaban | Agregar en `AndroidManifest.xml` |

### 🗺️ Deuda técnica (Sprint C)

- [ ] **WebAuthn completo** para huella en PWA (backend con `Fido2NetLib` + tabla `EmpleadoCredenciales`)
- [ ] **Liveness detection** (anti-spoofing)
- [ ] **Device binding** (1 empleado = 1 celular)
- [ ] **Actualizar web pública** (`www.appcheck.com.mx`)

---


## 🏆 HITO — GPS en TODOS los Métodos (09/Nov/2026)

**Estado:** 🟢 **MVP COMPLETO con GPS en todos los métodos.**

### ✅ Validación end-to-end

| Método | GPS capturado | PuntoLecturaId |
|--------|---------------|----------------|
| **ID+PIN** | ✅ 20.634245, -103.419400 | NULL (PWA) |
| **ID+Rostro** | ✅ 20.634202, -103.419369 | NULL (PWA) |
| **Rostro** | ✅ 20.634210, -103.419378 | NULL (PWA) |
| **QR** | ❌ (no aplica en PWA) | — |
| **QR+Rostro** | ❌ (no aplica en PWA) | — |
| **Huella** | ⏳ (WebAuthn pendiente) | — |

### 🐛 Bugs corregidos en esta sesión

| # | Bug | Fix |
|---|-----|-----|
| 1 | GPS solo se capturaba en `CameraScreen` | Capturar en `HomeScreen` (antes de decidir método) |
| 2 | `ID+PIN` no enviaba GPS | Agregar `latitud`/`longitud` al `registrarChecadaEmpleado` |
| 3 | `CameraScreen` capturaba GPS 2 veces | Recibir GPS del `HomeScreen` (no capturar de nuevo) |
| 4 | Debug log visible en producción | Eliminar el cuadro negro de logs |
| 5 | Falta import de `geolocator` en `home_screen.dart` | Agregado |

### 🎯 Arquitectura del GPS


## 🏆 HITO — Filtros de Reportes STPS (10/Nov/2026)

**Estado:** 🟢 **Admin Web 100% funcional con reportes filtrables.**

### ✅ Filtros implementados

| # | Filtro | Backend | Frontend |
|---|--------|---------|----------|
| 1 | **Fecha inicio** | ✅ | ✅ |
| 2 | **Fecha fin** | ✅ | ✅ |
| 3 | **Empresa** (solo SuperAdmin) | ✅ | ✅ |
| 4 | **Vendedor** (solo SuperAdmin) | ✅ | ✅ |
| 5 | **Método** (QR, Rostro, PIN, etc.) | ✅ | ✅ |
| 6 | **Empleado** (opcional) | ✅ | ⏳ |

### 🆕 Endpoints nuevos

**`GET /api/admin/empresas`**
- Devuelve todas las cuentas (para dropdown de filtro)
- Solo SuperAdmin

**`GET /api/admin/vendedores`**
- Devuelve todos los usuarios con rol Vendedor
- Solo SuperAdmin

**`GET /api/checada/reporte` (actualizado)**
- Acepta query params: `fechaInicio`, `fechaFin`, `cuentaId`, `vendedorId`, `metodoUsado`, `empleadoId`
- Filtra por los parámetros proporcionados

### 🎯 Validación en producción

- ✅ Filtro por fechas: funciona
- ✅ Filtro por empresa: funciona
- ✅ Filtro por vendedor: funciona (después de asignar vendedor a la cuenta)
- ✅ Filtro por método: funciona (QR, Rostro, ID+Rostro, Huella)
- ✅ Combinaciones de filtros: funcionan
- ✅ Exportación CSV: incluye filtros aplicados
- ✅ Exportación Excel: incluye filtros aplicados

### 🐛 Bugs corregidos

| # | Bug | Fix |
|---|-----|-----|
| 1 | `null: type 'String'` en `listarKioskos()` | Manejar `{value: [...], Count: N}` |
| 2 | `listarEmpleados()` duplicado | Eliminar duplicado |
| 3 | `DropdownMenuItem<String?>` no compatible | Cambiar a `<String>` |
| 4 | Fechas perdidas al agregar filtros | Reestructurar `_buildReportes()` |

### 🗺️ Modelo de negocio

- **SuperAdmin** → ve todas las empresas, filtra por vendedor
- **TenantAdmin** → ve solo su empresa
- **Vendedor** → ve sus empresas asignadas
- **Cada cuenta** tiene un vendedor asignado (`VendedorId`)

### 🗺️ Roadmap post-MVP

- [ ] **FASE 2:** Registrar 3-5 empleados reales
- [ ] **FASE 3:** Documentar instalación (APK + PWA)
- [ ] **Sprint C:** WebAuthn (huella en PWA), liveness, device binding, geofence
- [ ] **Salir a vender**

---


## 🏆 HITO — Dashboard con KPIs y Gráficos (10/Nov/2026)

**Estado:** 🟢 **Admin Web con Dashboard analítico.**

### ✅ Dashboard con 8 KPIs

| # | KPI | Descripción |
|---|-----|-------------|
| 1 | **Total Checadas** | Checadas del período |
| 2 | **Total Empleados** | Empleados activos |
| 3 | **Empleados con Checada** | Empleados que checaron al menos 1 vez |
| 4 | **% Puntuales** | Checadas antes de las 9:00 AM |
| 5 | **% Retardos** | Checadas después de las 9:00 AM |
| 6 | **Horas Extra** | Checadas de salida después de las 6:00 PM |
| 7 | **Ausencias** | Empleados sin checada |
| 8 | **Kioskos** | Kioskos activos |

### 📊 Gráficos implementados

| Gráfico | Tipo | Descripción |
|---------|------|-------------|
| **Checadas por Día** | Líneas | Tendencia día a día con tooltip |
| **Métodos Usados** | Pastel | Distribución de métodos con leyenda |

### 🆕 Endpoint nuevo

**`GET /api/analytics/dashboard`**
- Devuelve los 8 KPIs + 2 gráficos
- Filtra por fechaInicio y fechaFin (default: mes actual)
- SuperAdmin ve todo, TenantAdmin solo su cuenta

### 🐛 Bugs corregidos

| # | Bug | Fix |
|---|-----|-----|
| 1 | Gráfica de líneas sin valores visibles | Tooltip + puntos más grandes |
| 2 | Gráfico de pastel sin leyenda | Leyenda al lado (color + método + total) |
| 3 | `tooltipRoundedRadius` no existe en `fl_chart 1.3.1` | Quitado |

### 🗺️ Roadmap post-dashboard

- [ ] **Reportes adicionales:** comparativo mes anterior, histórico del año, por empleado, por sucursal, horas extra, retardos, ausencias
- [ ] **Sucursales:** CRUD de sucursales (multi-ubicación)
- [ ] **Salir a vender**

---


## 🏆 HITO — CRUD de Checadas desde Admin + Fix IIS WebDAV (10/Nov/2026)

**Estado:** 🟢 Admin Web 100% funcional para crear y eliminar checadas.

### ✅ Lo que se logró
- **Backend:** Endpoint `POST /api/checada/manual` y `DELETE /api/checada/{id}` probados y funcionando en producción.
- **Admin Web:** Modal "Nueva Checada Manual" y botón de eliminar checadas con confirmación, validados end-to-end.
- **Infraestructura:** Se deshabilitó **WebDAV** en el IIS del VPS, lo cual estaba bloqueando las peticiones POST/DELETE con error 405 (Method Not Allowed).

### 🐛 Bugs corregidos
| # | Bug | Fix |
|---|-----|-----|
| 1 | Error 405 en `/api/checada/manual` | Se removió el módulo WebDAV de IIS (`web.config` y módulos globales). |
| 2 | `FormatException: Unexpected end of JSON` en Admin | Causado por el 405 previo. Resuelto al habilitar el endpoint. |
| 3 | Envío incorrecto de parámetro | El Admin ahora envía el `empleadoId` (GUID) en lugar del `numeroEmpleado` para evitar el 404. |
| 4 | Limpieza de empleado duplicado | Se borraron registros en `AcuerdosFirmados`, `RegistrosJornada` y `EmpleadoCredenciales` antes de eliminar el empleado. |

### 🗺️ Deuda Técnica (Sprint C)
- [ ] **Fix de acentos (Mojibake):** Los textos en el Admin Web muestran `Ã³` en lugar de `ó`. Pendiente ajustar la codificación UTF-8 en el compilador de Flutter o en los archivos fuente locales.
- [ ] **Liveness detection** (anti-spoofing).
- [ ] **Device binding** (1 empleado = 1 celular).
- [ ] **WebAuthn** para huella en PWA.

### 🎯 Próximo paso inmediato
- [ ] Registrar empleados reales (FASE 2).
- [ ] Documentar instalación de APK + PWA para clientes.

## 🏆 HITO — Backend Multi-Sucursal y Multi-Turno (10/Nov/2026)

**Estado:** 🟢 Backend listo y probado en producción.

### ✅ Lo que se logró
- **Base de Datos:** Creación de las tablas `Sucursales`, `Turnos`, `TurnoDetalle` y `EmpleadoTurnos`.
- **API Endpoints Nuevos:**
  - `GET/POST /api/Sucursal` (Gestión de sucursales).
  - `GET/POST /api/Turno` (Gestión de turnos con detalle por día de la semana).
  - `POST /api/Turno/asignar` (Asignación de turnos a empleados, con soporte para rotación por fechas).
- **Validación:** Todos los endpoints probados exitosamente vía PowerShell y registros verificados en SQL Server.

### 🐛 Bugs corregidos / Mejoras
| # | Detalle | Fix |
|---|---------|-----|
| 1 | Error de Namespaces en Controladores | Se corrigieron los `using` a `AppCheck.Data` y `AppCheck.Data.Entities`. |
| 2 | Endpoint GET de Sucursal devolvía un objeto | Se ajustará en el próximo sprint para que devuelva un `List` siempre. |

### 🗺️ Roadmap Actualizado
- [ ] **Fase B (Frontend):** Crear la interfaz en el Admin Web para gestionar Sucursales y Turnos (CRUD visual).
- [ ] **Fase B (Reportes):** Asociar las checadas al `TurnoId` para calcular retardos exactos según el horario del empleado.
- [ ] **Fase C (Geofence):** Validar que el GPS de la checada esté dentro del `RadioMetros` de la Sucursal.
- [ ] **Deuda Técnica:** Fix de acentos (Mojibake) en el Admin Web.


## 🏆 HITO — Jerarquía Completa: Sucursales + Turnos + Empleados (11/Nov/2026)

**Estado:** 🟢 Módulo de Configuración de Empresa terminado al 100%.

### ✅ Lo que se logró
- **Base de Datos:** Se agregó `SucursalId` a la tabla `Empleados`.
- **Backend:** El `EmployeeController` ahora acepta `SucursalId` y `TurnoId` en el alta y edición. Se agregó lógica para cerrar el turno anterior y abrir uno nuevo (soporte para rotación).
- **Frontend:** El modal de "Dar de Alta Empleado" y "Editar Empleado" ahora tienen dropdowns para seleccionar la Sucursal y el Turno.
- **Blindaje:** Se implementaron bloques `try-catch` en el backend para evitar mostrar errores crudos de Entity Framework al usuario (ahora devuelve mensajes amigables).

### 🐛 Bugs corregidos en esta sesión
| # | Bug | Fix |
|---|-----|-----|
| 1 | Error CS0117: 'Empleado' no contiene 'SucursalId' | Se agregó la propiedad a la entidad en C#. |
| 2 | Menús de catálogos no aparecían en escritorio | Se modificó `_buildSidebar()` (el de escritorio) además del `_buildDrawer()` (móvil). |
| 3 | Error 500 "An error occurred while saving the entity changes" | Se envolvió el guardado en `try-catch` y se validó la estructura de la BD. |
| 4 | `numeroEmpleado` faltante en la llamada a `editarEmpleado` | Se agregó el parámetro al modal de edición. |

### 🗺️ Roadmap post-configuración
- [ ] **Fase B (Reportes):** Calcular retardos exactos cruzando la checada con el `TurnoId` del empleado.
- [ ] **Fase C (Geofence):** Validar que el GPS de la checada esté dentro del `RadioMetros` de la Sucursal.
- [ ] **Deuda Técnica:** Fix de acentos (Mojibake) en el Admin Web.


## 🏆 HITO — CRUD Completo de Catálogos (Sucursales y Turnos) (11/Nov/2026)

**Estado:** 🟢 Módulo de Configuración de Empresa 100% terminado.

### ✅ Lo que se logró
- **Sucursales:** CRUD completo (Crear, Leer, Editar, Eliminar). Borrado protegido: no permite eliminar si tiene empleados activos asignados.
- **Turnos:** CRUD completo. El modal de edición ahora permite configurar los **7 días de la semana** (hora entrada, hora salida, tolerancia y si es laborable o no).
- **Empleados:** Ya se pueden asignar a una Sucursal y a un Turno desde la interfaz gráfica.
- **Backend:** Se implementaron bloques `try-catch` para evitar errores crudos de EF y se resolvió el `DbUpdateConcurrencyException` separando las operaciones de borrado e inserción en la edición de turnos.
- **Frontend:** Se agregaron íconos de editar/eliminar en las tarjetas de los catálogos. Se actualizó `api_service.dart` con los métodos `editarSucursal`, `eliminarSucursal`, `editarTurno` y `eliminarTurno`.

### 🐛 Bugs corregidos en esta sesión
| # | Bug | Fix |
|---|-----|-----|
| 1 | `DbUpdateConcurrencyException` al editar turnos | Se usó `ExecuteDeleteAsync` y `ChangeTracker.Clear()` para aislar las operaciones de borrado e inserción. |
| 2 | Los turnos solo se creaban con horario por defecto | Se agregó el modal de edición de horarios día por día. |
| 3 | No se podían editar ni eliminar sucursales | Se agregaron los endpoints `PUT` y `DELETE` en la API y los botones en el Admin. |

### 🗺️ Próximo paso (Fase B)
- [ ] **Cálculo de Retardos:** Cruzar la checada con el `TurnoId` del empleado para determinar si llegó puntual o tarde.
- [ ] **Geofence:** Validar que el GPS de la checada esté dentro del radio de la sucursal.


## 🏆 HITO — Reportes con Filtros, PDF Corporativo y Dashboard Restaurado (11/Nov/2026)

**Estado:** 🟢 Reporte de Asistencia funcional + Dashboard estable.

### ✅ Lo que se logró
- **Reporte de Asistencia:** Nuevo endpoint `GET /api/analytics/asistencia` que acepta filtros de rango de fechas, empresa, sucursal y empleado. Cruza los turnos para determinar Puntual, Retardo o Falta.
- **Exportación a Excel y PDF:** El reporte se puede descargar en ambos formatos. El PDF incluye logo corporativo, KPIs en tarjetas, tabla estilizada, paginación y fecha de generación.
- **Dashboard Restaurado:** Se recuperó el endpoint `GET /api/analytics/dashboard` con la estructura JSON anidada (`periodo`, `kpis`, `graficos`) que el Admin espera.
- **Identidad Visual:** Se agregó favicon, íconos PWA, colores corporativos y pantalla de carga en el `index.html` del Admin.
- **Widget de Filtros Reutilizable:** Se creó `ReportesFiltros` en Flutter para estandarizar los filtros en todos los reportes futuros.

### 🐛 Bugs corregidos en esta sesión
| # | Bug | Fix |
|---|-----|-----|
| 1 | `AnalyticsController` perdió el endpoint del Dashboard | Se restauró con la estructura JSON anidada correcta. |
| 2 | `DbUpdateConcurrencyException` al editar turnos | Se usó `ExecuteDeleteAsync` y `ChangeTracker.Clear()` para aislar las operaciones. |
| 3 | `rootBundle` no definido en el PDF | Se agregó `import 'package:flutter/services.dart';`. |
| 4 | Duplicación de `_pdfKpi` | Se eliminó la copia sobrante. |
| 5 | `pubspec.yaml` con indentación incorrecta | Se corrigió la sección `flutter:` y los `assets`. |

### 🗺️ Próximo paso
- [ ] **Reporte de Horas Extra:** Calcular las horas trabajadas vs. las esperadas por turno.
- [ ] **Reporte de Retardos:** Filtro específico para ver solo retardos por empleado.
- [ ] **Geofence:** Validar que la checada se haga dentro del radio de la sucursal (opcional por empleado).
- [ ] **Liveness detection:** Anti-spoofing para el reconocimiento facial.


## 🏆 HITO — Batería de Reportes Analíticos (11/Nov/2026)

**Estado:** 🟢 5 reportes operativos con exportación a PDF y Excel.

### ✅ Reportes Implementados
| # | Reporte | Endpoint | Exportación |
|---|---------|----------|-------------|
| 1 | **Dashboard** | `GET /api/analytics/dashboard` | (visual) |
| 2 | **Asistencia** | `GET /api/analytics/asistencia` | PDF + Excel |
| 3 | **Horas Extra** | `GET /api/analytics/horas-extra` | PDF + Excel |
| 4 | **Retardos** | `GET /api/analytics/retardos` | PDF + Excel |
| 5 | **Ausencias** | `GET /api/analytics/ausencias` | PDF + Excel |

### 🎨 Características del PDF
- Logo corporativo de AppCheck.
- Encabezado con título del reporte y fecha de generación.
- Resumen ejecutivo con KPIs en tarjetas.
- Tabla con colores corporativos (verde teal).
- Pie de página con paginación ("Página X de Y").
- Diseño profesional listo para RH y nómina.

### 🔧 Widget Reutilizable
- `ReportesFiltros` (Flutter): Estandariza la barra de filtros (Fecha Inicio, Fecha Fin, Empresa, Sucursal, Empleado) en todos los reportes.

### 🐛 Bugs corregidos
| # | Bug | Fix |
|---|-----|-----|
| 1 | `AnalyticsController` perdió el Dashboard | Restaurado con estructura JSON anidada. |
| 2 | `DbUpdateConcurrencyException` al editar turnos | `ExecuteDeleteAsync` + `ChangeTracker.Clear()`. |
| 3 | Métodos duplicados en `api_service.dart` | Eliminados manualmente. |
| 4 | Error de sintaxis por llaves mal cerradas | Corregido el cierre del método `ReporteHorasExtra`. |

### 🗺️ Roadmap post-reportes
- [ ] **Geofence:** Validar GPS dentro del radio de la sucursal.
- [ ] **Liveness:** Anti-spoofing para el reconocimiento facial.
- [ ] **WebAuthn:** Huella en PWA.
- [ ] **Documentación de instalación** para clientes finales.


## 🔧 Fix Crítico — API Operativa en Producción con Self-Contained + OutOfProcess (17/Nov/2026)

**Estado:** 🟢 API funcionando en `https://api.appcheck.com.mx` con `AppCheck.API.exe` (Self-Contained).

### ✅ Lo que se logró
- **Publicación Self-Contained:** La API se publica con `dotnet publish -c Release -r win-x64 --self-contained true`, empaquetando el runtime de .NET dentro de la carpeta. Ya no depende del Hosting Bundle ni del runtime compartido.
- **Configuración de IIS:** El `web.config` usa `processPath=".\AppCheck.API.exe"` y `hostingModel="OutOfProcess"`. Esto resuelve el error 500.30 (inprocess no lograba cargar la app SCD).
- **Health check:** Responde 200 OK en `https://api.appcheck.com.mx/api/health`.
- **Login:** Responde 200 OK con JWT válido.

### 🐛 Bugs corregidos
| # | Bug | Fix |
|---|-----|-----|
| 1 | Error 500.30 (inprocess no arranca la SCD) | Cambiar a `hostingModel="OutOfProcess"` |
| 2 | Error 500.19 (web.config sin `<configuration>` raíz) | Restaurar la etiqueta raíz |
| 3 | Error 500 en login por `EliminarEmpleado` | Eliminar turnos y acuerdos antes de borrar al empleado |
| 4 | Error 405 (WebDAV) | Remover WebDAV del `web.config` |
| 5 | Error CORS en login | Configurar `UseCors("AllowAdminWeb")` correctamente en `Program.cs` |

### 🎯 Configuración final del `web.config`
```xml
<?xml version="1.0" encoding="utf-8"?>
<configuration>
  <system.webServer>
    <modules>
      <remove name="WebDAVModule" />
    </modules>
    <handlers>
      <remove name="WebDAV" />
      <add name="aspNetCore" path="*" verb="*" modules="AspNetCoreModuleV2" resourceType="Unspecified" />
    </handlers>
    <aspNetCore processPath=".\AppCheck.API.exe" arguments="" stdoutLogEnabled="true" stdoutLogFile=".\logs\stdout" hostingModel="OutOfProcess">
      <environmentVariables>
        <environmentVariable name="ASPNETCORE_ENVIRONMENT" value="Production" />
      </environmentVariables>
    </aspNetCore>
    <security>
      <requestFiltering>
        <requestLimits maxAllowedContentLength="52428800" />
        <verbs allowUnlisted="true" />
      </requestFiltering>
    </security>
  </system.webServer>
</configuration>


## 🏆 HITO FINAL — Sistema 100% Funcional y Refactorizado (24/Nov/2026)

**Estado:** 🟢 MVP completo, probado en producción y listo para vender.

### ✅ Lo que se logró
- **Reconocimiento Facial Nivel Face ID:** Detector YOLO + promedio de 3 fotos (frontal, perfil izquierdo, perfil derecho) con embedding de 512D. Probado con `tieneRostro: true`.
- **Acuse Legal:** El alta de empleado ahora devuelve el `acuseContenido` con el texto legal completo (Artículo 132, fracción XXXIV de la LFT).
- **Refactorización Completa:** `dashboard_screen.dart` se redujo de ~3,000 líneas a ~1,200. Los modales y pantallas viven en:
  - `widgets/empleado_modal.dart`
  - `widgets/kiosko_modal.dart`
  - `widgets/reportes_ui.dart`
  - `widgets/empleados_ui.dart`
- **Menú Móvil Sincronizado:** El `_buildDrawer()` ahora tiene todas las opciones (Sucursales, Turnos, Asistencia Diaria, Horas Extra, Retardos, Ausencias), igual que el `_buildSidebar()` de escritorio.
- **API en Producción:** `https://api.appcheck.com.mx` con Self-Contained + OutOfProcess. Health check 200 OK.
- **Modelos ONNX en la Publicación:** Los 4 modelos (`yolov5s-face.onnx`, `recognition_resnet27.onnx`, etc.) viajan dentro del ZIP y se copian automáticamente al VPS.

### 🐛 Bugs corregidos en esta sesión
| # | Bug | Fix |
|---|-----|-----|
| 1 | `recognition_resnet27.onnx` no se copiaba a la publicación | Se agregó al `.csproj` y se copia manualmente si es necesario |
| 2 | Detector YOLO fallaba con `'images' is not in the metadata` | Se cambió el nombre de entrada a `"input"` (dinámico) |
| 3 | Acuse legal aparecía vacío | Se agregó `acuseContenido` al `return Ok` del `AltaEmpleado` |
| 4 | Menú móvil sin reportes nuevos | Se actualizó `_buildDrawer()` con todos los reportes |
| 5 | `onPressed` duplicado en el modal de edición | Se eliminó la línea huérfana |

### 🗺️ Roadmap post-MVP
- [ ] **Geofence "Auditor"** (1 hora): Marcar checadas fuera de sucursal en reportes.
- [ ] **Liveness** (anti-fraude): Detectar fotos impresas o videos.
- [ ] **Pruebas de campo** con el APK en celulares reales.
- [ ] **Salir a vender** 🏎️💨


## 🏆 HITO — Jerarquía Completa: Empresa → Sucursal → Kiosko (04/Dic/2026)

**Estado:** 🟢 Jerarquía multi-nivel completa y funcional.

### ✅ Lo que se logró
- **Base de Datos:** Se agregó `SucursalId` a las tablas `PuntosLectura` y `Usuarios`.
- **Backend:** El `KioskoController` ahora acepta `SucursalId` en el alta y edición. El `ListarKioskos` devuelve el `SucursalId` para que el frontend lo muestre.
- **JWT:** Se agregó el claim `SucursalId` al token para que el SucursalAdmin pueda filtrar por su sucursal.
- **Frontend:** El modal de alta/edición de kiosko tiene un dropdown de Sucursal. Al editar, la sucursal guardada se precarga correctamente.

### 🐛 Bugs corregidos en esta sesión
| # | Bug | Fix |
|---|-----|-----|
| 1 | `ListarKioskos` no devolvía `SucursalId` | Se agregó al `Select` del controlador |
| 2 | El modal de edición no mostraba la sucursal guardada | Se corrigió la inicialización de `sucursalSeleccionada` |
| 3 | El alta de kiosko no guardaba la sucursal | Se agregó `SucursalId` al DTO y a la lógica del `AltaDirectaKiosko` |

### 🗺️ Roadmap post-jerarquía
- [ ] **Dashboard por nivel:** Vendedor ve sus empresas, Empresa ve sus sucursales, SucursalAdmin ve sus kioskos.
- [ ] **Filtros en reportes:** Agregar filtro por sucursal en todos los reportes.
- [ ] **Pruebas de campo:** Instalar APK en celulares reales y hacer checadas con GPS.
- [ ] **Salir a vender.**


## 🏆 HITO — CRUD Empresas + Fix Sucursales (06/Dic/2026)

**Estado:** 🟢 Alta/edición/eliminación de Empresas y Sucursales funcionando end-to-end.

### ✅ Lo que se logró
- **Empresas:** Controller nuevo (`EmpresaController`) con CRUD completo: `GET`, `POST`, `PUT`, `DELETE`.
- **Empresas:** Filtro `Estado == "Activa"` en `GET /api/empresa` (las eliminadas ya no aparecen).
- **Empresas:** `EsHolding = false` explícito en el alta (antes dependía del default).
- **Empresas:** Pantalla `empresas_screen.dart` en el Admin con alta/edición/eliminar y confirmación.
- **Empresas:** Solo SuperAdmin puede eliminar; valida que no tenga sucursales activas ni usuarios.

### 🐛 Bugs corregidos
| # | Bug | Fix |
|---|-----|-----|
| 1 | `GET /api/Sucursal` no devolvía `CuentaId` → dropdown de Empresa vacío al editar | Se agregó `CuentaId` al `Select` |
| 2 | `GET /api/Sucursal` filtraba por `CuentaId` del token → lista vacía para SuperAdmin | Se agregó `[FromQuery] cuentaId` + filtro por rol (SuperAdmin ve todas) |
| 3 | `DELETE /api/Sucursal/{id}` decía "Sucursal no encontrada" para SuperAdmin | Se quitó el filtro de `CuentaId` para SuperAdmin/Vendedor |
| 4 | No existía "Eliminar empresa" en Admin | Se agregó endpoint `DELETE` + botón en `empresas_screen.dart` |
| 5 | `crearTurno` fallaba por `numeroChecadas` requerido | Se agregó el parámetro en `sucursales_turnos_screen.dart` |

### 🗺️ Roadmap post-CRUD
- [ ] **Días Feriados:** Terminar CRUD (controller + pantalla, ya hay base).
- [ ] **Filtros de sucursal** en todos los reportes (Asistencia, Horas Extra, Retardos, Ausencias).
- [ ] **Dashboard por nivel:** Vendedor → empresas, Empresa → sucursales, SucursalAdmin → kioskos.
- [ ] **Geofence** en checadas (validar GPS dentro del radio de la sucursal).


## 📅 Actualización - Diciembre 2026 (Sesión de Catálogos y Vacaciones)

### ✅ Backend (AppCheck.API)
- **Entidades nuevas:** `Area`, `Puesto`, `Sexo`, `FaltaJustificada`, `Vacacion`, `Incidencia`.
- **Controladores nuevos:** `AreaController`, `PuestoController`, `SexoController`, `FaltaJustificadaController`, `VacacionController`, `IncidenciaController` (CRUD completo).
- **EmployeeController:** Ahora acepta y devuelve `AreaId`, `PuestoId`, `SexoId`. Pendiente: devolver `TurnoId` actual en el `GET /api/Employee` (para que el dropdown de edición lo preseleccione).
- **AnalyticsController:** El reporte de Ausencias ahora distingue entre Falta Injustificada, Falta Justificada y Vacaciones. El reporte de Asistencia Diaria también distingue estos estatus.
- **Dashboard:** Nuevos KPIs `vacacionesHoy` y `faltasJustificadasHoy`.
- **DbContext:** 6 nuevos `DbSet` registrados.
- **Migraciones:** `InitialCreate_Full` (baseline) + `AddCatalogosVacacionesInicidencias` aplicadas.
- **Program.cs:** `ConfigureWarnings` para ignorar `PendingModelChangesWarning` mientras se estabiliza el snapshot.

### ✅ Admin (appcheck_Admin)
- **Pantallas nuevas:**
  - `catalogos_screen.dart` (4 tabs: Áreas, Puestos, Sexos, Faltas Justificadas).
  - `vacaciones_incidencias_screen.dart` (2 tabs: Vacaciones, Incidencias).
- **`empleado_modal.dart`:** 3 dropdowns nuevos (Área, Puesto, Sexo) en alta y edición. Pendiente: preseleccionar el Turno actual en edición (esperando el `turnoId` del backend).
- **`api_service.dart`:** Métodos nuevos para catálogos, vacaciones e incidencias.
- **`dashboard_screen.dart`:** Menú lateral actualizado con accesos a Catálogos y Vacaciones (reordenados). Navegación corregida (quitando `Navigator.pop` del Sidebar de escritorio).
- **`asistencia_diaria_screen.dart`:** 6 KPIs y colores/íconos por estatus.
- **`ausencias_screen.dart`:** Desglose de justificadas/injustificadas, filtros y exportación mejorada.
- **`main.dart`:** Localización al español (`flutter_localizations`) configurada.

### ⏳ Pendientes para la próxima sesión
1.  **Turno en edición:** Que el backend devuelva `turnoId` en `GET /api/Employee` (usando la consulta de 2 pasos) y el frontend lo pinte en el dropdown.
2.  **Módulo de Simulación de Checadas:** Endpoint `POST /api/Generador/GenerarChecadas` + pantalla en Flutter con filtros por empresa/sucursal/empleados y generación respetando turnos, días feriados, vacaciones y faltas justificadas.
3.  **Localización en `vacaciones_incidencias_screen.dart`:** El `showDateRangePicker` ya está en español, pero verificar que el botón "Guardar" del modal de alta de incidencia también lo esté (el `showDatePicker` dentro del modal).


## 📅 Actualización - Diciembre 2026 (Simulador y Correcciones)

### ✅ Backend (AppCheck.API)
- **Nuevo Controlador:** `GeneradorController` para la generación masiva de checadas (simulación).
- **Lógica del Simulador:**
  - Genera checadas de Entrada y Salida respetando los turnos.
  - Considera la tolerancia del turno (para puntuales o retardos).
  - Omite días feriados, vacaciones aprobadas e incidencias justificadas.
  - Maneja turnos de 2 y 4 checadas (si el turno tiene `HoraRegreso`).
  - Opción para generar retardos aleatorios y faltas aleatorias.
- **EmployeeController:** El endpoint `GET /api/Employee` ahora devuelve el `turnoId` actual del empleado (consulta en 2 pasos para evitar errores de EF Core).

### ✅ Admin (appcheck_Admin)
- **Nueva Pantalla:** `simulador_checadas_screen.dart` con filtros por fechas, sucursal, empleados y opciones de simulación.
- **Exportación PDF:** Agregada al reporte STPS (con soporte para fuentes en Flutter Web).
- **Correcciones:**
  - Navegación del menú lateral (Drawer y Sidebar) corregida para no dejar la pantalla en blanco.
  - Dropdown de Turno en el modal de edición ahora preselecciona el turno actual.
  - Menú reordenado: Vacaciones antes que Catálogos.
  - Localización al español configurada (`flutter_localizations`).

### ⏳ Pendientes para la próxima sesión
1.  **Mejora en el PDF de STPS:** Mostrar el nombre de la Empresa y la Sucursal en lugar del UUID (el backend debe enviar los nombres).
2.  **Revisión de reportes:** Validar que todos los reportes (Ausencias, Asistencia, Retardos, Horas Extra) muestren los nombres de sucursal/empresa correctamente.


## 📅 Actualización Final - Diciembre 2026 (Cierre de Sesión)

### ✅ Backend (AppCheck.API)
- **Reportes STPS Mejorados:** El endpoint `GET /api/Checada/reporte` ahora devuelve el nombre de la Empresa, Sucursal y Punto de Lectura (en lugar de sus UUIDs) y ordena los registros por Empresa, Sucursal y Fecha.
- **EmployeeController:** El endpoint `GET /api/Employee` devuelve el `turnoId` actual (consulta en 2 pasos) para que el dropdown de edición lo pinte correctamente.
- **GeneradorController (Simulador):** Lógica robusta que respeta la tolerancia del turno, genera retardos aleatorios (si se pide), maneja turnos de 2 o 4 checadas (comida) y omite días feriados, vacaciones e incidencias justificadas.

### ✅ Admin (appcheck_Admin)
- **Exportación PDF STPS:** El reporte en PDF ahora se genera correctamente y agrupa los registros visualmente por **Empresa → Sucursal**, mostrando las checadas ordenadas cronológicamente.
- **Navegación Corregida:** El menú lateral (tanto el Drawer móvil como el Sidebar de escritorio) ya no deja la pantalla en blanco al regresar de Catálogos, Vacaciones o Simulador.
- **Edición de Empleados:** El dropdown de Turno ahora muestra el turno guardado al editar un empleado.
- **Simulador de Checadas:** Pantalla completamente funcional con filtros de fecha, sucursal, selección de empleados y opciones de simulación (retardos/faltas).
- **Localización:** Calendarios y botones (como "Guardar") configurados en español.

### 🚀 Script de Publicación
- Creado script `publicar_api.ps1` para compilar en Release, empaquetar los modelos ONNX y generar el ZIP de despliegue para IIS.


## 📅 Actualización - Diciembre 2026 (Finanzas, Roles y Add-ons)

### ✅ Backend (AppCheck.API)
- **Nuevas Entidades y Controladores de Finanzas:**
  - `Concepto`: Catálogo de lo que se vende.
  - `SuscripcionDetalle`: Relación de conceptos contratados.
  - `Pago`: Registro de abonos.
  - `FinanzasController`: Endpoints para Suscripciones, Pagos y Features.
  - `ConceptoController`: CRUD de conceptos.
- **Add-on del Simulador:**
  - Campo `TieneSimulador` en `Suscripcion`.
  - `GeneradorController` valida el add-on antes de generar checadas.
  - Endpoint `GET /api/finanzas/features/{cuentaId}` para consultar add-ons desde el frontend.
- **Límite de Empleados:**
  - `EmployeeController` valida que la empresa no exceda el límite de su suscripción.
- **Roles y Permisos:**
  - `UsuarioController` ajustado para que `TenantAdmin` solo cree usuarios en su cuenta y `SuperAdmin` pueda crear el usuario master de cualquier empresa.
  - `FinanzasController` protegido para que solo `SuperAdmin` acceda a información financiera.

### ✅ Admin (appcheck_Admin)
- **Pantallas Nuevas:**
  - `FinanzasScreen`: 3 pestañas (Suscripción, Pagos, Conceptos) con CRUD básico.
  - `UsuariosScreen`: CRUD de usuarios con selección de rol y sucursal.
- **Menú Lateral (Sidebar y Drawer):**
  - Reestructurado con acordeones (`ExpansionTile`).
  - Agrupación: Configuración, Capital Humano, Operación, Reportes, Finanzas.
  - El módulo de Simulador solo aparece si la empresa tiene el add-on (`_tieneSimulador`).
- **Servicios:**
  - `api_service.dart` con métodos para Finanzas, Features y Usuarios.

### ⏳ Pendientes para la próxima sesión
1.  **Terminar el módulo de Finanzas:**
    - Pantalla para armar una Suscripción seleccionando conceptos.
    - Pantalla de Cuenta Corriente (Cargos vs. Abonos).
    - Módulo de Corte (emitir factura y enviar por correo).
2.  **Refinar permisos de roles:**
    - Ocultar Finanzas a `TenantAdmin` y `SucursalAdmin` en el menú.
    - Ocultar botones de crear/editar en `UsuariosScreen` si el rol es `RH`.
3.  **Datos Fiscales a nivel Empresa:**
    - Mover los campos fiscales de Sucursal a Cuenta (Empresa).
    - Agregar la bandera `FacturacionPorSucursal`.
4.  **Conectar `CuentaId` dinámicamente:**
    - En lugar de hardcodear el ID de AppCheck, leerlo del token/sesión del usuario logueado.


## 📅 Actualización - Diciembre 2026 (Finanzas y Corte)

### ✅ Backend (AppCheck.API)
- **Nuevas Entidades de Finanzas:**
  - `Concepto`: Catálogo de lo que se vende (ej. "Suscripción Base", "Simulador").
  - `SuscripcionDetalle`: Relación de conceptos contratados por una suscripción.
  - `Pago`: Registro de abonos de los clientes.
  - `Cargo`: Registro de cargos mensuales generados por el corte.
- **Nuevos Controladores:**
  - `ConceptoController`: CRUD del catálogo de conceptos.
  - `FinanzasController`: Endpoints para Suscripciones, Pagos y Features (add-ons).
  - `FacturacionController`: Generación de corte mensual y facturación masiva.
- **Validaciones de Negocio:**
  - `EmployeeController` valida que la empresa no exceda el límite de empleados de su suscripción.
  - `GeneradorController` valida que la empresa tenga el add-on del Simulador.
  - `UsuarioController` ajustado para jerarquía de roles (SuperAdmin, TenantAdmin, SucursalAdmin, RH).

### ✅ Admin (appcheck_Admin)
- **Pantallas Nuevas de Finanzas:**
  - `ConceptosScreen`: Catálogo independiente de conceptos.
  - `SuscripcionesScreen`: Suscripción por empresa (selección de conceptos).
  - `CuentaCorrienteScreen`: Registro de pagos y abonos.
  - `CorteScreen`: Generación de cargos masivos y facturación.
- **Empresas:**
  - `EmpresasScreen` con campos fiscales (RFC, Razón Social, Régimen Fiscal, etc.).
  - Switch de **Facturación por Sucursal**.
- **Menú Lateral:**
  - Reestructurado con acordeones (`ExpansionTile`).
  - Agrupación: Configuración, Capital Humano, Operación, Reportes, Finanzas.
  - El módulo de Simulador solo aparece si la empresa tiene el add-on.

### ⏳ Pendientes para la próxima sesión
1.  **Armado de Suscripciones:** Implementar el modal para seleccionar conceptos del catálogo y guardar la suscripción.
2.  **Integración de CFDI:** Conectar con un PAC (Facturama, SW Sapien) para timbrar las facturas y enviarlas por correo.
3.  **Generación de PDF/Excel del estado de cuenta:** Para enviar a los clientes.
4.  **Conectar `CuentaId` dinámicamente:** Leer el ID de la empresa desde el token/sesión del usuario logueado (en lugar de hardcodearlo en el menú).


## 📅 Actualización - Diciembre 2026 (Suscripciones por Sucursal y Finanzas)

### ✅ Backend (AppCheck.API)
- **Entidades de Finanzas:**
  - `Concepto`: Catálogo de lo que se vende (global o por empresa).
  - `SuscripcionDetalle`: Relación de conceptos contratados.
  - `Cargo`: Registro de cargos mensuales generados por el corte.
  - `Pago`: Registro de abonos de los clientes.
- **Modificaciones Clave:**
  - `Suscripcion.SucursalId` ahora es **obligatorio**. Toda suscripción se liga a una sucursal.
  - `Suscripcion.TieneSimulador` (Add-on) para habilitar el módulo de simulación.
- **Controladores:**
  - `ConceptoController`: CRUD completo (crear, editar, eliminar).
  - `FinanzasController`: CRUD de Suscripciones (con detalles), Pagos y Features.
  - `FacturacionController`: Generación de corte mensual y facturación masiva.
  - `EmployeeController`: Valida límite de empleados **por sucursal** (Alta y Edición con cambio de sucursal).
  - `GeneradorController`: Valida que la empresa tenga el add-on del Simulador.
  - `UsuarioController`: Jerarquía de roles (SuperAdmin, TenantAdmin, SucursalAdmin, RH).

### ✅ Admin (appcheck_Admin)
- **Pantallas Nuevas/Actualizadas:**
  - `ConceptosScreen`: CRUD completo del catálogo.
  - `SuscripcionesScreen`: Visualización de la suscripción por sucursal.
  - `CuentaCorrienteScreen`: Registro de pagos.
  - `CorteScreen`: Generación de cargos masivos.
  - `EmpresasScreen`: Datos fiscales a nivel empresa y switch de facturación por sucursal.
- **Menú Lateral:**
  - Reestructurado con acordeones (`ExpansionTile`).
  - Agrupación: Configuración, Capital Humano, Operación, Reportes, Finanzas.
  - El módulo de Simulador solo aparece si la empresa tiene el add-on.

### ⏳ Pendientes para la próxima sesión
1.  **Armado de Suscripciones (Frontend):** Implementar el modal para seleccionar la sucursal y los conceptos del catálogo (el backend ya está listo).
2.  **Edición de Empresas:** Verificar que los datos fiscales se guarden y se muestren correctamente al editar.
3.  **Integración de CFDI:** Conectar con un PAC (Facturama, SW Sapien) para timbrar facturas y enviarlas por correo.
4.  **Generación de PDF/Excel de Estados de Cuenta:** Para enviar a los clientes.
5.  **Conexión dinámica de `CuentaId` y `SucursalId`:** Leerlos desde el token/sesión del usuario logueado, en lugar de hardcodearlos.


## 📅 Actualización - Diciembre 2026 (Cierre de Sesión)

### ✅ Backend (AppCheck.API)
- **Autenticación:**
  - `AuthController` y `JwtService` corregidos para usar SHA256 y incluir `UsuarioId`, `CuentaId`, `Rol`, `Empresa` y `Sucursal` en el token.
  - Login estable con contraseñas hasheadas.
- **Finanzas:**
  - `FinanzasController`: Edición de suscripción corregida (sin error de concurrencia).
  - Cuenta Corriente y Corte con endpoints actualizados para Empresa y Sucursal.
- **Usuarios:**
  - `UsuarioController`: Roles globales (SuperAdmin/Vendedor) con filtros por empresa.
  - Validación de permisos para creación de usuarios.
- **Empresas:**
  - `EmpresaController`: Asignación automática de `VendedorId` al crear empresas (para Vendedores).

### ✅ Admin (appcheck_Admin)
- **Suscripciones:** Edición corregida (envía `PlanId`, `SucursalId` y `CuentaId`).
- **Cuenta Corriente:** Dropdowns de Empresa y Sucursal para SuperAdmin/Vendedor.
- **Corte:** Dropdowns de Empresa y Sucursal para SuperAdmin/Vendedor.
- **Usuarios:** Roles globales y filtros por empresa.
- **Contexto Global:** Guardado en `SharedPreferences` y mostrado en el `AppBar`.

### ⏳ Pendientes para la próxima sesión
1.  **Probar flujo completo:** Vendedor crea empresa, asigna usuarios, arma suscripciones, registra pagos y genera corte.
2.  **Validar datos fiscales:** Asegurar que se guarden y muestren correctamente en Empresas y Sucursales.
3.  **Módulo de Facturación (CFDI):** Integrar timbrado y envío por correo.
4.  **Generación de PDF/Excel de Estados de Cuenta.**
