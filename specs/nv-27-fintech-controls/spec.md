# NV-27 — Controles de seguridad de nivel fintech

| Campo | Valor |
| --- | --- |
| ID | NV-27 |
| Documento | `spec.md` |
| Versión | 1.0.0-borrador |
| Fecha | 2026-11-30 |
| Estado documental | **✅ APROBADA** |
| Aprobación humana | Victor Manuel Jose Jose — 2026-11-30 («Apruebo y EJECUTA»: aprobación de 1.0.0 con las decisiones D1–D7 de la §13 y «EJECUTA» de T01–T09; rutas de la §18) |
| Estado de ejecución | **🟡 EN EJECUCIÓN — 1.0.0: 7 de 9 tasks (2026-11-30): código, Key Vault, bitácora y monitoreo en producción; T05 parcial (llave JWT rotada; Atlas y Upstash diferidos por decisión de Victor, M-BE-098) y T09 espera el MFA de la cuenta revisora** |
| Autoridad | `constitution.md` → `AGENTS.md` → `memoria.md` |
| Requerimientos de origen | Revisión de seguridad DevSecOps del 2026-11-30: «¿la seguridad está al nivel de aplicaciones bancarias o fintech?» → No (MFA, gestión de llaves, rotación, auditoría y monitoreo) |
| No funcionales | RNF-02 (privacidad), RNF-09 (seguridad), RNF-19 (datos sensibles) |
| Plan | `plan.md` 1.0.0-borrador |
| Tasks | `task.md` 1.0.0-borrador |
| Módulos | Identity (MFA), Moderation (bitácora y staff); infraestructura (Key Vault y monitoreo) |
| Precondición | NV-04/NV-05/NV-06 (autenticación y sesiones), NV-10 (refresh), NV-21 (staff y bitácora), NV-03 (Terraform y observabilidad) desplegadas |
| Relación | Endurece la autenticación de NV-05, el acceso del staff de NV-21 y el manejo de secretos de NV-03 (M-BE-038) |

Spec en borrador para revisión humana. No autoriza código, paquetes, índices, colecciones, workflows ni cambios en Azure: la ejecución requiere aprobación documental y la autorización «EJECUTA» con versión, tasks y rutas.

## 1. Contexto

La revisión de seguridad del 2026-11-30 calificó el backend con ~78 % de controles DevSecOps y concluyó que **no** está al nivel de una aplicación bancaria o fintech. De lo que falta, una parte es alcanzable con el presupuesto del proyecto y otra no:

| Control de nivel fintech | Situación actual | ¿En esta spec? |
| --- | --- | --- |
| Autenticación multifactor | No existe | ✅ TOTP (R01) |
| Gestión de llaves y secretos | Secretos de la Container App, sin bóveda ni rotación | ✅ Azure Key Vault (R02) |
| Rotación de credenciales | Contraseña de Atlas expuesta y sin rotar (riesgo aceptado en M-BE-088) | ✅ Rotación y dos llaves JWT (R03) |
| Bitácora inalterable | `audit_events` sin protección contra cambios | ✅ Cadena de hashes (R04) |
| Monitoreo y respuesta a incidentes | Telemetría sin alertas de seguridad | ✅ Monitoreo diario y runbook (R05) |
| WAF, HSM dedicado, red privada para la BD | No existen | ❌ Tienen costo (§5) |
| Certificación PCI DSS o SOC 2 | No existe | ❌ Requiere auditoría externa (§5) |

## 2. Objetivo

Implementar los controles de nivel fintech que caben en el presupuesto: **MFA**, **bóveda de secretos**, **rotación de credenciales**, **bitácora inalterable** y **monitoreo con respuesta a incidentes**, con pruebas y evidencia, para poder afirmar con evidencia: «controles de seguridad de nivel fintech implementados, sin certificación formal».

## 3. Precondiciones

- Autenticación JWT con refresh, revocación en Redis y logout (NV-05, NV-06, NV-10) en producción.
- Roles `reviewer` y `admin` en `staff_roles`, asignados por CLI, y bitácora `audit_events` (NV-21).
- Terraform de NV-03 con identidad administrada de la app (`id-thehouse-u2-app`) y del CD (`id-thehouse-u2-deploy`).
- Log Analytics y Application Insights (NV-03 T11/T12).

## 4. Alcance

