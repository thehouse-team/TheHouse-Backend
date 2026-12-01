# NV-13 — Fotografías y documentos — Task list

| Campo | Valor |
| --- | --- |
| ID | NV-13 |
| Documento | `task.md` |
| Versión | 1.1.2 |
| Fecha | 2026-12-01 |
| Estado documental | **✅ APROBADA** |
| Aprobación humana | Victor Manuel Jose Jose — 2026-11-17 («Apruebo y EJECUTA»: aprobación de 1.1.0 con las decisiones de la §13, validación previa del contrato §6.1 por el responsable de Mobile, y «EJECUTA» de T01–T10; rutas `TheHouse/`, `TheHouse.Application/`, `TheHouse.Domain/`, `TheHouse.Infrastructure/`, los tres proyectos de pruebas y `specs/nv-13-media-documents/`; sin comandos en Production); 1.1.1: Victor Manuel Jose Jose — 2026-11-30 («Apruebo y EJECUTA» de la corrección del límite de 64 KiB en las cargas, T11–T12; mismas rutas, sin cambios de contrato); 1.1.2: Victor Manuel Jose Jose — 2026-12-01 («Apruebo y EJECUTA» de D1–D4 y T13, corrección del reemplazo de documentos; mismas rutas, sin cambios de contrato) |
| Estado de ejecución | **🟡 EN EJECUCIÓN — 1.1.0 completa (T01–T10, 2026-11-17); 1.1.1: T11 desplegada (2026-11-30, revisión `caaa77f5-100-1`); 1.1.2: T13 (reemplazar un documento existente respondía 503) aprobada y en ejecución (2026-12-01); T12 espera T13; 11 de 13 tasks** |
| Autoridad | `constitution.md` → `AGENTS.md` → `memoria.md` |
| Spec | `spec.md` 1.1.2 |
| Plan | `plan.md` 1.1.2 |
| Tasks totales | 13 |
| Tasks completadas | 11 |

## Reglas de esta lista

1. Todas las tasks están abiertas; escribir este documento no completa ninguna.
2. Una task solo se completa con aceptación, evidencia reproducible y revisión.
3. Ninguna task se ejecuta sin «EJECUTA»; las que dependen de una decisión PENDIENTE de la spec quedan BLOCKED.
4. Cada iteración revisa coherencia con `constitution.md`, `AGENTS.md` y `memoria.md` y busca brechas de seguridad antes de continuar.
5. Un control no ejecutado no se reporta como PASS.

## F1 — Contrato y dominio

- [x] **T01 · Fotos de edificio y cuarto** — Requisito: NV-13-R01 · Fase: F1 · Aceptación: El dueño sube, reemplaza y quita la foto del edificio y hasta 4 por cuarto; validación por firma; re-codificación a WebP 1600/400 sin EXIF ni GPS; 409 `photos_limit`, `storage_limit` y `building_in_review`. · Evidencia: contrato OpenAPI, DTOs y pruebas unitarias del dominio. · Depende de: autorización «EJECUTA».
- [x] **T02 · Entrega de fotos** — Requisito: NV-13-R02 · Fase: F1 · Aceptación: Ruta pública solo con edificio `verified` (si no, 404), con `ETag`, 304 y caché inmutable; ruta privada para dueño y revisor con `no-store`; miniatura con `size=thumb`. · Evidencia: contrato OpenAPI, DTOs y pruebas unitarias del dominio. · Depende de: autorización «EJECUTA».

## F2 — Persistencia e integración

- [x] **T03 · Documentos cifrados** — Requisito: NV-13-R03 · Fase: F2 · Aceptación: El dueño sube o reemplaza `ine` y `property_proof` (PDF, JPEG o PNG ≤ 10 MB); se guardan cifrados con AES-256-GCM; el dueño solo ve metadatos. · Evidencia: repositorio, índices y pruebas de integración. · Depende de: T01, T02.
- [x] **T04 · Revisión y retención de documentos** — Requisito: NV-13-R04 · Fase: F2 · Aceptación: Solo `reviewer` o `admin` leen el contenido descifrado, con bitácora; `retentionUntil` = decisión + 90 días; la limpieza periódica los borra. · Evidencia: repositorio, índices y pruebas de integración. · Depende de: T01, T02.
- [x] **T05 · Integración con NV-12, NV-14 y NV-21** — Requisito: NV-13-R05 · Fase: F2 · Aceptación: La publicación pide foto y documentos; NV-14 agrega `photos` y `thumbUrl`; NV-21 muestra fotos y metadatos de documentos; borrar cuarto o edificio borra sus archivos; respuestas anteriores sin cambios. · Evidencia: repositorio, índices y pruebas de integración. · Depende de: T01, T02.

## F3 — Seguridad, autorización y límites

- [x] **T06 · Validación, límites y privacidad** — Requisito: NV-13-R06 · Fase: F3 · Aceptación: Firma de bytes, tamaños por ruta, megapíxeles, cuota, rate limits 429, Redis o MongoDB caídos 503, BOLA y nada de contenido en logs. · Evidencia: pruebas de seguridad y de autorización. · Depende de: T01, T02, T03, T04, T05.

## F4 — Pruebas y evidencia

