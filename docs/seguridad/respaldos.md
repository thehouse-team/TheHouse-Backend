# Respaldos de MongoDB (NV-29 R01, R02 y R04)

Atlas M0 no tiene respaldos automáticos. El workflow **«Respaldo semanal de MongoDB»** respalda `thehouse_u2` cada domingo a las 08:00 UTC y también se puede correr a mano. Vive en el repositorio **privado** `thehouse-team/TheHouse-Backups` (`.github/workflows/backup.yml` y `scripts/backup_verify.py`), no en el backend, que es público (decisión D6 = A). Decisión: M-BE-101.

## Cómo funciona

1. `mongodump` con el usuario de Atlas **de solo lectura** `thehouse-backup` (secreto `MONGODB_BACKUP_URI`).
2. El respaldo se **restaura en un MongoDB temporal del job** y se comparan los conteos de cada colección. Si no coinciden, el job falla y no se sube nada.
3. Se **cifra con la llave pública** de `age` (variable `BACKUP_AGE_RECIPIENT`). La llave privada **no está en GitHub**: la guarda Victor. Nadie con acceso al repositorio puede abrir el respaldo.
4. El archivo sin cifrar se borra con `shred` y solo se sube `thehouse_u2-<fecha>.archive.gz.age` como artifact por **30 días** (4 copias semanales).

Las herramientas (MongoDB Database Tools 100.20.1 y age v1.3.2) se descargan del sitio oficial y se verifican con su SHA-256 antes de usarlas. El job imprime el SHA-256 del archivo cifrado para detectar si el artifact se corrompe o se cambia.

## Límites que hay que conocer

| Tema | Qué significa |
| --- | --- |
| **Consistencia** | `mongodump` sin `--oplog` (Atlas M0 no lo permite) no es una foto atómica: si hay escrituras mientras corre, el respaldo puede mezclar momentos distintos. La comparación de conteos demuestra que **el respaldo se restaura completo**, no que coincida al documento con producción ni que sea consistente entre colecciones. Por eso corre los domingos a las 08:00 UTC (02:00 en Ciudad de México), con poca actividad |
| **RPO** | Hasta 7 días con respaldos semanales que salen bien. Si una corrida falla, el RPO real crece hasta la última buena |
| **RTO** | Objetivo de 4 horas, sin medir todavía: se mide en la primera restauración real (NV-29 T05) |
| **Retención** | 30 días (4 copias). GitHub Actions no es almacenamiento inmutable: alguien con permisos puede borrar los artifacts. Conviene que Victor guarde también una copia cifrada propia |
| **Red** | Atlas acepta conexiones de cualquier IP (`0.0.0.0/0`, riesgo aceptado en M-BE-088). Por eso el runner de GitHub llega sin cambios; restringir la red de Atlas sin costo no es posible con runners de GitHub, porque sus IP cambian |
| **Repositorio** | Privado (`TheHouse-Backups`); ver D6 abajo |

## D6: por qué el respaldo vive en un repositorio privado

El backend es **público**: cualquier usuario de GitHub puede descargar sus artifacts. Aunque el respaldo va cifrado con `age`, publicar una copia de datos personales de producción no es aceptable. Victor eligió el **2026-12-01 la opción A**: un repositorio privado de la organización, `thehouse-team/TheHouse-Backups`, solo para el respaldo. Costo $0 (minutos y 500 MB de almacenamiento del plan gratuito). El workflow se detiene antes del `mongodump` si ese repositorio deja de ser privado.

## Preparación (una sola vez, la hace Victor)

**0. Repositorio privado** (ya decidido en D6):

```powershell
gh repo create thehouse-team/TheHouse-Backups --private --description "Respaldos cifrados de TheHouse (NV-29)"
```

El contenido inicial (workflow, script y README) lo sube el agente con la autorización de Victor.

**1. Usuario de solo lectura en Atlas**

Atlas → Database Access → Add New Database User:
- Authentication: Password (generada por Atlas, con «Autogenerate Secure Password»).
- Username: `thehouse-backup`.
- Database User Privileges → Specific Privileges → `read` en la base `thehouse_u2`. **Nada más.**

**2. Secreto en GitHub** (la cadena no se escribe en la terminal ni queda en el historial):

```powershell
gh secret set MONGODB_BACKUP_URI --repo thehouse-team/TheHouse-Backups
```

`gh` pide el valor sin mostrarlo. Pega la cadena `mongodb+srv://thehouse-backup:<contraseña>@<cluster>/` del usuario nuevo.

**3. Llaves de cifrado**

```powershell
winget install --id FiloSottile.age -e
age-keygen -o thehouse-backup.agekey
```

- La línea `Public key: age1…` es la **llave pública**. Cárgala en GitHub:
  ```powershell
  gh variable set BACKUP_AGE_RECIPIENT --repo thehouse-team/TheHouse-Backups --body "age1…"
  ```
- El archivo `thehouse-backup.agekey` es la **llave privada**. Guárdalo en tu gestor de contraseñas y bórralo del disco. **Sin ella no se puede restaurar ningún respaldo.** No se sube a ningún lado.

**4. Primera corrida:** GitHub → `TheHouse-Backups` → Actions → «Respaldo semanal de MongoDB» → Run workflow (rama `main`).

## Restaurar un respaldo

Nunca restaurar sobre producción sin autorización: primero en una base local o de prueba.

1. Descarga el artifact `mongo-backup-<run>` de la corrida (GitHub → `TheHouse-Backups` → Actions → la corrida → Artifacts), descomprime el `.zip` y compara su SHA-256 con el que imprimió el job:
   ```powershell
   (Get-FileHash thehouse_u2-<fecha>.archive.gz.age -Algorithm SHA256).Hash
   ```
2. Descifra con la llave privada:
   ```powershell
   age -d -i thehouse-backup.agekey -o thehouse_u2.archive.gz thehouse_u2-<fecha>.archive.gz.age
   ```
3. Restaura en una base local o de prueba (MongoDB Database Tools):
   ```powershell
   mongorestore --uri "mongodb://127.0.0.1:27017" --gzip --archive=thehouse_u2.archive.gz --nsInclude "thehouse_u2.*"
   ```
4. Compara los conteos con los que imprimió el job («Documentos respaldados: N»):
   ```powershell
   mongosh --quiet --eval "const d=db.getSiblingDB('thehouse_u2'); let t=0; d.getCollectionNames().forEach(c=>t+=d.getCollection(c).countDocuments({})); print(t)"
   ```
5. Borra el archivo descifrado al terminar.

## Rotación

La contraseña de `thehouse-backup` se rota con el mismo procedimiento de `docs/seguridad/rotacion-credenciales.md`: se genera una nueva en Atlas y se vuelve a correr `gh secret set MONGODB_BACKUP_URI`. Si se pierde o se expone la llave privada, se genera un par nuevo, se actualiza `BACKUP_AGE_RECIPIENT` y se aceptan como perdidos los respaldos anteriores.
