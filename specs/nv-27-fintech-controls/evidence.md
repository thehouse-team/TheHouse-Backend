# NV-27 — Evidencia: controles de seguridad de nivel fintech

| Campo | Valor |
| --- | --- |
| ID | NV-27 |
| Documento | `evidence.md` |
| Versión | 1.0.0 |
| Fecha | 2026-11-30 |
| Autorización | «Apruebo y EJECUTA» — Victor Manuel Jose Jose, 2026-11-30: NV-27 1.0.0 con D1–D7 (M-BE-096) y T01–T09 |
| Rama | `feat/nv-27-controles-fintech` (spec en el PR #109) |
| Resultado | **✅ 9 de 9 tasks**: T01–T09 en producción, con prueba real 9/9 en Azure (§4) y rotación completa de la llave JWT, Atlas y Upstash (§4, rotación) |
| Despliegue | `d67fe0d` (merge de #110), CD [46524528613](https://github.com/thehouse-team/TheHouse-Backend/actions/runs/46524528613), aprobado por Victor el 2026-11-30 |

## 1. Cambios por capa

| Capa | Archivos | Cambio |
| --- | --- | --- |
| Domain | `UserMfa.cs` (nuevo), `Moderation.cs`, `RefreshToken.cs` | Segundo factor del usuario; `AuditEvent` con `Sequence`, `PrevHash` y `Hash`; la sesión guarda si se abrió con MFA |
| Application (común) | `MfaCrypto.cs` (nuevo), `AuditLog.cs` (nuevo), `RateLimitKeys.cs` | TOTP RFC 6238, cifrado AES-256-GCM con HKDF y el usuario como datos asociados, códigos de recuperación con PBKDF2, cadena SHA-256 de la bitácora y su verificación |
| Application (casos de uso) | `MfaService.cs` (nuevo), `LoginService.cs`, `SessionService.cs`, `ModerationServices.cs` | Inscripción, confirmación, estado, desactivación y segundo paso del login; el login con MFA lanza el reto (202); la sesión y el refresh llevan `mfa`; `StaffService.RequireAsync` exige `amr=mfa`; la bitácora se escribe encadenada |
| Puertos | `IMfaPorts.cs` (nuevo), `IJwtTokenService.cs`, `IModerationRepositories.cs` | `IUserMfaRepository`, `IMfaChallengeStore`, `ISessionAssurance`; JWT con `mfa`; bitácora encadenada |
| Infrastructure | `MongoUserMfaRepository.cs`, `RedisMfaChallengeStore.cs` (nuevos), `JwtTokenService.cs`, `JwtOptions.cs`, `MongoModerationRepositories.cs`, `MongoRefreshTokenStore.cs` | Colección `user_mfa` (único por usuario); retos en Redis con script Lua (intentos atómicos y TTL); JWT con `amr` y `kid`, y llave anterior para rotar; índice único parcial de `sequence` en `audit_events` |
| Host | `MfaEndpoint.cs`, `MfaConfiguration.cs` (nuevos), `LoginEndpoint.cs`, `AdminEndpoint.cs`, `LoginConfiguration.cs`, `UserResourceProblems.cs`, `Program.cs` | 5 rutas de MFA, 202 del login, `GET /admin/audit/verify`, `JWT_PREVIOUS_SIGNING_KEY`, textos de error y comando `--verify-audit`. En Production el MFA del staff no se puede apagar por configuración |
| Infraestructura (Terraform) | `security.tf` (nuevo), `variables.tf`, `outputs.tf` | Key Vault Standard (RBAC, soft delete, purge protection) con roles de lectura para la app y de administración para el operador; identidad `id-thehouse-u2-monitor` con OIDC desde `main` y rol `Log Analytics Reader`. Aplicado el 2026-11-30 (§4) |
| CI/CD | `.github/workflows/security-monitor.yml`, `.github/security/monitor.py` (nuevos) | Revisión diaria de 8 señales con umbrales; issue con conteos |
| Documentación | `docs/seguridad/rotacion-credenciales.md`, `docs/seguridad/respuesta-incidentes.md` (nuevos), `docs/arquitectura/modulos.md`, `scripts/db/01-schema.mongodb.js` | Runbooks de rotación e incidentes; módulo Identity con `user_mfa`; script de base de datos regenerado (36 colecciones) |

## 2. Pruebas (local, 2026-11-30)

| Comando | Resultado |
| --- | --- |
| `dotnet build TheHouse.slnx -c Release -warnaserror` | 0 advertencias, 0 errores |
| `dotnet test TheHouse.slnx -c Release` | **1,427/1,427**: unitarias 470 (11 nuevas), integración 774 (4 nuevas de MFA), seguridad 183 (1 nueva) |
| `terraform fmt -check` y `terraform validate` | OK |

| Prueba nueva | Qué demuestra |
| --- | --- |
| `MfaCryptoTests` (11) | Los 6 vectores oficiales del RFC 6238 (SHA-1); ventana ±1 y anti-repetición; Base32 y URI `otpauth://`; códigos de recuperación únicos guardados solo como hash; el secreto cifrado no se descifra con otro usuario; la cadena detecta un evento alterado, borrado o falsificado |
| `MfaHttpTests.Enrollment_and_two_step_login…` | Contraseña obligatoria (403 `password_mismatch`); confirmación; 10 códigos de recuperación; el secreto se guarda cifrado; login 202 con reto y sin tokens; el código ya usado se rechaza; tokens con `amr=mfa`; reto de un solo uso; código de recuperación de un solo uso; desactivar con contraseña y código; ningún secreto, código ni reto en los logs |
| `MfaHttpTests.Wrong_codes_lock…` | 409 `mfa_already_enabled`; reto inexistente o mal formado 401; 5 códigos malos bloquean con 429 y `Retry-After`; evento `mfa.locked`; reto vencido 401 |
| `MfaHttpTests.Staff_routes_require…` | Admin sin MFA: 403 `mfa_required`; usuario sin rol: 403 `role_required`; con MFA: 200; el staff no puede desactivar su MFA; el refresh conserva `amr=mfa` |
| `MfaHttpTests.Audit_chain_verifies…` | Evento inicial que sella 1 evento anterior; verificación 200 con `verified: true`; alterar un evento la rompe en su `sequence` |
| `JwtSecurityTests.Rotation_keeps_previous_tokens_valid…` | `kid` distinto por llave y sin revelarla; la llave anterior valida durante el traslape y deja de valer después; `amr` = `pwd` y `mfa`; llave anterior igual a la actual se rechaza en la configuración |
| Pruebas existentes ajustadas | El MFA del staff se apaga en las fábricas de prueba que no son de NV-27; `Staff_service_requires_roles_and_audits_grants` ahora espera el evento inicial y verifica la cadena; listas de rutas del OpenAPI con las 5 rutas nuevas; arquitectura con `user_mfa`, `MfaService` y `MfaDeletionParticipant` (las 8 aristas entre módulos no cambian) |

## 3. Seguridad y coherencia

- **Secretos:** nunca en claro. El secreto TOTP va cifrado (AES-256-GCM, llave derivada por HKDF de `mfa-encryption-key`, el usuario como datos asociados). Los códigos de recuperación se guardan como PBKDF2-SHA256 con sal y del reto solo se guarda su hash. Comparaciones en tiempo constante.
- **Fallo cerrado:** sin la llave de MFA, Redis o MongoDB, el MFA responde 503 y no entrega tokens, y el staff sigue sin poder usar sus rutas.
- **Arquitectura (NV-01-R13):** `MfaService` pertenece a Identity y usa puertos de Moderation (`IStaffRoleRepository`, `IAuditRepository`). `StaffService` lee el MFA con el puerto `ISessionAssurance`. Sin aristas nuevas entre módulos.
- **Contrato:** el 200 del login no cambia; el 202 solo aparece si el usuario activa MFA, así que Mobile no tiene que cambiar nada.
- **Terraform:** `#trivy:ignore:AVD-AZU-0013` solo en el Key Vault, justificado: Container Apps en plan de consumo no tiene IP fija ni es servicio de confianza, y el endpoint privado cuesta (§5).

## 4. Ejecución en Azure (2026-11-30)

No se leyó ni se mostró ningún valor de secreto. Los valores los generó o copió Victor con un script local de operación (fuera de git) que los escribe en Key Vault desde un archivo temporal que se borra al instante. Las verificaciones usan solo nombres, versiones, fechas y códigos HTTP.

| # | Paso | Autorización | Resultado |
| --- | --- | --- | --- |
| 1 | Terraform: identidad `id-thehouse-u2-monitor`, credencial OIDC desde `main` y rol `Log Analytics Reader` | «OK PARA APPLY» | 3 recursos creados. El Key Vault falló con `MissingSubscriptionRegistration` |
| 2 | Registrar el proveedor `Microsoft.KeyVault` en la suscripción (sin costo) | «Autorizo registrarlo» | `Registered` |
| 3 | Terraform: Key Vault `kv-thehouse-u2` (Standard, RBAC, purge protection, borrado suave de 7 días), `Key Vault Secrets User` para la identidad de la app y `Key Vault Secrets Officer` para el operador | «OK PARA APPLY» (plan nuevo: 3 to add, 0 to change, 0 to destroy) | Terraform marcó error justo después de crear el vault, que aún no respondía. Se importó al estado y se aplicaron los 2 roles del mismo plan: 2 added, 0 changed, 0 destroyed |
| 4 | Victor genera la llave del MFA (32 bytes aleatorios), la carga como `mfa-encryption-key` y la Container App la lee en `Mfa__EncryptionKey` | Antes de aprobar el CD | Hecho; el valor nunca se imprimió |
| 5 | CD de `d67fe0d` | Aprobación de Victor | Desplegado a las 22:56 UTC en `ca-thehouse-u2--cd67fe0d-103-1` con 2 réplicas; las rutas de MFA responden 401 sin sesión |
| 6 | Variables del repositorio (identificadores, no secretos) y primera corrida manual de `security-monitor.yml` | — | Run [46534148769](https://github.com/thehouse-team/TheHouse-Backend/actions/runs/46534148769): success (23:10 UTC) |
| 7 | Fase `migrar`: `mongodb-uri`, `redis-connection`, `firebase-service-account`, `genai-service-key` y `media-document-master-key` copiados a Key Vault, y la Container App cambiada a `keyvaultref:` con la identidad de la app | — | Copiados a las 23:22 UTC. El script se cortó antes de reiniciar porque PowerShell 5.1 con `Stop` trató un aviso de `az` en stderr como error. Se corrigió el script (`Continue`, pasos idempotentes que se saltan las referencias ya hechas y fase `reiniciar`) |
| 8 | Fase `reiniciar` | — | `/health/ready` 200: la app arranca leyendo de Key Vault |
| 9 | Fase `jwt`: la llave actual pasa a `jwt-previous-signing-key` (`JWT_PREVIOUS_SIGNING_KEY`) y se genera una nueva en `jwt-signing-key` | — | 23:29 UTC, revisión `ca-thehouse-u2--0000023`; `/health/ready` 200. Los tokens nuevos llevan el `kid` nuevo y los anteriores siguen válidos durante el traslape |
| 10 | Verificación final (23:41 UTC) | — | Los 7 secretos de la app y la llave anterior son referencias a Key Vault; revisión `0000023` con 2 réplicas; `/health/ready`, `/api/v1/universities` y `/api/v1/rooms/search` en 200 |

### Prueba real del MFA del staff (T09, 2026-12-01)

La cuenta revisora de prueba (M-BE-094) activó su MFA en la consola local de revisión: clave en una app de autenticación, código de confirmación y 10 códigos de recuperación. Después Victor corrió la prueba HTTP real (script local de operación, que pide el código sin mostrarlo y no imprime tokens):

| # | Comprobación | Resultado |
| --- | --- | --- |
| 1 | Login con contraseña → 202 con reto y sin tokens | ✅ HTTP 202 |
| 2 | Segundo paso con el código → 200 con tokens | ✅ HTTP 200 |
| 3 | Access token con `amr` = `pwd` + `mfa` | ✅ |
| 4 | Encabezado con `kid` (rotación de llaves) | ✅ Presente |
| 5 | El reto ya no sirve (un solo uso) | ✅ HTTP 401 |
| 6 | Cola de revisión con MFA | ✅ HTTP 200 |
| 7 | MFA activo y obligatorio para el staff | ✅ HTTP 200, 10 códigos de recuperación |
| 8 | El staff no puede desactivar su MFA | ✅ HTTP 403 |
| 9 | El refresh conserva el MFA | ✅ Refresh 200 y cola 200 |

Resultado: **9/9 PASS**, con la llave JWT rotada y 2 réplicas.

### Rotación de credenciales (T05)

| Credencial | Estado |
| --- | --- |
| Llave JWT | ✅ Rotada con traslape (23:29 UTC) y cerrada con la fase `jwt-fin` el 2026-12-01 a las 02:07 UTC: sin `JWT_PREVIOUS_SIGNING_KEY`, sin el secreto en la Container App y la llave anterior deshabilitada en Key Vault. Verificado por metadatos; `/health/ready` 200 |
| Contraseña de Atlas (`thehouse-backend`) | ✅ Rotada el 2026-12-01: el responsable de Atlas cambió la contraseña y Victor la cargó en el mismo momento con la fase `atlas` (versión nueva de `mongodb-uri` a las 17:30 UTC, reinicio y `/health/ready` 200). La cadena se compartió por un canal de un solo uso, nunca por chat |
| Contraseña de Upstash | ✅ Rotada el 2026-12-01 con la fase `upstash` (versión nueva de `redis-connection` a las 17:37 UTC, reinicio y `/health/ready` 200) |

**Regla operativa:** la contraseña de Atlas o de Upstash no se cambia en su consola sin cargar la cadena nueva en Key Vault en el mismo paso. Si no, la API sigue viva solo mientras duren sus conexiones abiertas y falla en el siguiente reinicio o revisión.

## 5. Cierre

Verificación del 2026-12-01 a las 17:56 UTC, sin leer valores: `mongodb-uri` y `redis-connection` con 2 versiones cada una (la nueva de ese día); revisión `ca-thehouse-u2--c5ee00d1-111-2` sana con 2 réplicas; `/health/ready`, `/api/v1/universities` y `/api/v1/rooms/search` en 200. Con la rotación de Atlas se cierra el riesgo de M-BE-088 (contraseña expuesta en una conversación).

**Resultado: ✅ NV-27 9 de 9 tasks.**

**Seguimiento opcional (higiene):** las versiones anteriores de `mongodb-uri` y `redis-connection` siguen habilitadas en Key Vault. Ya no sirven porque Atlas y Upstash rechazan esas contraseñas, pero se pueden deshabilitar con `az keyvault secret set-attributes --enabled false` en la versión vieja.
