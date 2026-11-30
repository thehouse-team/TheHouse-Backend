# Respuesta a incidentes de seguridad (NV-27 R06)

Runbook para el piloto. Fuente de las alertas: el workflow **Monitoreo de seguridad** (`.github/workflows/security-monitor.yml`), que abre un issue con la etiqueta `security-monitor` cuando una señal pasa su umbral, más Application Insights (Smart Detection).

## 1. Detección y clasificación

| Señal | Posible causa | Severidad inicial |
| --- | --- | --- |
| Logins fallidos o 429 muy altos | Fuerza bruta o relleno de credenciales | Media |
| 403 altos | Intentos de acceso a recursos ajenos (BOLA) o a rutas de staff | Media |
| 5xx altos | Falla de dependencia o ataque de denegación | Media |
| Cambio de rol de staff no planeado | Uso indebido de la línea de comandos | **Alta** |
| Bloqueos de MFA | Alguien prueba códigos de una cuenta con contraseña conocida | **Alta** |
| Bitácora con la cadena rota | Alteración de `audit_events` | **Crítica** |

## 2. Contención (primeros 30 minutos)

| Situación | Acción |
| --- | --- |
| Cuenta comprometida | `POST /api/v1/admin/users/{id}/suspend` (cierra sus sesiones en todas las réplicas) |
| Staff comprometido | `--revoke-role <correo> <rol> --allow-production-role-change` y suspender la cuenta |
| Secreto expuesto | Rotarlo según `rotacion-credenciales.md` |
| Firma JWT expuesta | Rotar `jwt-signing-key` **sin** traslape: todas las sesiones se cierran |
| Tráfico abusivo | Revisar los límites de NV-03; bajar `max_replicas` si el costo corre riesgo |
| Bitácora rota | `dotnet TheHouse.dll --verify-audit` vía `az containerapp exec` para ubicar la secuencia; respaldo de `audit_events` antes de cualquier cambio |

## 3. Erradicación y recuperación

1. Identificar la causa con Application Insights (`X-Correlation-ID`) y la bitácora (`GET /api/v1/admin/audit`).
2. Corregir con el flujo normal: spec o corrección, PR, CI, CD con aprobación.
3. Verificar con `/health/ready`, las pruebas en Azure (`.azure-check`) y una corrida manual del monitoreo.

## 4. Comunicación

- Avisar al equipo (Victor, Isai, Mobile, GenAI y ML) por el canal privado del proyecto, sin datos personales.
- Si hubo acceso a datos personales, informar a los usuarios afectados según el aviso de privacidad.

## 5. Cierre

Registrar en `memoria.md` una entrada M-BE con: qué pasó, impacto, causa, acciones y lecciones. Cerrar el issue del monitoreo con el enlace.