1. **MFA con TOTP (RFC 6238)**: inscripción, confirmación, códigos de recuperación, login en dos pasos y desactivación; **obligatorio para el staff** (`reviewer` y `admin`) y opcional para estudiantes y arrendadores.
2. **Azure Key Vault**: los 6 secretos actuales y la llave nueva de MFA pasan a la bóveda; la Container App los lee por referencia con su identidad administrada.
3. **Rotación de credenciales**: soporte de dos llaves de firma JWT (`kid`) para rotar sin cerrar sesiones; rotación de Atlas, Upstash y la llave JWT; procedimiento y registro de rotaciones.
4. **Bitácora inalterable**: cada evento de `audit_events` encadena el hash del anterior; verificación por endpoint y por línea de comandos.
5. **Monitoreo de seguridad y respuesta a incidentes**: revisión diaria automática de señales de seguridad en Log Analytics que abre un issue si pasa los umbrales, más un runbook de incidentes.

## 5. Fuera de alcance

| Elemento | Motivo |
| --- | --- |
| WAF (Azure Front Door o Application Gateway) | ~$35 USD/mes o más; rompe COST-001. Cloudflare gratis necesita un dominio propio |
| HSM dedicado (Azure Managed HSM) | ~$3 USD por hora. Key Vault Standard protege las llaves con HSM compartido de Microsoft |
| Red privada para MongoDB y Redis | Private Link solo existe en Atlas M10+ y planes de pago de Redis; el endpoint privado de Key Vault cuesta ~$7 USD/mes |
| Certificaciones PCI DSS, SOC 2 o ISO 27001 | Las otorga un auditor externo, con costo y meses de proceso |
| Verificación de correo y recuperación de contraseña | Necesitan un proveedor de correo (costo por mensaje); se propone por separado |
| MFA por SMS | Costo por mensaje y riesgo de SIM swap; TOTP es el estándar recomendado (NIST SP 800-63B) |
| Pantallas de MFA en Mobile | El MFA es opcional para usuarios; el §6.1 queda listo para que Mobile lo integre después |
| Cifrar de nuevo los documentos con una llave maestra nueva | Exige recifrar todos los documentos; se documenta como rotación futura |

## 6. Contrato HTTP

Prefijo `/api/v1`. Cuerpos JSON en camelCase; respuestas de MFA con `Cache-Control: no-store`; errores `problem+json` con `code`.

| Método | Ruta | Acceso | Descripción | Respuestas |
| --- | --- | --- | --- | --- |
| POST | `/api/v1/users/me/mfa/setup` | Usuario + contraseña | Genera el secreto TOTP pendiente; devuelve el secreto y la URI `otpauth://` | 200, 400, 401, 409, 429, 503 |
| POST | `/api/v1/users/me/mfa/confirm` | Usuario | Activa el MFA con el primer código válido; devuelve 10 códigos de recuperación (una sola vez) | 200, 400, 401, 409, 429, 503 |
| GET | `/api/v1/users/me/mfa` | Usuario | Estado del MFA | 200, 401, 429, 503 |
| DELETE | `/api/v1/users/me/mfa` | Usuario + contraseña + código | Desactiva el MFA (el staff no puede) | 204, 400, 401, 403, 409, 429, 503 |
| POST | `/api/v1/auth/login` | Público | **Sin cambios** para usuarios sin MFA. Con MFA activo responde **202** con `{ mfaRequired: true, mfaToken, expiresIn }` en vez de tokens | 200, 202, 400, 401, 403, 429, 503 |
| POST | `/api/v1/auth/mfa/verify` | Público con `mfaToken` | Segundo paso: código TOTP o de recuperación; devuelve los mismos tokens que el login | 200, 400, 401, 429, 503 |
| GET | `/api/v1/admin/audit/verify` | `admin` con MFA | Verifica la cadena de la bitácora | 200, 401, 403, 429, 503 |

- `setup`: `{ password }` → `{ secret, otpauthUri, digits: 6, period: 30, algorithm: "SHA1" }`. El secreto pendiente vence en 10 minutos y reemplaza a otro pendiente.
- `confirm`: `{ code }` → `{ enabled: true, enabledAt, recoveryCodes: ["XXXX-XXXX", …] }`.
- `GET mfa`: `{ enabled, enabledAt, recoveryCodesLeft, required }`; `required` es `true` para el staff.
- `DELETE mfa`: `{ password, code }`; el staff recibe 403 `mfa_required_for_staff`.
- `auth/mfa/verify`: `{ mfaToken, code }` o `{ mfaToken, recoveryCode }` → `{ accessToken, tokenType, expiresIn, refreshToken, … }`, igual que el login.
- `admin/audit/verify`: `{ verified, events, firstSequence, lastSequence, brokenAtSequence: null | n }`.
- Códigos nuevos: `mfa_already_enabled`, `mfa_not_enabled`, `mfa_setup_expired`, `mfa_code_invalid`, `mfa_token_invalid`, `mfa_required` (403 en rutas de staff sin MFA en la sesión), `mfa_required_for_staff`.

