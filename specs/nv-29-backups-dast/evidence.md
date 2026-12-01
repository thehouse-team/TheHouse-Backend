# NV-29 — Evidencia: respaldos cifrados y DAST con sesión

| Campo | Valor |
| --- | --- |
| ID | NV-29 |
| Documento | `evidence.md` |
| Versión | 1.0.0 |
| Fecha | 2026-12-01 |
| Autorización | «Apruebo y EJECUTA» — Victor Manuel Jose Jose, 2026-12-01: D1–D5 y T01–T06 (M-BE-101) |
| Rama | `feat/nv-29-respaldos-dast` (spec en el PR #117) |
| Resultado | **🟡 4 de 6 tasks**: T01 (preparación), T02 (primer respaldo real), T03 (DAST con sesión) y T04 (runbook). Faltan T05 (restauración real por Victor) y T06 (cierre) |

No se leyeron ni mostraron `appsettings.Development.json`, `terraform.tfvars` ni `terraform.tfstate`. Ningún secreto, cadena de conexión ni llave en los archivos.

## 1. Cambios

| Archivo | Task | Cambio |
| --- | --- | --- |
| `.github/workflows/backup.yml` (nuevo) | T02 | Semanal (domingo 08:00 UTC) y manual, solo desde `main`, `contents: read`, acciones fijadas por SHA. MongoDB Database Tools 100.20.1 y age v1.3.2 del sitio oficial con SHA-256 fijo (MongoDB: `release.json` oficial; age: digest del release en GitHub). `mongodump` con el usuario de solo lectura, restauración en `mongo:7.0.45` del job, comparación de conteos, cifrado con la llave pública, `shred` del archivo sin cifrar y artifact de 30 días |
| `.github/scripts/backup_verify.py` (nuevo) | T02 | Compara los conteos del log de `mongodump` con los restaurados (`mongosh` en el contenedor del servicio). Solo imprime totales |
| `.github/scripts/ephemeral_session.py` (nuevo) | T03 | Registra estudiante y arrendador (con perfil) en la API efímera, enmascara los tokens y deja el OpenAPI sin logout ni eliminación de cuenta. Se niega a correr contra una URL que no sea local |
| `.github/workflows/cd.yml` (`verify-ephemeral`) | T03 | Dos `zap-api-scan.py` con `Authorization: Bearer` (estudiante y arrendador), máximo 12 min cada uno, mismo `rules.tsv` y `zap_gate.py` (High falla); los tokens se quitan de los reportes; tiempo límite del job de 30 a 60 min |
| `docs/seguridad/respaldos.md` (nuevo) | T04 | Preparación de T01, cómo funciona, restauración y rotación |

## 1.1 Ajustes de la revisión (2026-12-01)

| Hallazgo | Corrección |
| --- | --- |
| El token del segundo rol podía vencer (dura 15 min) | Una sesión por rol justo antes de su escaneo (`ephemeral_session.py --role`) y máximo 10 min de escaneo activo (`zap_session_scan.sh`) |
| La sesión no se validaba | Sin token 401 y con token 200 en una ruta protegida del rol; si no, falla |
| `Authorization` sin límite de origen | Regla del Replacer con `url=^http://127\.0\.0\.1:8080/.*` y `servers` del OpenAPI fijado al origen efímero |
| Repositorio público | **D6 = A** (Victor, 2026-12-01): el workflow y su script pasan al repositorio privado `TheHouse-Backups` y se quitan del backend; allí el workflow se detiene si el repositorio deja de ser privado |
| Sin huella del archivo cifrado | SHA-256 del `.age` en el log |

## 2. Validación local (2026-12-01)

| Comprobación | Resultado |
| --- | --- |
| YAML de `backup.yml` y `cd.yml` | Válidos (`yaml.safe_load`) |
| `py_compile` de los dos scripts | OK |
| Lectura del log de `mongodump` | Toma solo las colecciones de `thehouse_u2` con sus conteos |

**Límite:** Docker no estaba disponible en el equipo, así que el respaldo y los escaneos con sesión se prueban por primera vez en GitHub Actions. Si `verify-ephemeral` falla, el CD no despliega y producción sigue en la revisión anterior.

## 2.1 DAST con sesión en GitHub Actions (T03, 2026-12-01)

Primer CD con NV-29: run [46592169773](https://github.com/thehouse-team/TheHouse-Backend/actions/runs/46592169773), commit `5ee00d1` (merge de #118), ZAP 2.17.0, job `verify-ephemeral` en verde. Reportes del artifact `verify-ephemeral` (14 días).

| Escaneo | Sesión | Rutas con alerta | High | Medium | Low | Info | Gate |
| --- | --- | --- | --- | --- | --- | --- | --- |
| `zap-api` (anterior, sin sesión) | — | 15 | **0** | 1 (90022, divulgación de error) | 3 | 2 | ✅ PASS |
| `zap-api-student` | Estudiante, comprobada (401 sin token, 200 con token) | **364** | **0** | 0 | 2 (90004 CORP, 100001 Content-Type) | 3 | ✅ PASS |
| `zap-api-landlord` | Arrendador con perfil, comprobada | **364** | **0** | 0 | 2 (90004 CORP, 100001 Content-Type) | 3 | ✅ PASS |

- **La sesión sí llegó:** con sesión, ZAP produjo resultados en 364 rutas por rol, contra 15 sin sesión. Los 401 y 399 avisos informativos «Client Error» son las respuestas 4xx esperadas del escaneo activo (validación, BOLA y conflictos).
- **Sin tokens publicados:** ningún JWT ni marcador `<token>` en los 6 reportes.
- **Pendiente de seguimiento (no bloquea, Medium):** la alerta 90022 del escaneo sin sesión ya existía antes de NV-29; se revisa aparte.

## 2.2 Repositorio privado de respaldos (D6 = A)

`thehouse-team/TheHouse-Backups` creado por Victor (privado). Contenido inicial subido por el agente con su autorización (commit `c4c5c44` en `main`): `backup.yml`, `scripts/backup_verify.py` y `README.md`. GitHub lo registra como workflow activo «Respaldo semanal de MongoDB».

## 2.3 Preparación y primer respaldo real (T01 y T02, 2026-12-01)

**T01:** el responsable de Atlas creó el usuario `thehouse-backup` con rol `read` solo en `thehouse_u2`. Victor cargó su cadena en el secreto `MONGODB_BACKUP_URI` de `TheHouse-Backups` (17:55 UTC) y la llave pública de `age` en la variable `BACKUP_AGE_RECIPIENT` (formato válido, 62 caracteres). La llave privada quedó fuera de GitHub, bajo custodia de Victor.

**Primera corrida (run 46709127073):** `mongodump` funcionó (7.9 MB) y también la restauración, pero la verificación falló: `mongodump` 100.20.1 escribe el namespace con `%#q` de Go (``done dumping `db.coleccion` (N documents)``) y la expresión regular no aceptaba las comillas invertidas. El job **falló cerrado**: no cifró, no subió nada y borró el archivo sin cifrar. Corregido en `TheHouse-Backups` PR #1 (`21c4c2c`), con el formato confirmado en el código fuente de mongo-tools 100.20.1.

**Segunda corrida ([46709856165](https://github.com/thehouse-team/TheHouse-Backups/actions/runs/46709856165), `21c4c2c`):** ✅ en verde.

| Comprobación | Resultado |
| --- | --- |
| Repositorio | Privado (comprobado por el job) |
| Herramientas | MongoDB Database Tools 100.20.1 y age v1.3.2, SHA-256 verificados |
| `mongodump` | 5 s, 7,932,317 bytes comprimidos |
| Restauración en `mongo:7.0.45` del job | 40 colecciones respaldadas y 40 restauradas |
| Conteos | 1,956 documentos respaldados y 1,956 restaurados: **iguales en todas las colecciones** |
| Cifrado | `thehouse_u2-20261201T180157Z.archive.gz.age`, 7,934,453 bytes |
| SHA-256 del archivo cifrado | `a04be2fcfb05f9485d44c639e41b51e4ebb40b65e80dd86775bda5e887257aa4` |
| Artifact | `mongo-backup-46709856165`, privado, vence el 2026-12-31 |
| Archivo sin cifrar | Borrado con `shred`; no se subió |

## 3. Pendiente

1. **T05 (Victor):** restaurar la copia `mongo-backup-46709856165` en una base local o de prueba, siguiendo `docs/seguridad/respaldos.md`, y comprobar 1,956 documentos. Con esto se mide el RTO real.
2. **T06:** cerrar esta evidencia.
