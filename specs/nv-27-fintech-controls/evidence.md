# NV-27 — Evidencia: controles de seguridad de nivel fintech

| Campo | Valor |
| --- | --- |
| ID | NV-27 |
| Documento | `evidence.md` |
| Versión | 1.0.0 |
| Fecha | 2026-11-30 |
| Autorización | «Apruebo y EJECUTA» — Victor Manuel Jose Jose, 2026-11-30: NV-27 1.0.0 con D1–D7 (M-BE-096) y T01–T09 |
| Rama | `feat/nv-27-controles-fintech` (spec en el PR #109) |
| Resultado | **🟡 5 de 9 tasks (código y pruebas)**: T01, T02, T03, T06 y T08. T04, T05, T07 y T09 esperan el merge, «OK PARA APPLY», la carga de secretos y el despliegue |

## 1. Cambios por capa

| Capa | Archivos | Cambio |
| --- | --- | --- |
| Domain | `UserMfa.cs` (nuevo), `Moderation.cs`, `RefreshToken.cs` | Segundo factor del usuario; `AuditEvent` con `Sequence`, `PrevHash` y `Hash`; la sesión guarda si se abrió con MFA |
| Application (común) | `MfaCrypto.cs` (nuevo), `AuditLog.cs` (nuevo), `RateLimitKeys.cs` | TOTP RFC 6238, cifrado AES-256-GCM con HKDF y el usuario como datos asociados, códigos de recuperación con PBKDF2, cadena SHA-256 de la bitácora y su verificación |
| Application (casos de uso) | `MfaService.cs` (nuevo), `LoginService.cs`, `SessionService.cs`, `ModerationServices.cs` | Inscripción, confirmación, estado, desactivación y segundo paso del login; el login con MFA lanza el reto (202); la sesión y el refresh llevan `mfa`; `StaffService.RequireAsync` exige `amr=mfa`; la bitácora se escribe encadenada |
| Puertos | `IMfaPorts.cs` (nuevo), `IJwtTokenService.cs`, `IModerationRepositories.cs` | `IUserMfaRepository`, `IMfaChallengeStore`, `ISessionAssurance`; JWT con `mfa`; bitácora encadenada |
| Infrastructure | `MongoUserMfaRepository.cs`, `RedisMfaChallengeStore.cs` (nuevos), `JwtTokenService.cs`, `JwtOptions.cs`, `MongoModerationRepositories.cs`, `MongoRefreshTokenStore.cs` | Colección `user_mfa` (único por usuario); retos en Redis con script Lua (intentos atómicos y TTL); JWT con `amr` y `kid`, y llave anterior para rotar; índice único parcial de `sequence` en `audit_events` |
| Host | `MfaEndpoint.cs`, `MfaConfiguration.cs` (nuevos), `LoginEndpoint.cs`, `AdminEndpoint.cs`, `LoginConfiguration.cs`, `UserResourceProblems.cs`, `Program.cs` | 5 rutas de MFA, 202 del login, `GET /admin/audit/verify`, `JWT_PREVIOUS_SIGNING_KEY`, textos de error y comando `--verify-audit`. En Production el MFA del staff no se puede apagar por configuración |
| Infraestructura (Terraform) | `security.tf` (nuevo), `variables.tf`, `outputs.tf` | Key Vault Standard (RBAC, soft delete, purge protection) con roles de lectura para la app y de administración para el operador; identidad `id-thehouse-u2-monitor` con OIDC desde `main` y rol `Log Analytics Reader`. **Sin aplicar** |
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

## 4. Pendiente (orden de ejecución)

1. Merge de la spec (#109) y de este PR. El CD **todavía no** se aprueba.
2. `terraform plan` → «OK PARA APPLY» → Key Vault e identidad de monitoreo (T04 y T07). El plan conserva las 2 réplicas de la ventana de evaluación.
3. Victor carga los secretos en Key Vault (incluido `mfa-encryption-key`, 32 bytes en base64) y cambia la Container App a `keyvaultref:` y `Mfa__EncryptionKey`. **Debe hacerse antes de aprobar el CD**, o el staff no podrá entrar.
4. Aprobar el CD.
5. El staff inscribe su MFA.
6. Rotar Atlas, Upstash y la llave JWT con traslape (T05).
7. Variables del repositorio para el monitoreo y primera corrida (T07).
8. Prueba real en Azure (`.azure-check`) y cierre de esta evidencia (T09).