## 6.1 Contrato para Mobile

Opcional para Mobile: los usuarios que no activen MFA siguen exactamente igual. Si Mobile integra el MFA:

```text
ENDPOINT     /api/v1/auth/login
METHOD       POST
AUTH         Público
REQUEST      { email, password }
RESPONSE     200 { accessToken, tokenType, expiresIn, refreshToken, … }   (sin MFA, como hoy)
             202 { mfaRequired: true, mfaToken, expiresIn: 300 }          (con MFA activo)
STATUS CODES 200, 202, 400, 401, 403, 429, 503
```

```text
ENDPOINT     /api/v1/auth/mfa/verify
METHOD       POST
AUTH         Público (mfaToken de un solo uso, 5 minutos)
REQUEST      { mfaToken, code } | { mfaToken, recoveryCode }
RESPONSE     200 { accessToken, tokenType, expiresIn, refreshToken, … }
STATUS CODES 200, 400, 401, 429, 503
```

```text
ENDPOINT     /api/v1/users/me/mfa/setup · /confirm · (GET) /users/me/mfa · (DELETE) /users/me/mfa
AUTH         Bearer JWT (usuario del token)
RESPONSE     ver §6; la app muestra un QR a partir de `otpauthUri` (sin servicios externos)
```

## 7. Módulo, datos propios e integración

| Aspecto | Detalle |
| --- | --- |
| Colección nueva | `user_mfa` (Identity): `userId`, `secretCipher`, `secretNonce`, `keyVersion`, `status` (`pending`/`enabled`), `pendingExpiresAt`, `lastUsedStep`, `recoveryCodeHashes[]`, `failedAttempts`, `lockedUntil`, `enabledAt`, `updatedAt`. Índice único `{ userId }` |
| Colección existente | `audit_events` (Moderation): campos nuevos `sequence`, `prevHash`, `hash`; índice único `{ sequence }` |
| Redis | `mfaToken` del login en dos pasos (hash, TTL 5 minutos, un solo uso) y contadores de intentos |
| JWT | Claim `amr` (`pwd` o `pwd mfa`) y encabezado `kid`; la sesión de refresh conserva el `amr` |
| Moderation → Identity | `StaffService` consulta el `amr` del token; sin dependencias nuevas de servicio a servicio (NV-01-R13) |
| NV-10 | La eliminación de cuenta borra `user_mfa` (participante de borrado de Identity) |
| NV-26 | El script de base de datos agrega `user_mfa` y los índices nuevos |
| Paquetes | Ninguno: HMAC-SHA1, AES-GCM, PBKDF2 y SHA-256 de .NET |

## 8. Modelo de datos

- **Secreto TOTP:** 20 bytes aleatorios, cifrados con AES-256-GCM y una llave derivada (HKDF) del secreto `mfa-encryption-key` de Key Vault; nunca se guarda ni se registra en claro.
- **Códigos de recuperación:** 10 códigos de 8 caracteres (alfabeto sin ambigüedades), guardados como PBKDF2-SHA256 con sal; cada uno se usa una vez.
- **Bitácora:** `hash = SHA-256(sequence | createdAt | actorId | action | targetType | targetId | reason | prevHash)` en formato canónico. El primer evento de la cadena es `audit.chain.started`, que sella el número de eventos anteriores y el id del último.

## 9. Reglas de negocio

1. **TOTP:** 6 dígitos, periodo de 30 s, SHA-1 (compatible con Google Authenticator, Microsoft Authenticator y similares), ventana de ±1 periodo; un código aceptado no se acepta otra vez (`lastUsedStep`).
2. **Intentos:** 5 códigos fallidos en 15 minutos bloquean la verificación del usuario 15 minutos (429). Cada `mfaToken` admite 5 intentos.
3. **Login en dos pasos:** la contraseña correcta con MFA activo no entrega tokens; entrega un `mfaToken` de un solo uso que vence en 5 minutos. El paso 2 crea la sesión con `amr = pwd mfa`.
4. **Staff:** todas las rutas `/api/v1/admin/*` exigen `amr` con `mfa`; sin él responden 403 `mfa_required`. El staff no puede desactivar su MFA. `--grant-role` sigue igual, pero el rol no se puede usar hasta inscribir el MFA.
5. **Recuperación:** usar un código de recuperación es como usar el TOTP; si quedan menos de 3, `GET mfa` lo indica.
6. **Desactivar o perder el dispositivo:** desactivar exige contraseña y código. Si el staff pierde su dispositivo, un `admin` le revoca el rol por CLI y lo vuelve a asignar tras una nueva inscripción. Todo queda en la bitácora.
7. **Bitácora:** solo se agrega; cada evento nuevo toma el siguiente `sequence` con un lock distribuido. La verificación recalcula la cadena y reporta el primer `sequence` alterado.
8. **Rotación JWT:** el token lleva `kid`; la validación acepta la llave actual y la anterior durante un periodo de traslape de 2 horas, para rotar sin cerrar sesiones.
9. **Bitácora de eventos nuevos:** se registran la inscripción y la desactivación del MFA, el login con MFA, los fallos que bloquean y la verificación de la cadena.

