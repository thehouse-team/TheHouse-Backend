# NV-27 — Controles de seguridad de nivel fintech — Plan

| Campo | Valor |
| --- | --- |
| ID | NV-27 |
| Documento | `plan.md` |
| Versión | 1.0.0-borrador |
| Fecha | 2026-11-30 |
| Estado documental | **✅ APROBADA** |
| Aprobación humana | Victor Manuel Jose Jose — 2026-11-30 («Apruebo y EJECUTA»: aprobación de 1.0.0 con las decisiones D1–D7 de la §13 y «EJECUTA» de T01–T09; rutas de la §18) |
| Estado de ejecución | **🟡 EN EJECUCIÓN — 1.0.0: 7 de 9 tasks (2026-11-30): código, Key Vault, bitácora y monitoreo en producción; T05 parcial (llave JWT rotada; Atlas y Upstash diferidos por decisión de Victor, M-BE-098) y T09 espera el MFA de la cuenta revisora** |
| Autoridad | `constitution.md` → `AGENTS.md` → `memoria.md` |
| Spec | `spec.md` 1.0.0-borrador |
| Tasks | `task.md` 1.0.0-borrador |

Plan preparado para revisión. No crea código, colecciones, índices, workflows ni recursos de Azure hasta la autorización «EJECUTA» (y «OK PARA APPLY» para Terraform).

## 1. Enfoque

Primero lo que más reduce el riesgo y no depende de Azure: MFA del staff y bitácora encadenada, con pruebas. Después las llaves (Key Vault y rotación), que necesitan pasos de Victor en Azure, Atlas y Upstash. Al final el monitoreo, el despliegue y la evidencia.

Principios:

1. Contrato primero: DTOs, códigos y errores se fijan antes de la persistencia.
2. Ningún secreto, código ni token en logs, respuestas de error, repositorio o estado de Terraform.
3. Cada fase deja pruebas verdes en CI (NV-02) antes de avanzar.
4. Nada se despliega fuera del CD de NV-09 ni sin aprobación en `production`.
5. Un control no ejecutado no se reporta como PASS.

## 2. Fases

| Fase | Nombre | Requisitos | Tasks | Salida |
| --- | --- | --- | --- | --- |
| F1 | MFA | R01, R02 | T01, T02, T03 | MFA TOTP para usuarios y obligatorio para el staff |
| F2 | Llaves y credenciales | R03, R04 | T04, T05 | Key Vault con referencias; dos llaves JWT; credenciales rotadas |
| F3 | Auditoría y monitoreo | R05, R06 | T06, T07 | Bitácora encadenada y verificable; monitoreo diario y runbook |
| F4 | Pruebas y evidencia | R07 | T08, T09 | Pruebas, despliegue, prueba real en Azure y evidencia |

## 3. Detalle de fases

### F1 — MFA

**Requisitos:** NV-27-R01, NV-27-R02. **Tasks:** T01, T02, T03.

- **T01 · Dominio y cifrado del MFA** (R01): generador y verificador TOTP (RFC 6238, vectores oficiales), cifrado AES-GCM del secreto con llave derivada por HKDF, códigos de recuperación con PBKDF2, colección `user_mfa`, participante de borrado de NV-10 y script de NV-26.
- **T02 · Endpoints de inscripción y login en dos pasos** (R01): `setup`, `confirm`, `GET` y `DELETE` de `/users/me/mfa`; `202` del login con `mfaToken` en Redis; `/auth/mfa/verify`; anti-repetición, bloqueo y rate limits.
- **T03 · MFA obligatorio para el staff** (R02): claim `amr` en el JWT y en la sesión de refresh; `StaffService` exige `mfa` en todas las rutas `/admin/*`; el staff no puede desactivar el MFA.

**Criterios de salida:** una cuenta con rol `admin` sin MFA recibe 403 `mfa_required`; con MFA entra; las pruebas de arquitectura siguen en verde.

### F2 — Llaves y credenciales

**Requisitos:** NV-27-R03, NV-27-R04. **Tasks:** T04, T05.

- **T04 · Key Vault** (R03): Terraform `azurerm_key_vault` (Standard, RBAC, soft delete, purge protection) y rol `Key Vault Secrets User` para `id-thehouse-u2-app`. Victor carga los 7 valores y cambia los secretos de la Container App a referencias (`keyvaultref:`), uno por uno, verificando `/health/ready`.
- **T05 · Rotación** (R04): validación JWT con `kid` (llave actual y anterior, traslape de 2 horas); rotación de la contraseña de Atlas, del token de Upstash y de la llave JWT; `docs/seguridad/rotacion-credenciales.md` con el procedimiento y el registro.

