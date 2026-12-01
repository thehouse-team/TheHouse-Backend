# NV-28 — Evidencia: pruebas por endpoint y MCP del proyecto

| Campo | Valor |
| --- | --- |
| ID | NV-28 |
| Documento | `evidence.md` |
| Versión | 1.0.0 |
| Fecha | 2026-12-01 |
| Autorización | «Apruebo y EJECUTA» — Victor Manuel Jose Jose, 2026-12-01: D1–D5 y T01–T06 (M-BE-100) |
| Rama | `feat/nv-28-pruebas-endpoints-mcp` (spec en el PR #115) |
| Resultado | **✅ PASS — 6 de 6 tasks.** 139 endpoints con prueba de integración, camino exitoso y caso negativo; MCP de Microsoft Learn configurado y usado |

No se leyeron ni mostraron `appsettings.Development.json`, `terraform.tfvars` ni `terraform.tfstate`. Ningún secreto ni cadena de conexión en los archivos nuevos.

## 1. Cambios

| Archivo | Task | Cambio |
| --- | --- | --- |
| `TheHouse.IntegrationTests/EndpointCoverageHttpTests.cs` (nuevo) | T01–T03 | 27 pruebas: los 6 endpoints de staff (401, 403 `role_required` y 403 `mfa_required`), los 16 del usuario sin sesión (401), BOLA en 9 recursos ajenos (404 sin cambios en los datos), las listas de arrendador sin perfil (403) y los 5 caminos exitosos |
| `TheHouse.IntegrationTests/EndpointCoverageRecorder.cs` (nuevo) | T04 | Registro opcional con `ENDPOINT_HITS` (escucha `DiagnosticListener`, no cambia la API ni las fábricas) y la prueba que deja el OpenAPI junto al registro |
| `scripts/tests/endpoint_coverage.py` (nuevo) | T04 | Reporte «endpoint → pruebas». Sale con 1 si hay huecos. Solo biblioteca estándar |
| `opencode.json` | T05 | MCP `microsoft-learn` (remoto, habilitado) y `mongodb` (`mongodb-mcp-server@3.4.0 --readOnly`, deshabilitado) |
| `.mcp.json` (nuevo) | T05 | MCP `microsoft-learn` para Claude Code |
| `docs/ia/mcp.md` (nuevo) | T05 | MCP configurados, reglas (solo lectura, sin secretos, sin producción por defecto) y cómo usarlos |

Sin cambios en la API, sin paquetes NuGet y sin workflows.

## 2. Pruebas (local, 2026-12-01)

| Comando | Resultado |
| --- | --- |
| `dotnet build TheHouse.slnx -c Release -warnaserror` | 0 advertencias, 0 errores |
| `dotnet test TheHouse.UnitTests -c Release` | 470/470 |
| `dotnet test TheHouse.SecurityTests -c Release` | 183/183 |
| `ENDPOINT_HITS=… dotnet test TheHouse.IntegrationTests -c Release` | **803/803** (775 anteriores + 28 nuevas) |
| **Total** | **1,456/1,456** |

Las 27 pruebas de T01–T03 pasaron a la primera: la API ya devolvía los códigos del contrato en todas las rutas. No hubo hallazgos.

## 3. Reporte de cobertura por endpoint (T04)

```text
python scripts/tests/endpoint_coverage.py endpoint-hits.txt

Endpoints en el OpenAPI: 139
Con prueba de integración: 139

Sin prueba: 0
Sin camino exitoso: 0
Sin caso negativo: 0

Resultado: PASS (0 huecos)
```

| Medición | Antes (2026-12-01, registro temporal) | Después |
| --- | --- | --- |
| Endpoints con prueba de integración | 139 de 139 | 139 de 139 |
| Sin camino exitoso | 5 | **0** |
| Sin caso negativo | 22 (+3 públicos) | **0** (los 3 públicos, `/legal` y los 2 de salud, quedan exentos por diseño) |

Las pruebas unitarias (470) cubren servicios y casos de uso, y las de seguridad (183) cubren componentes (JWT, cifrado, cabeceras, límites); ninguna de las dos levanta la API, así que no cuentan por endpoint.

## 4. MCP (T05)

**Consulta real al MCP de Microsoft Learn (2026-12-01),** por su protocolo JSON-RPC sobre HTTP:

| Paso | Resultado |
| --- | --- |
| `initialize` | 200; `serverInfo`: «Microsoft Learn MCP Server» 1.0.0 |
| `tools/list` | `microsoft_docs_search`, `microsoft_docs_fetch` y `microsoft_code_sample_search` |
| `tools/call` `microsoft_docs_search` («Azure Container Apps Key Vault secret reference managed identity») | Documentación oficial, entre otras: `azure/container-apps/functions-secrets-app-level#use-key-vault-references` y `azure/container-apps/key-vault-certificates-manage#enable-managed-identity-for-your-container-apps-environment` (el mismo tema de NV-27 T04) |

**Detección en las herramientas:**

| Herramienta | Comando | Resultado |
| --- | --- | --- |
| Claude Code 2.1.312 | `claude mcp list` | `microsoft-learn: https://learn.microsoft.com/api/mcp (HTTP)`, pendiente de que el usuario lo apruebe al abrir `claude` en el repositorio |
| OpenCode 2.0.16 | `opencode debug config` | La configuración resuelta incluye `mcp.microsoft-learn` y `mcp.mongodb` (deshabilitado) |

El MCP de MongoDB no se ejecutó: está deshabilitado por diseño (D4) y `npx` descargaría el paquete.

## 5. Seguridad y coherencia

- Los MCP son de solo lectura. Microsoft Learn no usa credenciales ni recibe datos del proyecto, solo la consulta.
- Sin secretos en `opencode.json`, `.mcp.json` ni `docs/ia/mcp.md`. El MCP de MongoDB toma la cadena de una variable de entorno local.
- El registro de endpoints no hace nada sin `ENDPOINT_HITS`, así que el CI no cambia.
- `AGENTS.md` y `constitution.md` no se tocaron (spec §4).
- Costo: $0.

## 6. Resultado

**✅ PASS — 6 de 6 tasks.** Para la pregunta 17 de la evaluación: los 139 endpoints tienen prueba de integración con camino exitoso y caso negativo, y el reporte se reproduce con un comando. Para la 23: MCP de Microsoft Learn configurado en OpenCode y Claude Code, y MCP de MongoDB preparado en solo lectura.
