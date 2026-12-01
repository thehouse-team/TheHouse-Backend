# NV-28 — Pruebas por endpoint y MCP del proyecto — Task list

| Campo | Valor |
| --- | --- |
| ID | NV-28 |
| Documento | `task.md` |
| Versión | 1.0.0-borrador |
| Fecha | 2026-12-01 |
| Estado documental | **🟡 BORRADOR — en revisión** |
| Estado de ejecución | **⛔ NO EJECUTAR — 0 de 6 tasks** |
| Spec | `spec.md` 1.0.0-borrador |
| Plan | `plan.md` 1.0.0-borrador |
| Tasks totales | 6 |
| Tasks completadas | 0 |

## Reglas de esta lista

1. Ninguna task se ejecuta sin «Apruebo y EJECUTA».
2. Una task solo se completa con aceptación, evidencia reproducible y revisión.
3. Las pruebas nuevas no cambian la API: si una descubre un código distinto al contrato, se registra como hallazgo.

## F1 — Casos por endpoint

- [ ] **T01 · Staff** — Requisito: NV-28-R01 · Fase: F1 · Aceptación: los 6 endpoints de staff de la spec §3.1 responden 401 sin sesión, 403 `role_required` sin rol y 403 `mfa_required` sin MFA. · Evidencia: pruebas de integración.
- [ ] **T02 · Recursos propios y del usuario** — Requisito: NV-28-R01 · Fase: F1 · Aceptación: los 16 endpoints responden 401 sin sesión; los 9 de recursos propios responden 404 con el recurso de otro usuario (BOLA). · Evidencia: pruebas de integración.
- [ ] **T03 · Caminos exitosos** — Requisito: NV-28-R01 · Fase: F1 · Aceptación: los 5 endpoints de la spec §3.1 tienen un caso exitoso con su efecto comprobado. · Evidencia: pruebas de integración.

## F2 — Reporte reproducible

- [ ] **T04 · Registro y script** — Requisito: NV-28-R02 · Fase: F2 · Aceptación: con `ENDPOINT_HITS` el script reporta 0 sin prueba, 0 sin camino exitoso y 0 autenticados sin caso negativo; sin la variable la suite no cambia; el script sale con 1 si hay huecos. · Evidencia: salida del script en `evidence.md`.

## F3 — MCP

- [ ] **T05 · MCP de solo lectura** — Requisito: NV-28-R03 · Fase: F3 · Aceptación: `opencode.json` y `.mcp.json` con Microsoft Learn habilitado y MongoDB deshabilitado con `--readOnly` y versión fija; ningún secreto ni cadena de conexión en el repositorio; `docs/ia/mcp.md` con reglas y forma de activarlos. · Evidencia: archivos y revisión de Gitleaks.

## F4 — Evidencia

- [ ] **T06 · Evidencia** — Requisito: NV-28-R04 · Fase: F4 · Aceptación: build con `-warnaserror`, suite completa en verde, reporte con 0 huecos y una consulta real al MCP de Microsoft Learn registrada. · Evidencia: `evidence.md`.

## Matriz task → requisito

| Task | Requisito(s) | Fase | Estado |
| --- | --- | --- | --- |
| T01 | R01 | F1 | ABIERTA |
| T02 | R01 | F1 | ABIERTA |
| T03 | R01 | F1 | ABIERTA |
| T04 | R02 | F2 | ABIERTA |
| T05 | R03 | F3 | ABIERTA |
| T06 | R04 | F4 | ABIERTA |

## Resumen

| Métrica | Valor |
| --- | --- |
| Requisitos | 4 |
| Tasks | 6 |
| Tasks abiertas | 6 |
| Tasks completadas | 0 |
| Estado documental | **🟡 BORRADOR — en revisión** |
| Estado de ejecución | **⛔ NO EJECUTAR — 0 de 6 tasks** |