- [x] **T07 · Contrato para Mobile y despliegue** — Requisito: NV-13-R07 · Fase: F4 · Aceptación: Contrato §6.1 entregado a Mobile; secreto de la llave maestra creado con autorización; desplegado por el CD; prueba HTTP real en Azure (subir fotos, ver privada y pública, documentos, publicar, revisar y descargar como revisor). · Evidencia: reportes de prueba y `evidence.md`. · Depende de: T01, T02, T03, T04, T05, T06.
- [x] **T08 · Pruebas unitarias y de integración** — Requisito: NV-13-R08 · Fase: F4 · Aceptación: Casos felices y de error de cada endpoint y regla de negocio, con MongoDB y Redis aislados; ninguna prueba depende de servicios externos de pago. · Evidencia: TRX y cobertura del run de CI. · Depende de: T01, T02, T03, T04, T05, T06, T07.
- [x] **T09 · Pruebas de seguridad** — Requisito: NV-13-R08 · Fase: F4 · Aceptación: BOLA entre dos usuarios, asignación masiva, validación de límites, rate limit, fallo cerrado de Redis y ausencia de datos sensibles en respuestas y logs. · Evidencia: TRX de `TheHouse.SecurityTests`. · Depende de: T01, T02, T03, T04, T05, T06, T07.
- [x] **T10 · Evidencia y revisión final** — Requisito: NV-13-R08 · Fase: F4 · Aceptación: `evidence.md` con commit, comandos, resultados, hallazgos, costo y revisión de coherencia y seguridad; resultado PASS, PASS WITH WARNINGS o BLOCKED. · Evidencia: `evidence.md`. · Depende de: T08, T09.

## F5 — Corrección 1.1.1

- [x] **T11 · Cargas sin el límite global de 64 KiB** — Requisito: NV-13-R06 · Fase: F5 · Aceptación: Las 3 cargas multipart quedan fuera del límite global de 64 KiB y aplican el suyo (5 MB foto, 10 MB documento) después de la sesión; el resto de la API conserva 64 KiB; pruebas con archivos de tamaño real que fallan sin la corrección. · Evidencia: pruebas y `evidence.md`. · Depende de: T06.
- [ ] **T12 · Despliegue y prueba real** — Requisito: NV-13-R07 · Fase: F5 · Aceptación: Desplegado por el CD; prueba HTTP real en Azure con una foto y un documento de más de 64 KiB, incluido el reemplazo de un documento que ya existe; aviso a Mobile. · Evidencia: `evidence.md`. · Depende de: T11 y T13.

## F6 — Corrección 1.1.2

- [ ] **T13 · Reemplazo de documentos** — Requisito: NV-13-R03 · Fase: F6 · Aceptación: Reemplazar `ine` o `property_proof` responde 200 y conserva el `id`; queda un solo documento por edificio y `kind`; el revisor descarga el contenido nuevo; la cuota cuenta solo el nuevo; sin archivos huérfanos en GridFS cuando el guardado falla o cuando se reemplaza; dos cargas simultáneas no dejan dos documentos; el doble de pruebas aplica la regla del `_id` inmutable. · Evidencia: pruebas de integración y `evidence.md`. · Depende de: D1–D4 de la spec 1.1.2.

## Matriz task → requisito

| Task | Requisito(s) | Fase | Estado |
| --- | --- | --- | --- |
| T01 | R01 | F1 | COMPLETA |
| T02 | R02 | F1 | COMPLETA |
| T03 | R03 | F2 | COMPLETA |
| T04 | R04 | F2 | COMPLETA |
| T05 | R05 | F2 | COMPLETA |
| T06 | R06 | F3 | COMPLETA |
| T07 | R07 | F4 | COMPLETA |
| T08 | R08 | F4 | COMPLETA |
| T09 | R08 | F4 | COMPLETA |
| T10 | R08 | F4 | COMPLETA |
| T11 | R06 | F5 | COMPLETA |
| T12 | R07 | F5 | ABIERTA |
| T13 | R03 | F6 | ABIERTA |

## Cobertura requisito → task

| Requisito | Tasks |
| --- | --- |
| R01 | T01 |
| R02 | T02 |
| R03 | T03, T13 |
| R04 | T04 |
| R05 | T05 |
| R06 | T06, T11 |
| R07 | T07, T12 |
| R08 | T08, T09, T10 |

## Resumen

| Métrica | Valor |
| --- | --- |
| Requisitos | 8 |
| Tasks | 13 |
| Tasks abiertas | 2 |
| Tasks completadas | 11 |
| Requisitos sin task | 0 |
| Tasks sin requisito | 0 |
| Estado documental | **✅ APROBADA** |
| Estado de ejecución | **🟡 EN EJECUCIÓN — 1.1.0 completa (T01–T10, 2026-11-17); 1.1.1: T11 desplegada (2026-11-30, revisión `caaa77f5-100-1`); 1.1.2: T13 (reemplazar un documento existente respondía 503) aprobada y en ejecución (2026-12-01); T12 espera T13; 11 de 13 tasks** |

Ninguna task puede ejecutarse sin la autorización humana «EJECUTA» con versión, tasks y rutas.
