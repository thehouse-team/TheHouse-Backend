# NV-29 — Respaldos cifrados y DAST con sesión

| Campo | Valor |
| --- | --- |
| ID | NV-29 |
| Documento | `spec.md` |
| Versión | 1.0.0 |
| Fecha | 2026-12-01 |
| Estado documental | **✅ APROBADA** |
| Aprobación humana | Victor Manuel Jose Jose — 2026-12-01 («Apruebo y EJECUTA»: D1–D5 y T01–T06; rutas `.github/workflows/backup.yml`, `.github/workflows/cd.yml` (solo `verify-ephemeral`), `.github/scripts/`, `docs/seguridad/` y `specs/nv-29-backups-dast/`; T01 y T05 las hace Victor) |
| Estado de ejecución | **🟡 EN EJECUCIÓN — 1.0.0: 4 de 6 tasks (2026-12-01): preparación, primer respaldo real verificado y cifrado, DAST con sesión (0 High) y runbook; faltan la restauración real (T05, Victor) y el cierre (T06)** |
| Autoridad | `constitution.md` → `AGENTS.md` → `memoria.md` |
| Requerimientos de origen | Prompts de evaluación del backend, versión 2: «¿La seguridad del proyecto está al nivel de aplicaciones bancarias o fintech?» y «Enlista los controles de seguridad implementados (SAST, DAST, …) e indica cuáles faltan según OWASP». Pendientes de NV-27 §5 (fuera de alcance por costo: WAF, red privada, HSM) |
| No funcionales | RNF-02 (seguridad), RNF-08 (disponibilidad y recuperación) |
| Plan | `plan.md` 1.0.0 |
| Tasks | `task.md` 1.0.0 |
| Módulo | CI/CD y operación (sin cambios en la API) |
| Precondición | NV-27 y NV-28 en `main` |

Spec aprobada y autorizada («Apruebo y EJECUTA», 2026-12-01) para T01–T06 en las rutas de la §10.

## 1. Contexto

La auditoría del 2026-12-01 dejó la seguridad en ~83% y señaló dos controles de costo $0 que siguen parciales:

1. **Protección de datos.** MongoDB Atlas M0 no tiene respaldos automáticos. Si se borra o se corrompe la base, no hay forma de recuperarla.
2. **DAST.** El CD ya corre `zap-api-scan.py` (escaneo pasivo y activo) contra la API del entorno efímero, pero **sin sesión**. La mayoría de los 139 endpoints piden token, así que responden 401 y el escaneo activo no llega a su lógica.

## 2. Objetivo

1. Un respaldo semanal de `thehouse_u2`, verificado y cifrado, que el CI no pueda leer.
2. Un escaneo DAST activo con sesión de estudiante y de arrendador, solo en el entorno efímero.
3. Un runbook de restauración probado.

## 3. Alcance

### 3.1 Respaldo (R01, R02)

- Workflow `.github/workflows/backup.yml` en el repositorio privado `thehouse-team/TheHouse-Backups` (D6 = A): semanal (domingo 08:00 UTC) y manual; solo desde `main`; `permissions: contents: read`; sin `pull_request`.
- **MongoDB Database Tools** en una versión fija, descargadas del sitio oficial de MongoDB y verificadas con su SHA-256 antes de usarlas. **age** en una versión fija, verificada igual.
- `mongodump --db thehouse_u2 --archive --gzip` con un **usuario de Atlas de solo lectura** (rol `read` en `thehouse_u2`) en el secreto `MONGODB_BACKUP_URI`. Nunca el usuario de la app.
- **Verificación antes de cifrar:** `mongorestore` del archivo en un servicio `mongo:7.0.45` del job y comparación del número de documentos por colección. Si no coinciden, el job falla y no se sube nada.
- **Cifrado con la llave pública** de `age`, guardada en la variable de repositorio `BACKUP_AGE_RECIPIENT`. La llave privada la guarda Victor fuera de GitHub, así que el CI nunca puede descifrar.
- Se sube solo el archivo cifrado como artifact, con retención de 30 días. El archivo sin cifrar se borra del runner con `shred` al terminar.
- El job solo imprime conteos totales, tamaño cifrado y duración: nunca la URI, nombres de usuario ni documentos.

### 3.2 DAST con sesión (R03)

- En el job `verify-ephemeral` de `cd.yml`, antes del escaneo ZAP: registrar en la **API efímera** (con su MongoDB de servicio, nunca producción) una cuenta de estudiante y una de arrendador con perfil, iniciar sesión y obtener los tokens.
- Correr `zap-api-scan.py` dos veces más, una por rol, con el encabezado `Authorization: Bearer` mediante la opción `replacer` de ZAP.
- Mismo gate: `.zap/rules.tsv` y `.github/scripts/zap_gate.py`. Una regla nueva en `IGNORE` necesita justificación, responsable y fecha de vencimiento.
- Los tokens se enmascaran con `::add-mask::`, no se imprimen y se quitan de los reportes antes de subirlos.

### 3.3 Runbook (R04)

`docs/seguridad/respaldos.md`: cómo descargar el artifact, descifrarlo con la llave privada, restaurarlo en una base de prueba (nunca sobre producción sin autorización) y comprobar los conteos. Se prueba una vez con la primera copia.

## 4. Decisiones propuestas