**Criterios de salida:** la app arranca con todos los secretos desde Key Vault; las sesiones abiertas sobreviven a la rotación JWT; las credenciales expuestas ya no sirven.

### F3 — Auditoría y monitoreo

**Requisitos:** NV-27-R05, NV-27-R06. **Tasks:** T06, T07.

- **T06 · Bitácora encadenada** (R05): `sequence`, `prevHash` y `hash` en `audit_events`, lock distribuido, evento `audit.chain.started`, `GET /admin/audit/verify` y comando `--verify-audit`.
- **T07 · Monitoreo y runbook** (R06): `.github/workflows/security-monitor.yml` (diario y manual, OIDC, rol `Log Analytics Reader`), consultas KQL con umbrales, issue con conteos; `docs/seguridad/respuesta-incidentes.md`.

**Criterios de salida:** alterar un evento de prueba hace fallar la verificación; el workflow corre y deja un resumen.

### F4 — Pruebas y evidencia

**Requisitos:** NV-27-R07. **Tasks:** T08, T09.

- **T08 · Pruebas** (R07): unitarias (RFC 6238, códigos de recuperación, cadena), integración (flujos de MFA, 403 del staff, repetición, bloqueo, `mfaToken` de un uso, verificación de la bitácora) y seguridad (sin secretos en logs, tiempo constante, BOLA).
- **T09 · Despliegue y evidencia** (R07): CD con aprobación, prueba real en Azure con cuentas de prueba (`.azure-check`), `evidence.md` con la declaración de controles y sus límites.

**Criterios de salida:** CI y CD en verde; prueba real en PASS; evidencia revisada.

## 4. Dependencias entre tasks

```text
T01 → T02 → T03
T04 → T05 (la llave JWT nueva vive en Key Vault)
T06 (independiente) · T07 (después de T03 y T06, para vigilar sus señales)
T08 → T09
```

## 5. Estrategia de verificación

| Requisito | Qué se verifica | Cómo |
| --- | --- | --- |
| R01 | MFA TOTP | Pruebas automatizadas en CI con vectores del RFC 6238 |
| R02 | Staff con MFA | Pruebas de integración de las 17 rutas `/admin/*` |
| R03 | Key Vault | `terraform plan` revisado, arranque de la revisión y `/health/ready` |
| R04 | Rotación | Sesión abierta antes y después de rotar; credencial anterior rechazada |
| R05 | Bitácora | Prueba de alteración, borrado e inserción |
| R06 | Monitoreo | Corrida del workflow y su resumen |
| R07 | Evidencia | Revisión de `evidence.md` |

## 6. Seguridad

Ver la §10 de la spec. Revisión de coherencia y de brechas de seguridad al final de cada fase.

## 7. Costo

Key Vault Standard estimado en menos de $0.01 USD/mes (D4, excepción a COST-001). El resto $0.

## 8. Puertas

| Puerta | Cuándo | Condición | Si falla |
| --- | --- | --- | --- |
| G0 | Inicio | Spec aprobada, D1–D7 resueltas y «EJECUTA» con tasks y rutas | No iniciar |
| G1 | Fin F1 | Tasks de F1 cerradas con evidencia | No avanzar |
| G2 | Fin F2 | «OK PARA APPLY» de Terraform; secretos cargados por Victor | No avanzar |
| G3 | Fin F3 | Tasks de F3 cerradas con evidencia | No avanzar |
| G4 | Fin F4 | Prueba real en Azure y evidencia | No cerrar |

## 9. Trazabilidad

| Requisito | Fase | Tasks |
| --- | --- | --- |
| R01 | F1 | T01, T02 |
| R02 | F1 | T03 |
| R03 | F2 | T04 |
| R04 | F2 | T05 |
| R05 | F3 | T06 |
| R06 | F3 | T07 |
| R07 | F4 | T08, T09 |

Este plan no autoriza código, paquetes, colecciones, índices, workflows ni cambios en Azure. Estado de ejecución: **🟡 EN EJECUCIÓN — 1.0.0: 7 de 9 tasks (2026-11-30): código, Key Vault, bitácora y monitoreo en producción; T05 parcial (llave JWT rotada; Atlas y Upstash diferidos por decisión de Victor, M-BE-098) y T09 espera el MFA de la cuenta revisora**.