## 10. Seguridad

- Sin secretos, códigos TOTP, códigos de recuperación ni `mfaToken` en logs, respuestas de error o telemetría.
- `setup`, `confirm` y `DELETE` exigen la sesión del propio usuario (nunca `userId` del cliente); `setup` y `DELETE` piden la contraseña otra vez.
- Comparaciones en tiempo constante (`CryptographicOperations.FixedTimeEquals`).
- Rate limits: `setup` y `confirm` 5 por minuto por usuario; `auth/mfa/verify` 10 por minuto por IP y 5 intentos por `mfaToken`.
- Key Vault con autorización RBAC, soft delete y purge protection; la app solo lee (`Key Vault Secrets User`). Los valores los carga Victor con `az keyvault secret set` y no pasan por el repositorio, Terraform ni el estado de Terraform.
- El monitoreo usa OIDC y solo lectura de Log Analytics; los issues muestran conteos, nunca correos, IP ni tokens.
- Fallo cerrado: si Redis o MongoDB no responden durante el MFA, 503 y no se entregan tokens.

## 11. Errores

| Código | HTTP | Cuándo |
| --- | --- | --- |
| `mfa_already_enabled` | 409 | `setup` con MFA activo |
| `mfa_not_enabled` | 409 | `confirm` sin secreto pendiente, o `DELETE` sin MFA |
| `mfa_setup_expired` | 409 | `confirm` después de 10 minutos |
| `mfa_code_invalid` | 400 | Código TOTP o de recuperación incorrecto, o ya usado |
| `mfa_token_invalid` | 401 | `mfaToken` vencido, usado o inexistente |
| `mfa_required` | 403 | Ruta de staff sin MFA en la sesión |
| `mfa_required_for_staff` | 403 | El staff intenta desactivar su MFA |
| — | 429 | Demasiados intentos (`Retry-After`) |

## 12. Requisitos verificables

| ID | Requisito | Criterio de aceptación | Fase | Tasks |
| --- | --- | --- | --- | --- |
| NV-27-R01 | MFA con TOTP | Inscripción con contraseña, confirmación con el primer código, 10 códigos de recuperación de un solo uso, login en dos pasos con `mfaToken` de un solo uso, anti-repetición, bloqueo tras 5 fallos y desactivación con contraseña y código; vectores de prueba del RFC 6238 | F1 | T01, T02 |
| NV-27-R02 | MFA obligatorio para el staff | Las 17 rutas de `/admin/*` responden 403 `mfa_required` sin `amr=mfa`; el staff no puede desactivar el MFA; refresh conserva el `amr` | F1 | T03 |
| NV-27-R03 | Bóveda de secretos | Key Vault creado con Terraform (RBAC, soft delete, purge protection); la Container App lee los 7 secretos por referencia con su identidad; ningún valor en repositorio ni estado | F2 | T04 |
| NV-27-R04 | Rotación de credenciales | Dos llaves JWT con `kid` y traslape; contraseñas de Atlas y Upstash y llave JWT rotadas; procedimiento y registro de rotaciones; cierra el riesgo aceptado de M-BE-088 | F2 | T05 |
| NV-27-R05 | Bitácora inalterable | Cadena de hashes con `sequence` único; la verificación detecta un evento alterado, borrado o insertado; endpoint para `admin` y comando de CLI | F3 | T06 |
| NV-27-R06 | Monitoreo y respuesta a incidentes | Workflow diario con OIDC y solo lectura que revisa las señales del §9 y abre un issue con conteos si pasa los umbrales; runbook de incidentes | F3 | T07 |
| NV-27-R07 | Pruebas, seguridad y evidencia | Pruebas unitarias, de integración y de seguridad; prueba real en Azure; `evidence.md` con la declaración de controles y sus límites | F4 | T08, T09 |

## 13. Decisiones pendientes

Se registran en `memoria.md` (M-BE-096) al aprobarse.

