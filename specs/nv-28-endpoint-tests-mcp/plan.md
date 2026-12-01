# NV-28 — Pruebas por endpoint y MCP del proyecto — Plan

| Campo | Valor |
| --- | --- |
| ID | NV-28 |
| Documento | `plan.md` |
| Versión | 1.0.0 |
| Fecha | 2026-12-01 |
| Estado documental | **✅ APROBADA** |
| Estado de ejecución | **✅ EJECUTADA — 6 de 6 tasks (2026-12-01): 139 endpoints sin huecos de prueba, 1,456/1,456 en local y MCP de Microsoft Learn; ver `evidence.md`** |
| Spec | `spec.md` 1.0.0 |
| Tasks | `task.md` 1.0.0 |

## 1. Enfoque

Primero los casos que faltan, en un archivo de pruebas nuevo por grupo para no tocar las pruebas existentes. Después el registro opcional y el script del reporte, que también sirven para comprobar las fases anteriores. Al final los MCP y la evidencia.

## 2. Fases

| Fase | Nombre | Requisitos | Tasks | Salida |
| --- | --- | --- | --- | --- |
| F1 | Casos por endpoint | R01 | T01, T02, T03 | `EndpointCoverageHttpTests.cs` con los casos de staff, recursos propios y caminos exitosos |
| F2 | Reporte reproducible | R02 | T04 | `EndpointHitRecorder.cs` (opcional) y `scripts/tests/endpoint_coverage.py` |
| F3 | MCP | R03 | T05 | `opencode.json`, `.mcp.json` y `docs/ia/mcp.md` |
| F4 | Evidencia | R04 | T06 | `evidence.md` con la suite, el reporte y el uso del MCP |

## 3. Detalle

- **T01 · Staff (R01):** una `Theory` con los 6 endpoints de staff: sin sesión 401, usuario sin rol 403 `role_required`, staff sin MFA 403 `mfa_required` (fábrica con MFA obligatorio, como `MfaHttpTests`).
- **T02 · Recursos propios y del usuario (R01):** una `Theory` de 401 sin sesión para los 16 endpoints, y casos de BOLA (404 con el recurso de otro usuario) para los 9 de recursos propios. Las rutas de arrendador con un estudiante usan el código que ya devuelve la API.
- **T03 · Caminos exitosos (R01):** los 5 casos de la spec §3.1.
- **T04 · Reporte (R02):** el registro se activa solo con `ENDPOINT_HITS`, se suscribe a `DiagnosticListener` (`Microsoft.AspNetCore`) y escribe al terminar el proceso. El script lee el OpenAPI que genera una prueba existente y el registro, y falla (código de salida 1) si hay huecos. Uso: `ENDPOINT_HITS=<archivo> dotnet test TheHouse.IntegrationTests` y luego `python scripts/tests/endpoint_coverage.py <archivo>`.
- **T05 · MCP (R03):** `opencode.json` con `mcp.microsoft-learn` (`type: remote`) y `mcp.mongodb` (`type: local`, `npx -y mongodb-mcp-server@3.4.0 --readOnly`, `enabled: false`); `.mcp.json` equivalente para Claude Code. `docs/ia/mcp.md` con las reglas de la spec §3.3 y cómo activarlos.
- **T06 · Evidencia (R04):** build con `-warnaserror`, suite completa, reporte con 0 huecos y una consulta real al MCP de Microsoft Learn desde el agente.

## 4. Gates

| Gate | Momento | Condición |
| --- | --- | --- |
| G0 | Inicio | «Apruebo y EJECUTA» con D1–D5, T01–T06 y las rutas de la spec §9 |
| G1 | Fin F1 | Pruebas nuevas en verde sin cambiar la API |
| G2 | Fin F2 | Reporte con 0 huecos |
| G3 | Fin F4 | Suite completa en verde y evidencia escrita |

## 5. Trazabilidad

| Requisito | Fase | Tasks |
| --- | --- | --- |
| R01 | F1 | T01, T02, T03 |
| R02 | F2 | T04 |
| R03 | F3 | T05 |
| R04 | F4 | T06 |

## 6. No ejecución

Este plan no autoriza código, paquetes, workflows ni cambios en Azure. Estado de ejecución: **✅ EJECUTADA — 6 de 6 tasks (2026-12-01): 139 endpoints sin huecos de prueba, 1,456/1,456 en local y MCP de Microsoft Learn; ver `evidence.md`**.
