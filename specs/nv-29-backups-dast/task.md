# NV-29 — Respaldos cifrados y DAST con sesión — Task list

| Campo | Valor |
| --- | --- |
| ID | NV-29 |
| Documento | `task.md` |
| Versión | 1.0.0 |
| Fecha | 2026-12-01 |
| Estado documental | **✅ APROBADA** |
| Estado de ejecución | **🟡 EN EJECUCIÓN — 1.0.0: 4 de 6 tasks (2026-12-01): preparación, primer respaldo real verificado y cifrado, DAST con sesión (0 High) y runbook; faltan la restauración real (T05, Victor) y el cierre (T06)** |
| Spec | `spec.md` 1.0.0 |
| Plan | `plan.md` 1.0.0 |
| Tasks totales | 6 |
| Tasks completadas | 4 |

## Reglas de esta lista

1. Ninguna task se ejecuta sin «Apruebo y EJECUTA».
2. T01 y T05 las hace Victor; ningún agente crea usuarios de Atlas, llaves ni secretos.
3. Un control no ejecutado no se reporta como PASS.

## F1 — Respaldo

- [x] **T01 · Preparación** — Requisito: NV-29-R01 · Fase: F1 · Aceptación: usuario `thehouse-backup` con rol `read` solo en `thehouse_u2`; secreto `MONGODB_BACKUP_URI` y variable `BACKUP_AGE_RECIPIENT` cargados; llave privada fuera de GitHub. · Evidencia: nombres del secreto y de la variable (nunca sus valores). · Responsable: Victor.
- [x] **T02 · Workflow de respaldo** — Requisito: NV-29-R01, R02 · Fase: F1 · Aceptación: `backup.yml` semanal y manual solo desde `main`; herramientas con versión fija y SHA-256 verificado; conteos iguales antes de cifrar; solo se sube el archivo cifrado; sin datos ni URI en los logs. · Evidencia: primera corrida manual. · Depende de: T01.

## F2 — DAST con sesión

- [x] **T03 · ZAP con sesión** — Requisito: NV-29-R03 · Fase: F2 · Aceptación: dos escaneos `zap-api-scan.py` (estudiante y arrendador) contra la API efímera; tokens enmascarados y quitados de los reportes; una alerta High hace fallar el CD. · Evidencia: CD del PR.

## F3 — Recuperación y evidencia

- [x] **T04 · Runbook** — Requisito: NV-29-R04 · Fase: F3 · Aceptación: `docs/seguridad/respaldos.md` con descarga, descifrado, restauración en una base de prueba y comprobación de conteos. · Evidencia: el documento.
- [ ] **T05 · Restauración real** — Requisito: NV-29-R04 · Fase: F3 · Aceptación: la primera copia se descifra y se restaura en una base de prueba con los mismos conteos que reportó el job. · Evidencia: conteos. · Responsable: Victor.
- [ ] **T06 · Evidencia** — Requisito: NV-29-R05 · Fase: F3 · Aceptación: `evidence.md` con el respaldo, la restauración y los reportes ZAP con sesión. · Evidencia: `evidence.md`.

## Matriz task → requisito

| Task | Requisito(s) | Fase | Estado |
| --- | --- | --- | --- |
| T01 | R01 | F1 | COMPLETA |
| T02 | R01, R02 | F1 | COMPLETA |
| T03 | R03 | F2 | COMPLETA |
| T04 | R04 | F3 | COMPLETA |
| T05 | R04 | F3 | ABIERTA |
| T06 | R05 | F3 | ABIERTA |

## Resumen

| Métrica | Valor |
| --- | --- |
| Requisitos | 5 |
| Tasks | 6 |
| Tasks abiertas | 2 |
| Tasks completadas | 4 |
| Estado documental | **✅ APROBADA** |
| Estado de ejecución | **🟡 EN EJECUCIÓN — 1.0.0: 4 de 6 tasks (2026-12-01): preparación, primer respaldo real verificado y cifrado, DAST con sesión (0 High) y runbook; faltan la restauración real (T05, Victor) y el cierre (T06)** |
