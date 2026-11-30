# NV-27 — Controles de seguridad de nivel fintech — Task list

| Campo | Valor |
| --- | --- |
| ID | NV-27 |
| Documento | `task.md` |
| Versión | 1.0.0-borrador |
| Fecha | 2026-11-30 |
| Estado documental | **✅ APROBADA** |
| Aprobación humana | Victor Manuel Jose Jose — 2026-11-30 («Apruebo y EJECUTA»: aprobación de 1.0.0 con las decisiones D1–D7 de la §13 y «EJECUTA» de T01–T09; rutas de la §18) |
| Estado de ejecución | **🟡 EN EJECUCIÓN — 1.0.0: 7 de 9 tasks (2026-11-30): código, Key Vault, bitácora y monitoreo en producción; T05 parcial (llave JWT rotada; Atlas y Upstash diferidos por decisión de Victor, M-BE-098) y T09 espera el MFA de la cuenta revisora** |
| Autoridad | `constitution.md` → `AGENTS.md` → `memoria.md` |
| Spec | `spec.md` 1.0.0-borrador |
| Plan | `plan.md` 1.0.0-borrador |
| Tasks totales | 9 |
| Tasks completadas | 5 |

## Reglas de esta lista

1. Todas las tasks están abiertas; escribir este documento no completa ninguna.
2. Una task solo se completa con aceptación, evidencia reproducible y revisión.
3. Ninguna task se ejecuta sin «EJECUTA»; las que dependen de una decisión PENDIENTE de la spec quedan BLOCKED.
4. Cada iteración revisa coherencia con `constitution.md`, `AGENTS.md` y `memoria.md` y busca brechas de seguridad antes de continuar.
5. Un control no ejecutado no se reporta como PASS.

## F1 — MFA

- [x] **T01 · Dominio y cifrado del MFA** — Requisito: NV-27-R01 · Fase: F1 · Aceptación: TOTP según RFC 6238 (vectores oficiales en pruebas), ventana ±1 y anti-repetición; secreto cifrado con AES-256-GCM y llave derivada por HKDF; 10 códigos de recuperación con PBKDF2 y un solo uso; colección `user_mfa` con índice único; borrado en NV-10 y entrada en el script de NV-26. · Evidencia: pruebas unitarias. · Depende de: D1, D7.
- [x] **T02 · Endpoints de inscripción y login en dos pasos** — Requisito: NV-27-R01 · Fase: F1 · Aceptación: `setup` (con contraseña, vence en 10 minutos), `confirm` (devuelve los códigos una vez), `GET` y `DELETE` de `/users/me/mfa`; login con MFA activo responde 202 con `mfaToken` de un solo uso en Redis (5 minutos); `/auth/mfa/verify` entrega los mismos tokens que el login; bloqueo tras 5 fallos; rate limits; `no-store`; sin secretos en logs. · Evidencia: pruebas de integración. · Depende de: T01, D3.
- [x] **T03 · MFA obligatorio para el staff** — Requisito: NV-27-R02 · Fase: F1 · Aceptación: claim `amr` en el JWT y en la sesión de refresh; las 17 rutas `/admin/*` responden 403 `mfa_required` sin `amr=mfa`; el staff no puede desactivar el MFA (403 `mfa_required_for_staff`); pruebas de arquitectura en verde. · Evidencia: pruebas de integración. · Depende de: T02, D2.

## F2 — Llaves y credenciales

- [x] **T04 · Key Vault** — Requisito: NV-27-R03 · Fase: F2 · Aceptación: Terraform con Key Vault Standard (RBAC, soft delete, purge protection) y rol `Key Vault Secrets User` para la identidad de la app, aplicado con «OK PARA APPLY»; Victor carga los 7 valores; la Container App usa referencias `keyvaultref:` y arranca con `/health/ready` 200; ningún valor en el repositorio ni en el estado de Terraform. · Evidencia: plan, apply y verificación. · Depende de: D4.
- [ ] **T05 · Rotación de credenciales** — Requisito: NV-27-R04 · Fase: F2 · Aceptación: JWT con `kid`, validación con la llave actual y la anterior durante 2 horas; rotación de la contraseña de Atlas, del token de Upstash y de la llave JWT; la credencial anterior queda rechazada; `docs/seguridad/rotacion-credenciales.md` con procedimiento y registro; M-BE-088 actualizado. · Evidencia: verificación en Azure. · Depende de: T04, D5.

