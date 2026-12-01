# NV-29 — Respaldos cifrados y DAST con sesión — Plan

| Campo | Valor |
| --- | --- |
| ID | NV-29 |
| Documento | `plan.md` |
| Versión | 1.0.0 |
| Fecha | 2026-12-01 |
| Estado documental | **✅ APROBADA** |
| Estado de ejecución | **🟡 EN EJECUCIÓN — 1.0.0: 4 de 6 tasks (2026-12-01): preparación, primer respaldo real verificado y cifrado, DAST con sesión (0 High) y runbook; faltan la restauración real (T05, Victor) y el cierre (T06)** |
| Spec | `spec.md` 1.0.0 |
| Tasks | `task.md` 1.0.0 |

## 1. Enfoque

Primero el respaldo, porque protege los datos y no toca el CD. Después el DAST con sesión, que sí cambia un job del CD y se prueba en un PR antes de mezclarlo. Al final la restauración real y la evidencia.

## 2. Fases

| Fase | Nombre | Requisitos | Tasks | Salida |
| --- | --- | --- | --- | --- |
| F1 | Respaldo | R01, R02 | T01, T02 | `backup.yml` y la verificación de conteos |
| F2 | DAST con sesión | R03 | T03 | Pasos nuevos en `verify-ephemeral` de `cd.yml` |
| F3 | Recuperación y evidencia | R04, R05 | T04, T05, T06 | `docs/seguridad/respaldos.md`, restauración real y `evidence.md` |

## 3. Detalle

- **T01 · Preparación (Victor, sin agentes):** crear en Atlas el usuario `thehouse-backup` con rol `read` en `thehouse_u2` y cargar su URI en el secreto `MONGODB_BACKUP_URI`; generar el par `age` con `age-keygen`, cargar la pública en la variable `BACKUP_AGE_RECIPIENT` y guardar la privada en su gestor de contraseñas.
- **T02 · Workflow de respaldo (R01, R02):** `backup.yml` con `schedule` semanal y `workflow_dispatch`, `if: github.ref == 'refs/heads/main'`, permisos mínimos y acciones fijadas por SHA. Pasos: descargar y verificar las herramientas; `mongodump --archive --gzip`; servicio `mongo:7.0.45` y `mongorestore`; comparar conteos por colección con un script de Python (solo imprime totales); cifrar con `age -r`; `shred` del archivo sin cifrar; subir el artifact (30 días).
- **T03 · DAST con sesión (R03):** en `verify-ephemeral`, después del escaneo actual: script `.github/scripts/ephemeral_session.py` que registra una cuenta de estudiante y una de arrendador en la API efímera, inicia sesión y escribe los tokens en `$GITHUB_ENV` con `::add-mask::`. Dos corridas de `zap-api-scan.py` con `-z "-config replacer.full_list(0).matchtype=REQ_HEADER -config replacer.full_list(0).matchstr=Authorization -config replacer.full_list(0).replacement=Bearer <token>"`, el mismo `rules.tsv` y `zap_gate.py`. Antes de subir los reportes se reemplaza cualquier aparición del token.
- **T04 · Runbook (R04):** `docs/seguridad/respaldos.md`.
- **T05 · Restauración real (R04):** Victor descarga la primera copia, la descifra y la restaura en una base local o de prueba; los conteos deben coincidir con los del job.
- **T06 · Evidencia (R05):** `evidence.md`.

## 4. Gates

| Gate | Momento | Condición |
| --- | --- | --- |
| G0 | Inicio | «Apruebo y EJECUTA» con D1–D5, T01–T06 y las rutas de la spec §10 |
| G1 | Antes de T02 | T01 hecho por Victor (secreto y variable existen) |
| G2 | Fin F1 | Primera corrida manual de `backup.yml` en verde con conteos iguales |
| G3 | Fin F2 | CD del PR en verde con los dos escaneos con sesión |
| G4 | Fin F3 | Restauración real con los mismos conteos y evidencia escrita |

## 5. Trazabilidad

| Requisito | Fase | Tasks |
| --- | --- | --- |
| R01 | F1 | T01, T02 |
| R02 | F1 | T02 |
| R03 | F2 | T03 |
| R04 | F3 | T04, T05 |
| R05 | F3 | T06 |

## 6. No ejecución

Este plan no autoriza workflows, secretos, usuarios de Atlas ni código. Estado de ejecución: **🟡 EN EJECUCIÓN — 1.0.0: 4 de 6 tasks (2026-12-01): preparación, primer respaldo real verificado y cifrado, DAST con sesión (0 High) y runbook; faltan la restauración real (T05, Victor) y el cierre (T06)**.
