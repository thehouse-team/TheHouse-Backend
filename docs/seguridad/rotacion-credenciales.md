# Rotación de credenciales (NV-27 R04)

Procedimiento para rotar las credenciales del backend sin cortar el servicio. Lo ejecuta Victor; ningún valor se escribe en el repositorio, en Terraform ni en un chat. Frecuencia: **cada 90 días** y de inmediato si una credencial se expone (M-BE-096 D5).

## Reglas

1. El valor nuevo se genera en la consola del proveedor o con `openssl rand -base64 48`, se carga en Key Vault con `az keyvault secret set --vault-name kv-thehouse-u2 --name <secreto> --file <archivo>` y el archivo temporal se borra.
2. La Container App lee el secreto por referencia (`keyvaultref:`). Se crea una revisión nueva con `az containerapp revision copy` y se verifica `/health/ready` antes de quitar el valor anterior.
3. Cada rotación se anota en el registro de abajo, sin valores.

## Secretos

| Secreto | Dónde se rota | Cómo sin cortar el servicio |
| --- | --- | --- |
| `mongodb-uri` | Atlas → Database Access → usuario `thehouse-backend` → Edit Password | Cambiar la contraseña, actualizar el secreto y crear revisión. Atlas aplica la contraseña nueva de inmediato: hacerlo en un horario sin uso |
| `redis-connection` | Upstash → la base → Reset password | Igual que Atlas |
| `jwt-signing-key` | Key Vault | 1) Copiar el valor actual a `jwt-previous-signing-key` (variable `JWT_PREVIOUS_SIGNING_KEY`). 2) Cargar el nuevo en `jwt-signing-key`. 3) Crear revisión: los tokens nuevos llevan el `kid` nuevo y los anteriores siguen válidos. 4) Después de 2 horas, quitar `jwt-previous-signing-key` y crear otra revisión |
| `mfa-encryption-key` | Key Vault | No se rota sin volver a cifrar los secretos TOTP (cada registro guarda `keyVersion`); si se expone, cada usuario vuelve a inscribir su MFA |
| `media-document-master-key` | Key Vault | No se rota sin volver a cifrar los documentos (fuera de alcance de NV-27 §5) |
| `firebase-service-account` | Consola de Google Cloud → cuenta de servicio → Keys | Crear llave nueva, cargarla, crear revisión y borrar la anterior |
| `genai-service-key` | Coordinado con TheHouse-GenAI | Cargar la nueva en los dos servicios y crear revisiones |

## Registro de rotaciones

| Fecha | Secreto | Motivo | Quién | Verificación |
| --- | --- | --- | --- | --- |
| 2026-11-30 | `jwt-signing-key` | Rotación inicial de NV-27 (D5) | Victor | `kid` nuevo, traslape con `jwt-previous-signing-key`, revisión `0000023` y `/health/ready` 200; la llave anterior se retiró el 2026-12-01 a las 02:07 UTC (`jwt-fin`) |
| 2026-12-01 | `mongodb-uri` (usuario `thehouse-backend`) | Contraseña expuesta en una conversación (M-BE-088, M-BE-098) | Responsable de Atlas + Victor | Versión nueva en Key Vault a las 17:30 UTC, fase `atlas`, reinicio y `/health/ready` 200 |
| 2026-12-01 | `redis-connection` | Rotación inicial de NV-27 (D5) | Responsable de Upstash + Victor | Versión nueva en Key Vault a las 17:37 UTC, fase `upstash`, reinicio y `/health/ready` 200 |