| # | Tema | Propuesta | Estado |
| --- | --- | --- | --- |
| D1 | Método de MFA | TOTP (RFC 6238); sin SMS ni correo | APROBADO (M-BE-096) |
| D2 | Alcance | Obligatorio para `reviewer` y `admin`; opcional para estudiantes y arrendadores | APROBADO (M-BE-096) |
| D3 | Respuesta del login con MFA | 202 con `{ mfaRequired, mfaToken, expiresIn }`; el 200 de siempre no cambia | APROBADO (M-BE-096) |
| D4 | Key Vault | Azure Key Vault **Standard**: excepción a COST-001 por un costo estimado menor a $0.01 USD/mes (se cobra por operación y la app lee los secretos al arrancar cada revisión) | APROBADO (M-BE-096) |
| D5 | Rotación | Rotar las credenciales expuestas (reemplaza el riesgo aceptado de M-BE-088) y cada 90 días después | APROBADO (M-BE-096) |
| D6 | Monitoreo | GitHub Actions diario con OIDC; rol `Log Analytics Reader` para la identidad del CD | APROBADO (M-BE-096) |
| D7 | Bitácora | Cadena SHA-256 con `sequence` y lock distribuido; eventos anteriores sellados por `audit.chain.started` | APROBADO (M-BE-096) |

## 14. Costo — COST-001

| Componente | Costo | Condición |
| --- | --- | --- |
| MFA TOTP | $0 | Sin proveedor externo |
| Azure Key Vault Standard | ~$0.00–0.01 USD/mes | $0.03 USD por 10,000 operaciones; menos de 100 lecturas al mes. **Excepción a COST-001 (D4)** |
| Bitácora encadenada | $0 | Unos bytes más por evento en Atlas M0 |
| Monitoreo | $0 | GitHub Actions y consultas a Log Analytics dentro del plan |

Un plan gratuito, un crédito o una alerta de presupuesto no prueban por sí solos costo $0 (constitution §17).

## 15. Riesgos

| ID | Riesgo | Impacto | Mitigación |
| --- | --- | --- | --- |
| NV-27-RK01 | El staff pierde su dispositivo TOTP | Sin acceso de staff | Códigos de recuperación; revocar y reasignar el rol por CLI |
| NV-27-RK02 | Error al mover secretos a Key Vault | Caída al arrancar la revisión | Mover uno por uno y verificar `/health/ready`; la revisión anterior queda lista para rollback |
| NV-27-RK03 | Rotación de JWT sin traslape | Cierre de sesiones | Dos llaves con `kid` y traslape de 2 horas |
| NV-27-RK04 | Contención del lock de la bitácora | Latencia en acciones de staff | Lock corto; las acciones de staff son poco frecuentes |
| NV-27-RK05 | Tiempo hasta la evaluación (2026-12-03) | Entrega parcial | Orden del plan: MFA del staff y bitácora primero; Key Vault y rotación después |

## 16. Dependencias

- Victor: carga de secretos en Key Vault, rotación en Atlas y Upstash, «OK PARA APPLY» de Terraform y aprobación del CD.
- Compañero de GenAI: rotación de `genai-service-key`, si se incluye.
- Mobile: ninguna obligatoria (el MFA de usuario es opcional).

## 17. Trazabilidad y cobertura

| Métrica | Valor |
| --- | --- |
| Requisitos | 7 |
| Fases del plan | 4 |
| Tasks | 9 |
| Requisitos sin task | 0 |
| Tasks sin requisito | 0 |
| Tasks completadas | 5 |
| Estado documental | **✅ APROBADA** |
| Estado de ejecución | **🟡 EN EJECUCIÓN — 1.0.0: 7 de 9 tasks (2026-11-30): código, Key Vault, bitácora y monitoreo en producción; T05 parcial (llave JWT rotada; Atlas y Upstash diferidos por decisión de Victor, M-BE-098) y T09 espera el MFA de la cuenta revisora** |

## 18. Aprobación pendiente

Para aprobar se requiere la revisión humana de esta versión y la resolución (o aceptación explícita como PENDIENTE) de las decisiones D1–D7. Para ejecutar se requiere además «EJECUTA» con versión, tasks autorizadas y rutas permitidas (`TheHouse/`, `TheHouse.Application/`, `TheHouse.Domain/`, `TheHouse.Infrastructure/`, los tres proyectos de pruebas, `infra/terraform/`, `.github/workflows/security-monitor.yml`, `docs/seguridad/`, `scripts/db/` y `specs/nv-27-fintech-controls/`). Los cambios en Azure requieren además «OK PARA APPLY» y la carga de secretos la hace Victor.