## F3 — Auditoría y monitoreo

- [x] **T06 · Bitácora encadenada** — Requisito: NV-27-R05 · Fase: F3 · Aceptación: `sequence` único, `prevHash` y `hash` SHA-256 canónico con lock distribuido; evento `audit.chain.started` que sella los eventos anteriores; `GET /admin/audit/verify` (admin con MFA) y comando `--verify-audit` detectan un evento alterado, borrado o insertado. · Evidencia: pruebas de integración y de seguridad. · Depende de: D7.
- [x] **T07 · Monitoreo de seguridad y runbook** — Requisito: NV-27-R06 · Fase: F3 · Aceptación: `security-monitor.yml` diario y manual con OIDC y rol `Log Analytics Reader`; señales: logins fallidos, picos de 401/403/429, 5xx, cambios de rol, fallos y bloqueos de MFA y resultado de la verificación de la bitácora; issue con conteos sin datos personales si pasa los umbrales; `docs/seguridad/respuesta-incidentes.md`. · Evidencia: corrida del workflow. · Depende de: T03, T06, D6.

## F4 — Pruebas y evidencia

- [x] **T08 · Pruebas** — Requisito: NV-27-R07 · Fase: F4 · Aceptación: pruebas unitarias, de integración y de seguridad de T01–T06, incluidas repetición de códigos, `mfaToken` de un uso, bloqueo, 403 del staff, alteración de la bitácora y ausencia de secretos en logs; CI en verde. · Evidencia: CI. · Depende de: T01–T06.
- [ ] **T09 · Despliegue y evidencia** — Requisito: NV-27-R07 · Fase: F4 · Aceptación: desplegado por el CD con aprobación; prueba HTTP real en Azure con cuentas de prueba; `evidence.md` con commit, comandos, resultados, hallazgos, costo y la declaración «controles de nivel fintech implementados, sin certificación formal» con sus límites (§5 de la spec). · Evidencia: `evidence.md`. · Depende de: T07, T08.

## Matriz task → requisito

| Task | Requisito(s) | Fase | Estado |
| --- | --- | --- | --- |
| T01 | R01 | F1 | COMPLETA |
| T02 | R01 | F1 | COMPLETA |
| T03 | R02 | F1 | COMPLETA |
| T04 | R03 | F2 | COMPLETA |
| T05 | R04 | F2 | PARCIAL (JWT rotada; Atlas y Upstash diferidos, M-BE-098) |
| T06 | R05 | F3 | COMPLETA |
| T07 | R06 | F3 | COMPLETA |
| T08 | R07 | F4 | COMPLETA |
| T09 | R07 | F4 | ABIERTA |

## Cobertura requisito → task

| Requisito | Tasks |
| --- | --- |
| R01 | T01, T02 |
| R02 | T03 |
| R03 | T04 |
| R04 | T05 |
| R05 | T06 |
| R06 | T07 |
| R07 | T08, T09 |

## Resumen

| Métrica | Valor |
| --- | --- |
| Requisitos | 7 |
| Tasks | 9 |
| Tasks abiertas | 4 |
| Tasks completadas | 5 |
| Requisitos sin task | 0 |
| Tasks sin requisito | 0 |
| Estado documental | **✅ APROBADA** |
| Estado de ejecución | **🟡 EN EJECUCIÓN — 1.0.0: 7 de 9 tasks (2026-11-30): código, Key Vault, bitácora y monitoreo en producción; T05 parcial (llave JWT rotada; Atlas y Upstash diferidos por decisión de Victor, M-BE-098) y T09 espera el MFA de la cuenta revisora** |

Ninguna task puede ejecutarse sin la autorización humana «EJECUTA» con versión, tasks y rutas.