| # | Decisión | Propuesta | Alternativa descartada |
| --- | --- | --- | --- |
| D1 | Formato y retención | `archive` + `gzip` + `age`; artifact de 30 días (4 copias semanales) | Guardar en Azure Storage: cuesta y necesita otra identidad |
| D2 | Credencial de respaldo | Usuario nuevo `thehouse-backup` con rol `read` solo en `thehouse_u2`, creado por Victor en Atlas. Su URI va al secreto `MONGODB_BACKUP_URI`, que carga Victor | Usar el usuario de la app: tiene escritura |
| D3 | Llaves de cifrado | Par `age` generado por Victor en su equipo; la pública como variable de repositorio y la privada en su gestor de contraseñas | Contraseña simétrica en un secreto de GitHub: el CI podría descifrar |
| D4 | Alcance del DAST con sesión | Roles estudiante y arrendador; **sin staff**, para no tener que automatizar MFA ni dar privilegios a un escáner | Incluir staff: necesita automatizar el TOTP |
| D5 | Gate del DAST con sesión | Una alerta **High** hace fallar el CD; Medium y Low quedan como advertencia en el reporte | Solo advertir: no sería un control real |
| D6 | **Repositorio público** (hallazgo de la revisión del 2026-12-01) | **Decidido el 2026-12-01 por Victor: opción A.** El respaldo vive en el repositorio **privado** `thehouse-team/TheHouse-Backups` (workflow, `backup_verify.py`, secreto y variable), con $0 y artifacts que solo ven los miembros. El backend ya no tiene `backup.yml`. El workflow se detiene si ese repositorio deja de ser privado | B: aceptar el artifact cifrado en el repo público. C: hacer privado el backend |

### 4.1 Ajustes de la revisión del 2026-12-01

La revisión del equipo detectó, y la implementación ya corrige:

- El access token dura 15 minutos: cada rol obtiene su sesión **justo antes de su escaneo** y el escaneo activo dura como máximo 10 minutos.
- Antes de escanear se comprueba que la sesión es efectiva (sin token 401, con token 200). Si no, el CD falla y nunca sigue como escaneo anónimo.
- El encabezado `Authorization` solo se agrega a peticiones al origen efímero (`^http://127\.0\.0\.1:8080/`), y el OpenAPI del escaneo solo apunta a ese origen.
- El job del respaldo imprime el SHA-256 del archivo cifrado.
- El runbook documenta los límites de consistencia de `mongodump` sin `--oplog`, RPO (hasta 7 días), RTO objetivo (4 h, por medir) y el acceso de red de Atlas (`0.0.0.0/0`, M-BE-088).

## 5. Fuera de alcance

- Cambios en la API, contratos o índices.
- Respaldos de Redis: solo guarda estado temporal (límites, revocaciones, retos MFA) que se regenera solo.
- Escaneo activo contra producción.
- WAF, red privada, HSM y certificación (necesitan costo o un tercero).

## 6. Requisitos verificables

| ID | Requisito | Criterio de aceptación | Fase | Tasks |
| --- | --- | --- | --- | --- |
| NV-29-R01 | Respaldo semanal verificado | `backup.yml` semanal y manual con herramientas verificadas por SHA-256, usuario de solo lectura y verificación de conteos antes de cifrar | F1 | T01, T02 |
| NV-29-R02 | Cifrado que el CI no puede leer | Solo se sube el archivo cifrado con la llave pública; el archivo sin cifrar se borra; ningún dato ni URI en los logs | F1 | T02 |
| NV-29-R03 | DAST con sesión | Dos escaneos ZAP con sesión (estudiante y arrendador) en el entorno efímero; tokens enmascarados; High hace fallar el CD | F2 | T03 |
| NV-29-R04 | Recuperación probada | Runbook escrito y una restauración real de la primera copia en una base de prueba con los mismos conteos | F3 | T04, T05 |
| NV-29-R05 | Evidencia | `evidence.md` con la primera corrida del respaldo, la restauración y los reportes ZAP con sesión | F3 | T06 |

## 7. Seguridad

| Riesgo | Mitigación |
| --- | --- |
| El respaldo expone datos personales | Cifrado con llave pública; repositorio privado; artifact de 30 días; el CI no tiene la llave privada |
| La credencial de respaldo se filtra | Solo lectura y solo `thehouse_u2`; se rota con el runbook de NV-27; secreto de GitHub, nunca en archivos |
| Cadena de suministro de las herramientas | Versiones fijas, descarga del sitio oficial y verificación SHA-256 |
| El escáner ataca producción | Solo contra `127.0.0.1` en el job efímero, con MongoDB y Redis de servicio |
| Un token de prueba se filtra | Cuentas que solo existen en la base efímera; tokens enmascarados y eliminados de los reportes |

## 8. Costo — COST-001

$0. GitHub Actions en un repositorio de la organización (minutos incluidos), artifacts dentro de la cuota y Atlas M0 sin cambios de plan. Una corrida semanal de unos 3 minutos.

## 9. Trazabilidad y cobertura

| Métrica | Valor |
| --- | --- |
| Requisitos | 5 |
| Fases del plan | 3 |
| Tasks | 6 |
| Requisitos sin task | 0 |
| Tasks sin requisito | 0 |
| Tasks completadas | 4 |
| Estado documental | **✅ APROBADA** |
| Estado de ejecución | **🟡 EN EJECUCIÓN — 1.0.0: 4 de 6 tasks (2026-12-01): preparación, primer respaldo real verificado y cifrado, DAST con sesión (0 High) y runbook; faltan la restauración real (T05, Victor) y el cierre (T06)** |

## 10. Aprobación pendiente

Para ejecutar se requiere «Apruebo y EJECUTA» con D1–D5 y T01–T06, en las rutas `.github/workflows/backup.yml`, `.github/workflows/cd.yml` (solo el job `verify-ephemeral`), `.github/scripts/`, `docs/seguridad/` y `specs/nv-29-backups-dast/`. Victor crea el usuario de Atlas (D2) y las llaves `age` (D3), y carga el secreto y la variable de GitHub. Esos pasos los hace él y no los ejecuta ningún agente.
