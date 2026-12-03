# TheHouse Backend — Memoria de decisiones

Este documento no es un diario. Registra decisiones estables y pendientes bajo `constitution.md` y `AGENTS.md`. **APROBADO** significa directriz aceptada en el encargo, no implementación realizada ni autorización de specs. **PROPUESTO** requiere revisión; **PENDIENTE** carece de resolución/evidencia; **DESCARTADO** no se adopta en el alcance actual.

## M-BE-001 — Bootstrap técnico existente

- **Decisión:** conservar `TheHouse.slnx` y los siete proyectos raíz existentes, sin `src/` ni `tests/`.
- **Estado:** APROBADO.
- **Justificación:** precondición técnica satisfecha; compilación previa con 0 errores y 0 advertencias.
- **Impacto:** esta entrega no recrea, renombra, mueve o modifica proyectos, código, referencias ni configuración de aplicación. No repite build/restore/tests.

## M-BE-002 — Stack de backend

- **Decisión:** C#, .NET 10 y ASP.NET Core Web API; REST, JSON, HTTPS y OpenAPI.
- **Estado:** APROBADO.
- **Justificación:** tecnologías aprobadas y alineadas con los proyectos actuales.
- **Impacto:** los contratos y fundamentos futuros deben usar este stack; aprobar tecnología no instala paquetes.

## M-BE-003 — Clean Architecture y referencias actuales

- **Decisión:** TheHouse → Application e Infrastructure; Infrastructure → Application y Domain; Application → Domain; Domain sin dependencias internas.
- **Estado:** APROBADO.
- **Justificación:** referencias verificadas en la solución actual; Dependency Rule hacia el núcleo.
- **Impacto:** host como composition root, puertos internos y adaptadores externos. No modificar referencias ni introducir tipos de infraestructura en Domain.

## M-BE-004 — Modular Monolith

- **Decisión:** monolito modular con límites de módulo y contratos explícitos, no microservicios.
- **Estado:** APROBADO.
- **Justificación:** reduce complejidad operativa académica conservando separación y escalado horizontal.
- **Impacto:** futura propiedad de datos por módulo y ausencia de ciclos; no se crean módulos de negocio ahora.

## M-BE-005 — SDD, independencia y autorización

- **Decisión:** ninguna implementación sin spec, plan y task aprobados; cada incremento relevante tiene spec independiente.
- **Estado:** APROBADO.
- **Justificación:** control de alcance, trazabilidad y revisión humana.
- **Impacto:** NV-01/02/03 son borradores bloqueados. La preparación de gobierno está autorizada, la ejecución no. No existe spec de implementación activa.

## M-BE-006 — Gobierno de agentes y skills

- **Decisión:** jerarquía constitution → AGENTS → memoria → spec → plan → task; siete perfiles y ocho skills reutilizables.
- **Estado:** APROBADO.
- **Justificación:** especialización con una autoridad común y sin autoaprobación.
- **Impacto:** perfiles OpenCode de revisión en lectura; declarar SPEC ACTIVA, PLAN ACTIVO, TASK ACTIVO y ESTADO AUTORIZADO. Sin permiso: BLOCKED. PASS no es autorización humana.

## M-BE-007 — Persistencia NoSQL

- **Decisión:** MongoDB con MongoDB.Driver como dirección de persistencia, encapsulada en Infrastructure.
- **Estado:** APROBADO.
- **Justificación:** elección explícita del proyecto; diseño por patrones de acceso e índices.
- **Impacto:** modelado documental, consistencia y conexiones se planifican en NV-03; no hay conexión, driver nuevo, repositorio o entidad implementados por esta entrega.

## M-BE-008 — Redis y caché distribuida

- **Decisión:** Redis para caché compartida y controles distribuidos que futuras specs requieran; claves, TTL e invalidación explícitos.
- **Estado:** APROBADO.
- **Justificación:** dos instancias no pueden depender de memoria privada para coherencia.
- **Impacto:** definir cache-aside, atomicidad, reconexión y degradación por tipo de dato; no autoriza implementar Redis.

## M-BE-009 — Stateless, réplicas y balanceo

- **Decisión:** API stateless, mínimo dos instancias y Load Balancer, sin dependencia de sticky sessions.
- **Estado:** APROBADO.
- **Justificación:** escalado horizontal y reemplazo de instancias sin pérdida de estado.
- **Impacto:** NV-03 debe probar distribución, fallos y consistencia entre réplicas; no describe un despliegue ya existente.

## M-BE-010 — COST-001

- **Decisión:** costo obligatorio del entorno académico = $0 para todo recurso y ciclo de vida.
- **Estado:** APROBADO.
- **Justificación:** restricción académica no negociable por un agente.
- **Impacto:** costo incierto, expiración de créditos o riesgo no controlado bloquean aprovisionamiento. Presupuesto/alerta no limita por sí solo cobros. Ningún proveedor se considera gratuitamente viable sin evidencia.

## M-BE-011 — Proveedor cloud y matriz pendiente

- **Decisión:** comparar únicamente AWS, Azure y Google Cloud; no seleccionar todavía proveedor.
- **Estado:** PENDIENTE.
- **Justificación:** faltan evidencia vigente de cuotas, costos y elegibilidad para el conjunto completo.
- **Impacto:** NV-03-R10/T16-T17 reserva la matriz comparativa y el gate de costo; registrar para cada proveedor compute, dos instancias, Load Balancer, HTTPS, container hosting, observabilidad, storage/CDN, Redis, MongoDB connectivity, Terraform, requiere tarjeta, riesgo de cobro y costo esperado. No provisionar antes del gate de costo.
- **Actualización 2026-11-06:** sustituida por M-BE-028 y constitution §30 1.1.0 (Azure seleccionado), aprobada en M-BE-057.

## M-BE-012 — Contrato y fundamentos HTTP

- **Decisión:** NV-01 preparará DI, Configuration, Problem Details, Validation Foundation, API Versioning, OpenAPI, Health Checks, Correlation IDs, Response Compression, Rate Limiting, Pagination, Exception Handling y Modular Boundaries.
- **Estado:** PROPUESTO.
- **Justificación:** fundamentos transversales anteriores al negocio, pendientes de revisión de la spec.
- **Impacto:** no crear endpoints funcionales ni reabrir bootstrap. Convenciones y valores concretos se aprueban antes de implementar.

## M-BE-013 — Seguridad futura y ciclo de tokens

- **Decisión:** JWT, Refresh Tokens y Logout como capacidades futuras de specs funcionales separadas.
- **Estado:** APROBADO.
- **Justificación:** se requiere autenticación con validación completa, rotación, revocación y pruebas de abuso.
- **Impacto:** NV-05 definirá Login y ciclo de refresh; NV-06 definirá Logout y revocación compartida. No hay JWT implementado o autorizado; se prohíbe fallback local de revocación que diverja entre réplicas.

## M-BE-014 — Secretos y defensa por defecto

- **Decisión:** mínimo privilegio, autorización por recurso, validación, TLS y secretos fuera del repositorio, imágenes, logs y documentos.
- **Estado:** APROBADO.
- **Justificación:** prevención de exposición y abuso antes de despliegue.
- **Impacto:** placeholders en planificación; rate limiting global debe distinguirse del local; los fallos de dependencias de seguridad no pueden abrir acceso silenciosamente.

## M-BE-015 — Proyectos de testing existentes

- **Decisión:** conservar TheHouse.UnitTests para Domain/Application, TheHouse.IntegrationTests para HTTP/composición/adaptadores y TheHouse.SecurityTests para controles y abuso.
- **Estado:** APROBADO.
- **Justificación:** proyectos ya presentes, xUnit y herramientas base ya referenciados.
- **Impacto:** la prueba unitaria actual está vacía; las otras suites no contienen pruebas de negocio. No confundir existencia o un placeholder correcto con cobertura funcional. No se ejecutan ni modifican pruebas en esta entrega.

## M-BE-016 — Testing ampliado

- **Decisión:** planificar WebApplicationFactory, Stryker.NET (mutación), PactNet (contratos), NBomber (performance), OWASP ZAP (DAST) y RESTler (REST fuzzing), además de xUnit.
- **Estado:** PROPUESTO.
- **Justificación:** verificar comportamiento, compatibilidad, resistencia y calidad más allá de cobertura de líneas.
- **Impacto:** NV-02 fija alcance, fixtures, permisos, evidencias y umbrales revisables; ninguna herramienta adicional se instala y no se crean proyectos nuevos aquí.

## M-BE-017 — DevSecOps y supply chain

- **Decisión:** planificar Semgrep, SonarCloud/SonarAnalyzer, NuGet vulnerability scanning, CycloneDX, Trivy, Dockle y Cosign junto con testing dinámico y quality gates.
- **Estado:** PROPUESTO.
- **Justificación:** seguridad de código, dependencias, artefactos y ejecución en un flujo verificable.
- **Impacto:** fallos/omisiones de controles obligatorios bloquean, no se reportan como aprobados. Licencias, cuotas, compatibilidad .NET 10, baselines y umbrales se revisan antes de activación; SonarCloud solo si cumple costo $0.

## M-BE-018 — Observabilidad

- **Decisión:** OpenTelemetry para trazas/métricas y correlación con logs estructurados, con retención limitada y sin PII/secretos.
- **Estado:** APROBADO.
- **Justificación:** diagnóstico de peticiones y dependencias a través de varias instancias.
- **Impacto:** NV-01 define IDs y health; NV-03 define exportación, cardinalidad y evidencia de costo. Exportadores y backends concretos pendientes.

## M-BE-019 — Docker, Terraform y GitHub Actions

- **Decisión:** tecnologías aprobadas para contenerización, IaC y CI/CD futuras.
- **Estado:** APROBADO.
- **Justificación:** reproducibilidad, revisión, escaneo y ciclo de vida controlado.
- **Impacto:** NV-02 planifica pipeline/seguridad; NV-03 planifica imagen e infraestructura con creación y destrucción. No crear archivos operativos ni recursos ahora. La validación de imágenes en NV-02 depende de un artefacto futuro autorizado en NV-03.

## M-BE-020 — Versionamiento y Git Flow

- **Decisión:** documentos y artefactos versionados; Git Flow con main, develop, feature, release y hotfix, PR y revisión humana.
- **Estado:** APROBADO.
- **Justificación:** trazabilidad de contratos y cambios académicos.
- **Impacto:** convención futura, no autorización para iniciar repositorio o hacer operaciones Git de escritura. La estrategia concreta de versión API se propone en NV-01.

## M-BE-021 — Referencias metodológicas analizadas

- **Decisión:** usar solo como referencia los README de [WebAPIDevSecOps](https://github.com/edelomeza/WebAPIDevSecOps) y [WebAPIDevSecOpsScalling](https://github.com/edelomeza/WebAPIDevSecOpsScalling), consultados por HTTPS en lectura.
- **Estado:** APROBADO.
- **Justificación:** muestran secuenciación de SAST/SCA/SBOM/DAST, suites, escaneo/firma de imágenes, Redis, escalado y observabilidad.
- **Impacto:** no hubo clone ni copia de código. Son declaraciones documentales externas, no resultados ejecutados ni auditoría de sus workflows. NV-02 contiene el análisis y adaptación, sin importar su SQL Server, cantidades de tests, umbrales o fallbacks locales de seguridad.

## M-BE-022 — Soluciones no adoptadas

- **Decisión:** descartar en el alcance actual microservicios, SQL Server/EF Core por imitación de ejemplos, estado de seguridad exclusivamente local y proveedores cloud distintos de AWS/Azure/GCP.
- **Estado:** DESCARTADO.
- **Justificación:** contradicen stack, scope o objetivo de consistencia horizontal.
- **Impacto:** ni los repositorios externos ni las herramientas sugeridas amplían la arquitectura aprobada. Cambiar una decisión requiere revisión formal.

## M-BE-023 — Roadmap funcional; solo registro

- **Decisión:** reservar la siguiente secuencia, sin crear carpetas, requisitos operativos ni tasks funcionales todavía:

| NV | Incremento futuro |
| --- | --- |
| NV-04 | User Registration |
| NV-05 | Login |
| NV-06 | Logout |
| NV-07 | Property Core |
| NV-08 | University Catalog |
| NV-09 | Buildings and Rooms |
| NV-10 | Search and Map |
| NV-11 | Favorites |
| NV-12 | Visits |
| NV-13 | Chat |
| NV-14 | Rental Closing |
| NV-15 | Reviews |
| NV-16 | Notifications |
| NV-17 | Smart Match |

- **Estado:** PROPUESTO.
- **Justificación:** separar incrementos de negocio y evitar implementación sin diseño.
- **Impacto:** cada incremento necesitará su propia spec, plan, task y aprobación humana. El roadmap no aprueba ejecución ni crea contratos.

## M-BE-024 — Prioridad académica próxima

- **Decisión:** priorizar Registration, Login, Logout, cuatro endpoints adicionales y backend desplegado en el siguiente ciclo de revisión.
- **Estado:** APROBADO.
- **Justificación:** prioridad académica comunicada; requiere una entrega pequeña y demostrable.
- **Impacto:** los cuatro endpoints adicionales aún no están definidos; su selección, contratos y aceptación quedan pendientes. La prioridad no permite omitir fundamentos, seguridad, costo $0 ni aprobación del despliegue.

## M-BE-025 — UnitTest residual

- **Decisión:** conservar `UnitTest/` y reportarlo sin eliminar.
- **Estado:** PENDIENTE.
- **Justificación:** contiene solo `obj/` con `project.assets.json`, `project.nuget.cache`, `UnitTest.csproj.nuget.dgspec.json`, `UnitTest.csproj.nuget.g.props` y `UnitTest.csproj.nuget.g.targets`; el dgspec referencia el antiguo UnitTest.csproj, que no existe físicamente allí ni está en la solución.
- **Impacto:** parece residuo de restauración del proyecto renombrado, sin código fuente. Cualquier limpieza requiere autorización humana independiente; esta entrega no toca su contenido.

## M-BE-026 — Estado de las specs y decisiones pendientes

- **Decisión:** preparar NV-01 Foundation, NV-02 DevSecOps y NV-03 Scaling Cloud con trazabilidad completa y todas las tasks abiertas.
- **Estado:** APROBADO.
- **Justificación:** completar exclusivamente gobierno y planificación, no implementación.
- **Impacto:** las tres specs, planes y task lists siguen en borrador: **⛔ NO EJECUTAR**. Pendientes de revisión humana: convenciones HTTP, umbrales de calidad, contratos consumidores, SLO de carga, módulos de negocio, proveedor/servicios cloud, elegibilidad $0 y autorización de rutas futuras. Siguiente paso: revisar y autorizar la primera spec, sin iniciar código automáticamente.

## M-BE-027 — Separación SDD/implementación y verificación iterativa DevSecOps

- **ID:** M-BE-027
- **Decisión:** Separar obligatoriamente la preparación SDD de la implementación y exigir verificación iterativa de coherencia SDD y seguridad durante cada incremento ejecutable.
- **Estado:** APROBADO.
- **Fecha:** 2026-11-02.
- **Aprobador:** Victor Manuel Jose Jose.
- **Justificación:** Evitar que un agente interprete la creación de una spec como autorización de implementación y detectar contradicciones, secretos, fallos de autorización, validación o exposición de datos antes de cerrar cada task.
- **Impacto:** Todos los agentes, specs y futuras implementaciones del Backend deberán respetar este flujo. Ninguna task podrá cerrarse con contradicciones SDD o hallazgos bloqueantes de seguridad dentro del alcance.

## M-BE-028 — Azure Container Apps como objetivo de despliegue U2

- **ID:** M-BE-028
- **Decisión:** Designar Microsoft Azure con Azure Container Apps como objetivo de despliegue exclusivo de la Entrega Unidad 2, condicionado a COST-001 y a la demostración de viabilidad de costo $0.
- **Estado:** APROBADO.
- **Fecha:** 2026-11-02.
- **Aprobador:** Victor Manuel Jose Jose.
- **Justificación:** autorización humana explícita para la entrega U2; permite planificar imagen, registry, Container Apps, réplicas y observabilidad sobre un proveedor concreto.
- **Impacto:** autorización limitada a U2; no resuelve la matriz comparativa NV-03-R10/T16 ni la decisión general M-BE-011, y no autoriza `terraform apply`, creación de recursos ni gasto. Antes de aplicar debe documentarse servicios, SKU, free allowance, dos réplicas, registry, logging, egress, Redis, MongoDB, tarjeta, riesgo y destrucción; si no se demuestra compatibilidad con COST-001, el resultado es BLOCKED.

## M-BE-029 — Endpoints U2 aprobados

- **ID:** M-BE-029
- **Decisión:** Unidad 2 utilizará exactamente estos siete endpoints: `POST /api/v1/auth/register`, `POST /api/v1/auth/login`, `POST /api/v1/auth/logout`, `GET /api/v1/properties`, `GET /api/v1/properties/{id}`, `GET /api/v1/universities` y `GET /api/v1/universities/{id}`.
- **Estado:** APROBADO.
- **Fecha:** 2026-11-02.
- **Aprobador:** Victor Manuel Jose Jose.
- **Justificación:** cerrar el alcance académico de U2 y evitar invención, sustitución o fusión de endpoints durante la implementación.
- **Impacto:** no se agregan endpoints a U2 sin nueva spec y aprobación humana. La decisión no autoriza implementación; la ejecución sigue bloqueada hasta la autorización de Fase B. Los contratos y tasks están en NV-04 a NV-08.

## M-BE-030 — División funcional NV-04 a NV-08

- **ID:** M-BE-030
- **Decisión:** dividir U2 en cinco specs funcionales independientes: NV-04 User Registration, NV-05 Login, NV-06 Logout, NV-07 Property Core (solo lectura de listado y detalle) y NV-08 University Catalog (solo lectura de listado y detalle, con seed mínimo).
- **Estado:** APROBADO.
- **Fecha:** 2026-11-02.
- **Aprobador:** Victor Manuel Jose Jose.
- **Justificación:** aplicar SDD-002 y mantener requisitos, planes, tasks y evidencia separados por incremento, sin fusionar scopes.
- **Impacto:** cada una de las cinco specs funcionales tiene `spec.md`, `plan.md` y `task.md` en versión `1.0.0-u2`, aprobación documental y ejecución bloqueada. NV-07 no autoriza CRUD ni módulos de favoritos, visitas, chat o Smart Match. NV-08 no autoriza búsqueda avanzada ni catálogo masivo. NV-02 permanece ⛔ NO EJECUTAR.

## M-BE-031 — Reemisión documental NV-01/NV-03 1.1.0-u2

- **ID:** M-BE-031
- **Decisión:** reemitir NV-01 Foundation y NV-03 Scaling Cloud como versión `1.1.0-u2`, con tasks U2 explícitas, límites técnicos de MongoDB/Redis/JWT en NV-01 y Azure Container Apps en NV-03.
- **Estado:** APROBADO.
- **Fecha:** 2026-11-02.
- **Aprobador:** Victor Manuel Jose Jose.
- **Justificación:** superar el bloqueo del preflight U2 sin implementar, manteniendo la separación entre documentación aprobada y ejecución autorizada.
- **Impacto:** la documentación queda aprobada para U2, pero la implementación sigue **BLOCKED** hasta la autorización de Fase B. `terraform apply` y `terraform destroy` requieren confirmación humana separada. M-BE-028 sigue vigente y M-BE-011 continúa pendiente para la selección general de proveedor. La referencia de M-BE-028 a NV-03-R10/T16 se interpreta conforme a esta versión: R10/T16 documentan evidencia de costo Azure U2, no una matriz comparativa general.

## M-BE-032 — Hash de contraseñas con PBKDF2 210000 iteraciones

- **ID:** M-BE-032
- **Decisión:** usar PBKDF2-HMAC-SHA256 con 210000 iteraciones, sal aleatoria de 16 bytes y subclave de 32 bytes, con formato versionado `pbkdf2-sha256$210000$...`.
- **Estado:** APROBADO.
- **Fecha:** 2026-11-05.
- **Aprobador:** Victor Manuel Jose Jose.
- **Justificación:** aumentar el costo de la fuerza bruta sin almacenar contraseñas en claro; la implementación y las pruebas de seguridad ya verifican el parámetro.
- **Impacto:** cualquier reducción de iteraciones o cambio de algoritmo requiere nueva decisión y migración controlada. No se almacenan credenciales ni sales en repositorios, logs o evidencia.

## M-BE-033 — Rate limit distribuido en Redis con script Lua

- **ID:** M-BE-033
- **Decisión:** aplicar los límites de intentos con un contador atómico en Redis mediante script Lua (`INCR`, `PEXPIRE`, `PTTL`), compartido entre réplicas.
- **Estado:** APROBADO.
- **Fecha:** 2026-11-05.
- **Aprobador:** Victor Manuel Jose Jose.
- **Justificación:** evitar ventanas de carrera y límites inconsistentes cuando hay más de una réplica; no usar memoria local como respaldo de seguridad.
- **Impacto:** si Redis no está disponible, la operación se degrada de forma controlada y no abre controles; la disponibilidad del rate limit depende de Redis. Los cambios de claves, TTL o umbrales requieren nueva decisión y pruebas.

## M-BE-034 — Redis en Upstash gratuito en lugar de Redis Cloud

- **ID:** M-BE-034
- **Decisión:** usar Redis en Upstash con su plan gratuito para el estado compartido de U2, en lugar de Redis Cloud.
- **Estado:** APROBADO.
- **Fecha:** 2026-11-05.
- **Aprobador:** Victor Manuel Jose Jose.
- **Justificación:** cubrir revocación y límites distribuidos dentro de COST-001 sin introducir un recurso facturable.
- **Impacto:** la conexión TLS y las credenciales se administran como secreto fuera de Terraform y fuera del repositorio. El límite de conexiones, la latencia y la disponibilidad del plan gratuito deben revisarse antes de ampliar carga; el proveedor no se aprovisiona mediante Terraform.

## M-BE-035 — MongoDB Atlas M0

- **ID:** M-BE-035
- **Decisión:** usar MongoDB Atlas M0 gratuito para la persistencia de U2, con TLS y credenciales administradas fuera de Terraform.
- **Estado:** APROBADO.
- **Fecha:** 2026-11-05.
- **Aprobador:** Victor Manuel Jose Jose.
- **Justificación:** disponer de persistencia administrada sin crear un recurso MongoDB facturable en Azure.
- **Impacto:** Atlas M0 no se aprovisiona con Terraform y su endpoint es público con autenticación TLS; la aceptación literal de T07 sobre no exponer la base a Internet queda **REQUIERE DECISIÓN HUMANA** y T07 permanece abierta. No se deben imprimir cadenas de conexión ni credenciales.

## M-BE-036 — Imagen GHCR desplegada por digest

- **ID:** M-BE-036
- **Decisión:** publicar la imagen en `ghcr.io/thehouse-team/thehouse-backend` y desplegarla por digest OCI inmutable `@sha256:...`; prohibir `latest` y etiquetas mutables.
- **Estado:** APROBADO.
- **Fecha:** 2026-11-05.
- **Aprobador:** Victor Manuel Jose Jose.
- **Justificación:** garantizar que cada revisión ejecute exactamente el artefacto publicado y trazable a un commit.
- **Impacto:** la imagen actualmente desplegada es `@sha256:15f196af9c32fc843cf1723b4615f896668b0368b292e1246807ab0d03194775`, asociada al commit `c6518862788407fe678c1a524ad4d4b764dc6a71`; el HEAD posterior no está desplegado. Terraform valida el digest y no se permiten credenciales GHCR en Git, tfvars o state.

## M-BE-037 — Logs solo en streaming, sin Log Analytics

- **ID:** M-BE-037
- **Decisión:** mantener los logs de Container Apps en Streaming Only, sin aprovisionar Log Analytics Workspace ni Application Insights para U2.
- **Estado:** APROBADO.
- **Fecha:** 2026-11-05.
- **Aprobador:** Victor Manuel Jose Jose.
- **Justificación:** preservar COST-001 y evitar un recurso de observabilidad facturable.
- **Impacto:** no hay retención centralizada de trazas, métricas o logs; la evidencia operativa debe capturarse durante la ventana de verificación. Las tasks T11 y T12 permanecen abiertas porque no se demuestra correlación entre réplicas ni costo/retensión de telemetría.

## M-BE-038 — Secretos y variables administrados fuera de Terraform

- **ID:** M-BE-038
- **Decisión:** administrar secretos y variables de ejecución de Container Apps fuera de Terraform; el template de IaC solo crea el bootstrap y declara `ignore_changes` para secretos y variables de entorno.
- **Estado:** APROBADO.
- **Fecha:** 2026-11-05.
- **Aprobador:** Victor Manuel Jose Jose.
- **Justificación:** impedir que cadenas de conexión, claves JWT, credenciales de Redis o MongoDB entren en `.tf`, `terraform.tfvars` o `terraform.tfstate`.
- **Impacto:** el estado real puede divergir del bootstrap y debe revisarse con `terraform plan`; no se deben revertir variables validadas en Azure. La ausencia de secretos en el repositorio no autoriza a imprimirlos en evidencia o reportes.

## M-BE-039 — Réplicas 0–2 en operación y 2–2 solo en evaluación

- **ID:** M-BE-039
- **Decisión:** operar NV-03 con mínimo 0 y máximo 2 réplicas (scale-to-zero); usar exactamente 2–2 réplicas únicamente durante una ventana controlada de evaluación.
- **Estado:** APROBADO.
- **Fecha:** 2026-11-05.
- **Aprobador:** Victor Manuel Jose Jose.
- **Justificación:** reducir consumo fuera de la ventana de evaluación sin perder la capacidad de escalar; la regla HTTP `http-scaler` con `concurrent_requests=10` controla la escala.
- **Impacto:** el despliegue actual está en 0–2 y puede tener cero o una réplica; no satisface por sí solo la aceptación de dos réplicas de T08, T18 o T19. La ventana 2–2 debe activarse y evidenciarse de forma explícita. Esta decisión actualiza el estado de NV-03 frente a M-BE-026: T13, T15 y T23 quedan con evidencia; el resto sigue abierto.

## M-BE-040 — Responsable del backend

- **ID:** M-BE-040
- **Decisión:** designar a Victor Manuel Jose Jose como responsable del backend desde 2026-11-05.
- **Estado:** APROBADO.
- **Fecha:** 2026-11-05.
- **Aprobador:** Victor Manuel Jose Jose.
- **Justificación:** centralizar la responsabilidad sobre decisiones técnicas, autorizaciones, evidencia, seguridad y costo del backend.
- **Impacto:** el responsable debe aprobar cambios materiales y revisiones de evidencia; la designación no autoriza por sí sola implementación, `terraform apply`, `terraform destroy` ni gasto.

## M-BE-041 — Adopción de la regla HTTP http-scaler

- **ID:** M-BE-041
- **Decisión:** adoptar en el template Terraform la regla existente `http-scaler` de Azure Container Apps, con `concurrent_requests=10`.
- **Estado:** APROBADO.
- **Fecha:** 2026-11-05.
- **Aprobador:** Victor Manuel Jose Jose.
- **Justificación:** eliminar el drift entre Azure y Terraform sin cambiar el comportamiento operativo ya validado.
- **Impacto:** la regla queda declarada en `infra/terraform/main.tf`; `terraform plan` no propone cambios en recursos y solo actualiza salidas de estado. No se ejecutó `terraform apply`; cualquier cambio futuro de umbral debe registrarse y reflejarse en IaC.

## M-BE-042 — Entorno Testing para pruebas automatizadas

- **ID:** M-BE-042
- **Decisión:** los factories de pruebas usan el entorno `Testing` (`ApiConventions.TestingEnvironment`), que se comporta como Development (OpenAPI visible, sin HSTS) pero no carga `appsettings.Development.json`.
- **Estado:** APROBADO.
- **Fecha:** 2026-11-05.
- **Aprobador:** Victor Manuel Jose Jose.
- **Justificación:** la configuración local de desarrollo contiene conexiones reales a MongoDB y Redis; las pruebas no deben depender de ella ni poder escribir en servicios reales.
- **Impacto:** `dotnet test` pasa con o sin `appsettings.Development.json` presente. Production y Development no cambian su comportamiento.

## M-BE-043 — Seed en Production solo con bandera explícita

- **ID:** M-BE-043
- **Decisión:** los comandos `--seed-universities` y `--seed-properties` se rechazan en Production salvo con la bandera exacta `--allow-production-seed`; la ejecución autorizada se registra en el log como advertencia. La regla vive en `SeedCommandPolicy` y tiene pruebas de seguridad.
- **Estado:** APROBADO.
- **Fecha:** 2026-11-05.
- **Aprobador:** Victor Manuel Jose Jose.
- **Justificación:** cargar datos de demostración en el entorno de evaluación es intencional, pero no debe lograrse cambiando el nombre del entorno (`ASPNETCORE_ENVIRONMENT=Staging`), que desactiva la protección sin dejar rastro.
- **Impacto:** la bandera no omite `UniversitySeed__Enabled` ni `PropertySeed__Enabled`. NV-07 y NV-08 (spec y evidence) documentan el comando `az containerapp exec` actualizado. Requiere desplegar una imagen que incluya este cambio.

## M-BE-044 — Publicación GHCR desde main

- **ID:** M-BE-044
- **Decisión:** `u2-ghcr-publish.yml` permite la publicación manual (`workflow_dispatch` + `PUBLISH`) desde `main` además de `feature/u2-entrega`.
- **Estado:** APROBADO.
- **Fecha:** 2026-11-05.
- **Aprobador:** Victor Manuel Jose Jose.
- **Justificación:** `feature/u2-entrega` ya se integró a `main` (PR #2); las imágenes nuevas deben salir de la rama integrada.
- **Impacto:** se mantienen el gate manual, la confirmación explícita y el despliegue por digest. `VERSIONING.md` refleja ambas ramas.

## M-BE-045 — Finales de línea LF en el repositorio

- **ID:** M-BE-045
- **Decisión:** `.gitattributes` fija `* text=auto eol=lf`, en línea con `.editorconfig`.
- **Estado:** APROBADO.
- **Fecha:** 2026-11-05.
- **Aprobador:** Victor Manuel Jose Jose.
- **Justificación:** evitar mezclas CRLF/LF entre Windows y los runners Linux de CI.
- **Impacto:** el índice ya estaba en LF; no hubo renormalización de archivos existentes.

## M-BE-046 — Caché HTTP condicional en propiedades y universidades

- **ID:** M-BE-046
- **Decisión:** NV-07 y NV-08 pasan a 1.1.0-u2 con el requisito R08: los GET públicos de listado y detalle devuelven `ETag` débil por contenido y `Cache-Control: public, max-age=60`, responden 304 a un `If-None-Match` coincidente y mantienen `no-store` sin `ETag` en errores. Tasks nuevas: NV-07 T11–T12 y NV-08 T12–T13.
- **Estado:** APROBADO (documental). Ejecución: PENDIENTE de la autorización humana «EJECUTA».
- **Fecha:** 2026-11-05.
- **Aprobador:** Victor Manuel Jose Jose.
- **Justificación:** cubrir el requisito académico 9 (caché en frontend): el móvil revalida con `If-None-Match` y evita descargar de nuevo datos públicos sin cambios.
- **Impacto:** no cambia el contrato JSON ni aplica a respuestas autenticadas. El valor `max-age=60` es propuesto y configurable entre 0 y 300 s.

## M-BE-047 — Observabilidad persistente a costo $0

- **ID:** M-BE-047
- **Decisión:** NV-03 pasa a 1.2.0-u2 con el requisito R15: Log Analytics (`PerGB2018`, `daily_quota_gb = 0.1`, retención de 30 días) como destino de logs del entorno de Container Apps (opción A); si el plan propone recrear el entorno o la app, se usa OpenTelemetry hacia Application Insights sobre el mismo workspace (opción B). Tasks nuevas: T24 y T25.
- **Estado:** APROBADO (documental). Ejecución: PENDIENTE de la autorización humana «EJECUTA» y, para el apply, de `OK PARA APPLY`.
- **Fecha:** 2026-11-05.
- **Aprobador:** Victor Manuel Jose Jose.
- **Justificación:** el requisito académico pide un servicio en la nube para logs de eventos y errores; M-BE-037 dejó los logs solo en streaming. La API de precios de Azure (`eastus2`, 2026-11-05) muestra la ingestión de 0–5 GB/mes a 0.00 USD; el tope diario limita el uso a ~3.1 GB/mes.
- **Impacto:** sustituye a M-BE-037 una vez ejecutado T24. Antes del apply debe verificarse en la documentación vigente que el tramo gratuito aplica a la cuenta y que 30 días de retención están incluidos; si no, BLOCKED. Al llegar al tope diario se pierden los logs restantes de ese día (NV-03-RK11).

## M-BE-048 — Errores de lecturas públicas con no-store y max-age configurable

- **ID:** M-BE-048
- **Decisión:** los errores de `/api/v1/properties` y `/api/v1/universities` envían `Cache-Control: no-store`; el `max-age` de las respuestas cacheables se configura con `Foundation:PublicCacheMaxAgeSeconds` (0–300, por defecto 60).
- **Estado:** APROBADO.
- **Fecha:** 2026-11-05.
- **Aprobador:** Victor Manuel Jose Jose.
- **Justificación:** al implementar M-BE-046 las pruebas mostraron que esos errores no enviaban `no-store`, contrario a NV-07-R08 y NV-08-R08; también se observó así en Azure el 2026-11-04.
- **Impacto:** ningún error de estos endpoints es cacheable por clientes o intermediarios. Configurar el `max-age` fuera de rango impide el arranque.

## M-BE-049 — NV-02 como CI y NV-09 como CD

- **ID:** M-BE-049
- **Decisión:** reemitir NV-02 como "CI y DevSecOps" versión `1.1.0-u2` (workflow `ci.yml` en cada pull request y push a `main` con build, pruebas, cobertura, Semgrep, SCA, SBOM, Gitleaks, Trivy, Dockle, Terraform, mutación programada y quality gate) y especificar la entrega continua en una spec nueva NV-09 (publicación, firma, despliegue manual con aprobación, smoke tests, DAST, fuzzing y performance). El roadmap funcional de M-BE-023 se recorre a partir de NV-10 cuando se reemita.
- **Estado:** APROBADO.
- **Fecha:** 2026-11-05.
- **Aprobador:** Victor Manuel Jose Jose («EJECUTA» de NV-02 1.1.0-u2).
- **Justificación:** en la revisión académica del 2026-11-05 el profesor observó que no hay CI/CD visible en los pull requests: los workflows existentes solo corren en `feature/u2-entrega` o de forma manual. Separar CI y CD sigue la estructura pedida: base → infraestructura → endpoints → CI → CD.
- **Impacto:** `u2-linux-validation.yml` y `u2-container-validation.yml` se retirarán al implementar `ci.yml`; `u2-ghcr-publish.yml` pasa a NV-09. La CI no usa secretos ni despliega.

## M-BE-050 — Ruleset de main no aplicado por plan y visibilidad

- **ID:** M-BE-050
- **Decisión:** registrar que el ruleset "Main Proteccion" de `main` no se aplica: la organización `thehouse-team` está en el plan Free y el repositorio es privado (respuesta de la API de GitHub del 2026-11-05: "Upgrade to GitHub Pro or make this repository public to enable this feature"). Recomendación: hacer público el repositorio después de que Gitleaks pase sobre todo el historial; alternativa: GitHub Pro/Team con beneficio educativo.
- **Estado:** APROBADO — repositorio hecho público por el equipo el 2026-11-05.
- **Fecha:** 2026-11-05.
- **Aprobador:** Victor Manuel Jose Jose.
- **Justificación:** sin aplicación del ruleset, los checks requeridos y la aprobación obligatoria no bloquean el merge. Un repositorio público además da minutos ilimitados de Actions y habilita gratis SARIF en code scanning y SonarCloud (COST-001).
- **Impacto:** antes de hacerlo público se buscó localmente en todo el historial patrones de secretos, sin hallazgos (Gitleaks lo confirmará en CI). Con el repositorio público, `main` todavía no tiene ruleset: las capturas del profesor eran la referencia a replicar. Se crea después del primer run de CI con los checks requeridos (NV-02 T14). **Actualización 2026-11-05:** ruleset `Main Proteccion` (ID 26657131) creado por Victor y activo, sin bypass, con 1 aprobación y los 7 checks de `CI` requeridos; verificado con la API (NV-02 `evidence.md` §9).

## M-BE-051 — Aprobación de NV-09 (CD) y sus decisiones

- **ID:** M-BE-051
- **Decisión:** aprobar NV-09 1.0.0-u2 y autorizar T01–T14 con las decisiones de su §7: el CD es dueño de la imagen (`ignore_changes` sobre `template[0].container[0].image`); identidad administrada `id-thehouse-u2-deploy` con credencial federada solo para el Environment `production`; rol de mínimo privilegio con alcance al recurso; Environment `production` con Victor e Isai como revisores, sin autoaprobación y solo desde `main`; firma Cosign keyless; smoke en producción sin escrituras persistentes; DAST activo solo en el entorno efímero y pasivo en producción; seed en producción como operación humana; `VERSIONING.md` actualizado por pull request.
- **Estado:** APROBADO.
- **Fecha:** 2026-11-05.
- **Aprobador:** Victor Manuel Jose Jose («EJECUTA NV-09 1.0.0-u2, tasks T01–T14»).
- **Justificación:** observación del profesor (sin CD) y despliegue manual desde la computadora del responsable; se busca una entrega trazable, firmada y aprobada, a costo $0 y sin secretos de larga duración.
- **Impacto:** `terraform apply` de T01/T02 sigue requiriendo «OK PARA APPLY». T15–T19 (RESTler, performance, primer despliegue, seed y cierre) no están autorizadas. NBomber queda PENDIENTE DE VERIFICAR por licencia.

## M-BE-052 — Rol personalizado para el CD en lugar del rol integrado

- **ID:** M-BE-052
- **Decisión:** usar el rol personalizado `TheHouse CD Deployer (rg-thehouse-u2)` (lectura y escritura de la Container App, lectura de revisiones y réplicas, `managedEnvironments/join/action` y lectura de operaciones) asignado a `ca-thehouse-u2` y a `cae-thehouse-u2`, en lugar del rol integrado `Container Apps Contributor`.
- **Estado:** APROBADO (aplicación de la §7 de NV-09: "rol integrado si cubre la actualización, o personalizado").
- **Fecha:** 2026-11-05.
- **Aprobador:** Victor Manuel Jose Jose (vía M-BE-051).
- **Justificación:** el rol integrado incluye `Microsoft.App/containerApps/*/delete` y `*/action`, que abarca `listSecrets`: la identidad del CD podría borrar la app o leer las cadenas de conexión y la llave JWT.
- **Impacto:** si `az containerapp update` requiere una acción adicional, el primer despliegue fallará sin cambiar la app y la acción se agregará con registro, nunca `listSecrets` ni `delete` sin una decisión nueva.

## M-BE-053 — MongoDB 7.0 en el entorno efímero del CD

- **ID:** M-BE-053
- **Decisión:** usar `mongo:7.0.45` como servicio del entorno efímero de NV-09 (smoke completo y ZAP).
- **Estado:** APROBADO (ajuste técnico dentro de T09).
- **Fecha:** 2026-11-05.
- **Aprobador:** Victor Manuel Jose Jose (vía M-BE-051).
- **Justificación:** MongoDB 8.0+ no arranca en los runners de GitHub con kernel Linux ≥ 6.19 (tcmalloc/rseq; SERVER-121912 cerrado, SERVER-125742 abierto). Verificado en el run 42170097726.
- **Impacto:** producción sigue en Atlas 8.0. Las consultas de la API son compatibles con 7.0; se vuelve a 8.x cuando MongoDB publique la corrección.

## M-BE-054 — Roadmap funcional reemitido como specs NV-10 a NV-25

- **ID:** M-BE-054
- **Decisión:** sustituir la tabla de M-BE-023 (cuyo NV-09 pasó a ser la CD, M-BE-049) por 16 specs funcionales en borrador que cubren todos los RF de `Requerimientos_TheHouse_v2`: NV-10 Sesión y cuenta, NV-11 Perfil y preferencias, NV-12 Arrendador, edificios y cuartos, NV-13 Fotografías y documentos, NV-14 Búsqueda y mapa, NV-15 Favoritos y comparación, NV-16 Contacto, solicitudes y chat, NV-17 Visitas, NV-18 Cierre de trato con QR y renta, NV-19 Reseñas, NV-20 Notificaciones, NV-21 Verificación y moderación, NV-22 Compañeros de vivienda, NV-23 Smart Match ML, NV-24 Smart Match IA generativa y NV-25 Métricas. El índice `specs/README.md` muestra el mapa y la cobertura RF → spec.
- **Estado:** PROPUESTO — cada spec está en `1.0.0-borrador` y requiere aprobación documental y «EJECUTA» propios.
- **Fecha:** 2026-11-06.
- **Aprobador:** pendiente (Victor Manuel Jose Jose).
- **Justificación:** observación del profesor del 2026-11-05 ("faltan specs para todo el proyecto, no solo los 7 endpoints").
- **Impacto:** RF-67, RF-69 y RF-74 son solo del cliente móvil; RF-70 (SMS) queda BLOCKED por COST-001. Decisiones abiertas que bloquean tasks: proveedor de correo (NV-10), almacenamiento y cifrado de archivos (NV-13), migración de NV-07 y detalle con sesión (NV-12/NV-14), asignación de roles (NV-21), enfoque de modelo (NV-23) y proveedor de IA generativa (NV-24).

## M-BE-055 — Auditoría SDD de las specs NV-01 a NV-09

- **ID:** M-BE-055
- **Decisión:** corregir solo documentación: estados de spec/plan alineados con `task.md`, conteos de tasks completadas, referencias obsoletas a NV-02 bloqueada, trazabilidad bidireccional (NV-03, NV-07, NV-08) y requerimientos de origen RF/RNF en cada spec. Las `evidence.md` no se modifican porque son registros fechados.
- **Estado:** PROPUESTO — correcciones aplicadas en el PR #8, pendientes de revisión de Victor.
- **Fecha:** 2026-11-06.
- **Aprobador:** pendiente (Victor Manuel Jose Jose).
- **Justificación:** las inconsistencias de estado y trazabilidad contradicen la regla de un solo estado por spec y dificultan la revisión del profesor.
- **Impacto:** sin cambios de código ni de infraestructura. Hallazgos y correcciones en `specs/README.md` §5. Queda registrada la contradicción RF-24 (detalle con sesión) frente a NV-07 (detalle público) como decisión PENDIENTE en NV-14.

## M-BE-056 — Revisión de specs contra constitution y AGENTS; documentos superiores desactualizados

- **ID:** M-BE-056
- **Decisión:** ajustar NV-10 a NV-25 a la constitución (módulos con datos propios y sin ciclos, adaptadores detrás de puertos, COST-001 §17, proveedores §30, refresh tokens §20, ejecución única entre réplicas) y reportar, sin modificarlos, los puntos desactualizados de `constitution.md` y `AGENTS.md` (`specs/README.md` §6.2: fase inicial solo documental, proveedor cloud "no seleccionado", Git Flow con `develop`, prohibición de commit/push).
- **Estado:** APROBADO — sus hallazgos H1 a H6 quedan atendidos por M-BE-057 (2026-11-06).
- **Fecha:** 2026-11-06.
- **Aprobador:** Victor Manuel Jose Jose.
- **Justificación:** solicitud de Victor de verificar que lo agregado coincida con `constitution.md` y `AGENTS.md`; la constitución solo cambia con revisión humana explícita (§35).
- **Impacto:** las specs nuevas quedan coherentes con las normas vigentes; la reemisión de la constitución 1.1.0 y de AGENTS requiere una decisión aparte. Smart Match e IA generativa se mantienen como módulos del monolito mientras no se reforme §6.

## M-BE-057 — Reemisión de constitution 1.1.0 y AGENTS 1.1.0

- **ID:** M-BE-057
- **Decisión:** reemitir `constitution.md` y `AGENTS.md` en la versión 1.1.0 para reflejar el estado real del proyecto, sin relajar ninguna regla de fondo: estado técnico vigente (NV-01 a NV-09), Azure como proveedor seleccionado (M-BE-028) y excepción formal para servicios gestionados de terceros con decisión M-BE (precedentes M-BE-034 y M-BE-035), CI/CD vigente (NV-02, NV-09), protocolo de autorizaciones («EJECUTA», «OK PARA APPLY», aprobación en `production`, seed en Production, cambios en cuentas externas), flujo de Git con ramas cortas y pull request hacia `main`, módulos con propiedad de datos y sin ciclos, `specs/README.md` como índice obligatorio y reglas de uso eficiente de recursos. Se ajusta `sdd-guardian` a estas reglas.
- **Estado:** APROBADO — Victor Manuel Jose Jose, 2026-11-06 («Apruebo 1.1.0»).
- **Fecha:** 2026-11-06.
- **Aprobador:** Victor Manuel Jose Jose.
- **Justificación:** hallazgos H1 a H6 de `specs/README.md` §6.2 (M-BE-056); constitution §35 exige revisión humana explícita, registro de decisión y análisis de impacto.
- **Impacto:** sin cambios de código ni de infraestructura. Al aprobarse, M-BE-011 (proveedor pendiente) queda sustituida por M-BE-028 y constitution §30; la convención Git Flow con `develop` se reemplaza por la práctica con ruleset; los agentes pueden hacer commit y push solo a petición humana y nunca directo a `main`. COST-001, SDD-001/002, seguridad y rutas protegidas se mantienen.

## M-BE-058 — NV-10 1.1.0: alcance reducido a refresh token y /users/me

- **ID:** M-BE-058
- **Decisión:** reemitir NV-10 como `1.1.0` con solo `POST /auth/refresh` (rotación, detección de reuso y revocación de la sesión), `refreshToken` aditivo en el login, `sid` aditivo en el access token, revocación de la sesión en el logout y `GET /users/me` con `id`, `email` y `createdAt`. Register (201), login (200) y logout (204) no cambian de forma incompatible. Recuperación de contraseña, verificación de correo, insignia, eliminación de cuenta y nuevos datos de registro pasan a una versión posterior.
- **Estado:** APROBADO — aprobación documental y «EJECUTA» de Victor, 2026-11-06 (T01–T11).
- **Fecha:** 2026-11-06.
- **Aprobador:** Victor Manuel Jose Jose.
- **Justificación:** solicitud del responsable de Mobile tras revisar el backend; el borrador 1.0.0 rompía el registro (`acceptedTermsVersion` obligatorio), prometía campos inexistentes en `/users/me` y dependía de un proveedor de correo sin opción $0. Mobile confirmó compatibilidad: `ignoreUnknownKeys = true`, `refreshToken` opcional y almacenamiento cifrado con Android Keystore.
- **Impacto:** al desplegarse, Mobile conectará la renovación y `/users/me` tras pruebas HTTP reales en Azure. Decisiones propuestas: 30 días por refresh token y 90 por sesión; sin periodo de gracia ante refresh simultáneos (la app serializa las renovaciones).
- **Actualización 2026-11-06 (M-BE-058):** NV-10 1.1.0 completada: PR #10 mezclado, desplegada por el CD (run `42192269362`, revisión `c55feed2-7-1`) y verificada en Azure 13/13. Mobile puede conectar refresh y `/users/me`.

## M-BE-059 — Paquete P1/P2 previo a la evaluación: seed regional, rollback, réplicas y endurecimiento

- **ID:** M-BE-059
- **Decisión:** preparar, para aprobación, NV-08 1.2.0-u2 (catálogo regional de diez universidades de Tula–Tepeji–Jilotepec y comando de seed sin el atajo `ASPNETCORE_ENVIRONMENT=Staging`), NV-07 1.2.0-u2 (doce propiedades regionales), NV-01 1.2.0-u2 (`X-Content-Type-Options: nosniff`, hallazgo H-01) y NV-09 1.1.0-u2 (sin despliegue en cambios solo de documentación); ejecutar NV-09 T13 (rollback controlado) y T18 (seed en producción) y NV-03 T08, T18 y T19 (ventana de dos réplicas con smoke completo). La rotación de credenciales queda diferida por decisión de Victor.
- **Estado:** APROBADO — Victor, 2026-11-07 («okey si esta bien una vez que quedo esto me dices»): aprobación documental, «EJECUTA» y seed en producción; la ventana de réplicas sigue requiriendo «OK PARA APPLY».
- **Fecha:** 2026-11-07.
- **Aprobador:** Victor Manuel Jose Jose.
- **Justificación:** prioridades acordadas para la evaluación del 3 y 4 de diciembre: catálogo útil para la demostración, CD con rollback probado, demostración de dos instancias (constitution §15) y cierre de hallazgos de seguridad.
- **Impacto:** NV-03 T25 se verificó el 2026-11-07 (logs de consola en Log Analytics, sin datos sensibles, costo del mes $0.00). La rotación de credenciales expuestas sigue pendiente como riesgo aceptado temporalmente.
- **Actualización 2026-11-07 (M-BE-059):** ejecutado. Catálogo regional desplegado y cargado en producción (10 universidades, 12 propiedades); `nosniff` en producción (ZAP 10021 PASS); rollback controlado probado (run `42349310343`); NV-03 T25 cerrada. Por decisión de Victor (opción B), la ventana de dos réplicas (NV-03 T08, T18 y T19) se ejecuta en la evaluación del 3 y 4 de diciembre. NV-09 T20 se cierra con el primer merge de solo documentación.

## M-BE-060 — P3 guiada por Mobile: favoritos y visitas v1 sobre `properties`, contrato para Mobile

- **ID:** M-BE-060
- **Decisión:** reordenar P3 según lo que Mobile ya tiene listo: NV-15 1.1.0 (favoritos sobre `propertyId` de NV-07) y NV-17 1.1.0 (visitas v1: solicitud, consulta y cancelación del estudiante, con `Idempotency-Key`, reglas de horario en `America/Mexico_City` y conflictos) primero; después NV-11, el bloque de arrendadores (NV-12, NV-13, NV-21) y el chat (NV-16), que requiere arrendadores. Toda spec con endpoints para la app incluye la sección "Contrato para Mobile" y se entrega con URL desplegada y pruebas.
- **Estado:** APROBADO — Victor, 2026-11-07: aprobación de NV-15 1.1.0 y NV-17 1.1.0 y «EJECUTA» de sus tasks.
- **Fecha:** 2026-11-07.
- **Aprobador:** Victor Manuel Jose Jose.
- **Justificación:** pedido del responsable de Mobile del 2026-11-07 (favoritos, visitas y chat con contratos reales, compatibilidad con lo existente y convenciones uniformes). Las propiedades actuales no tienen arrendador: la confirmación de visitas y el chat no pueden existir antes de NV-12.
- **Impacto:** Mobile usaba otra numeración (favoritos "NV-09", visitas "NV-10"); la equivalencia es favoritos = NV-15, visitas = NV-17, chat = NV-16. Los favoritos y visitas v1 se migrarán a cuartos cuando NV-12/NV-14 los publiquen.

## M-BE-061 — Ajustes de implementación de NV-17 (y NV-15) aprobados

- **ID:** M-BE-061
- **Decisión:** aceptar los ajustes A1–A4 de `specs/nv-17-visits/evidence.md` §4: (A1) la unicidad de visitas `requested` por usuario y propiedad se garantiza con el lock por usuario en Redis y la verificación de visitas activas, no con un índice único parcial; (A2) las fechas UTC se devuelven como `+00:00`, igual que el resto de la API; (A3) los Problem Details de 409 y 422 de favoritos y visitas agregan `code` estable; (A4) las pruebas de seguridad que necesitan el host HTTP viven en `TheHouse.IntegrationTests`.
- **Estado:** APROBADO — Victor, 2026-11-07 («Apruebo A1–A4»).
- **Fecha:** 2026-11-07.
- **Aprobador:** Victor Manuel Jose Jose.
- **Justificación:** el índice parcial bloquearía para siempre una propiedad si una visita pasada queda en `requested`; el formato `+00:00` y el campo `code` mantienen la API uniforme y dan a Mobile errores distinguibles; A4 sigue el precedente de NV-07 y NV-08.
- **Impacto:** `specs/nv-17-visits/spec.md` (§6, §8, §9, §11, riesgos) y `specs/nv-15-favorites-compare/spec.md` §11 quedan alineadas; las evidencias de NV-15 y NV-17 pasan a PASS sin advertencias de ajustes. A3 es aditivo y aplicará a las specs futuras con errores de negocio.

## M-BE-062 — Proyectos separados del backend: TheHouse-ML y TheHouse-GenAI (constitution 1.2.0)

- **ID:** M-BE-062
- **Decisión:** reconocer en la constitution (§6.1) dos tipos de proyecto separado, sin separar ningún módulo del monolito:
  - **Satélite de artefacto — `TheHouse-ML`:** no se despliega; entrega un modelo ONNX versionado con SHA-256, esquema y casos dorados; el backend lo carga en proceso detrás de `ICompatibilityModel` (NV-23).
  - **Servicio auxiliar — `TheHouse-GenAI`** (repositorio de Isai Axel Paniagua Francisco): se despliega aparte; solo lo llama el backend con credencial de servicio; recibe el puntaje y los hechos ya calculados y los explica, sin modificarlos; timeout, reintentos acotados, circuit breaker y **degradación segura** a una explicación determinista; mínimo de datos; COST-001 completo para su hosting y su proveedor de IA.
  - Ajustes: §15 (dos instancias aplica al backend; un servicio auxiliar puede tener una), §17 (evidencia de $0 y cuota que falla sin cobrar para servicios auxiliares e IA) y §30 (hosting en un proveedor permitido; el proveedor de IA requiere su propia decisión M-BE).
- **Estado:** APROBADO — Victor Manuel Jose Jose, 2026-11-10 («Apruebo 1.2.0»). Constitution 1.2.0 vigente. Pedidos de origen: Victor, 2026-11-07 (Smart Match como proyecto separado) y 2026-11-09 («si tienen que ser a fuerzas proyectos por separados», sobre ML e IA generativa).
- **Fecha:** 2026-11-07; ampliada el 2026-11-10 para incluir `TheHouse-GenAI`.
- **Justificación:** el profesor pide proyectos separados para ML e IA generativa. El satélite de artefacto no agrega servicios en producción. El servicio auxiliar sí se despliega, pero como su caída no rompe ninguna función y no posee datos, no convierte al backend en microservicios (M-BE-004, M-BE-022) ni relaja COST-001.
- **Impacto al aprobarse:** NV-23 debe pasar de "ML.NET entrenado aparte" a "carga ONNX de `TheHouse-ML` con `Microsoft.ML.OnnxRuntime`"; NV-24 debe pasar a "consume `TheHouse-GenAI` por un puerto con degradación segura"; el proveedor de IA y el hosting de GenAI requieren decisiones M-BE propias antes de producción. NV-11 1.1.0 define el esquema de preferencias que usa el modelo.

## M-BE-063 — NV-11 1.1.0 aprobada: perfil, universidad y preferencias

- **ID:** M-BE-063
- **Decisión:** aprobar NV-11 1.1.0 con sus decisiones: `code` como siglas; `location` y `searchKey` aditivos en `universities`; coordenadas de campus de OpenStreetMap verificadas y cargadas con seed autorizado; búsqueda por texto parcial sin acentos sobre `searchKey`; catálogos cerrados de preferencias de la §6; `quickSetupCompleted` y `version` calculados por el servidor; solo MXN; eventos de dominio fuera de v1.
- **Estado:** APROBADO — Victor, 2026-11-07 («Apruebo y EJECUTA», T01–T11). El responsable de Mobile validó antes el contrato §6.1.
- **Fecha:** 2026-11-07.
- **Aprobador:** Victor Manuel Jose Jose.
- **Justificación:** sin preferencias, búsqueda (NV-14) y Smart Match (NV-23 y `TheHouse-ML`) no tienen con qué calcular.
- **Impacto:** el seed de coordenadas en Production requiere autorización aparte (M-BE-043).

## M-BE-064 — NV-12 1.1.0 aprobada: arrendador, edificios y cuartos

- **ID:** M-BE-064
- **Decisión:** aprobar NV-12 1.1.0 con sus decisiones: acciones como sub-recursos; rol de arrendador por existencia del perfil (sin claim nuevo); concurrencia optimista con `version`; publicación de v1 hasta `in_review` (documentos con NV-13, aprobación con NV-21); sin migrar `properties`, favoritos ni visitas (NV-14); servicios con el catálogo de NV-11 y catálogos cerrados de la §6; límites de 20 edificios, 200 cuartos, 30 pisos y 30 cuartos por piso; versión de términos configurable; eventos de dominio fuera de v1.
- **Estado:** APROBADO — Victor, 2026-11-07 («Apruebo y EJECUTA», T01–T13). El responsable de Mobile validó antes el contrato §6.1.
- **Fecha:** 2026-11-07.
- **Aprobador:** Victor Manuel Jose Jose.
- **Justificación:** sin arrendadores ni cuartos con dueño no pueden existir la confirmación de visitas, el chat ni la búsqueda real.
- **Impacto:** los cuartos no serán públicos hasta NV-13, NV-21 y NV-14; la app sigue usando las propiedades de NV-07 mientras tanto.

## M-BE-065 — NV-21 1.1.0 aprobada: verificación, reportes y moderación

- **ID:** M-BE-065
- **Decisión:** aprobar NV-21 1.1.0 con sus decisiones: roles `reviewer` y `admin` en `staff_roles`, consultados en cada solicitud y asignados solo por `--grant-role`/`--revoke-role` auditado; acciones como sub-recursos; rechazo terminal (`rejected`); suspensión de cuentas que bloquea login y refresh y revoca refresh tokens (el access token vigente expira en 15 minutos); reportes de edificio, cuarto y cuenta; documentos con NV-13; retención de reportes de 1 año; eventos de dominio fuera de v1.
- **Estado:** APROBADO — Victor, 2026-11-07 («Apruebo y EJECUTA», T01–T14). El responsable de Mobile validó antes el contrato §6.1.
- **Fecha:** 2026-11-07.
- **Aprobador:** Victor Manuel Jose Jose.
- **Justificación:** sin revisión, ningún edificio de NV-12 llega a `verified` ni sus cuartos a `available`; la app necesita reportes y moderación.
- **Impacto:** asignar roles en Production requiere autorización aparte; el primer uso será resolver el edificio de prueba de NV-12. Login y refresh agregan 403 `account_suspended`.

## M-BE-066 — NV-14 1.1.0 aprobada: búsqueda, filtros y mapa

- **ID:** M-BE-066
- **Decisión:** aprobar NV-14 1.1.0 con sus decisiones: catálogo público solo con cuartos `available` de edificios `verified`; consulta en dos pasos sin modelo de lectura en v1; ubicación aproximada por celda de 0.003° con distancias calculadas desde la celda; detalle con sesión (RF-24) y `/properties` sin cambios; migración de favoritos y visitas en NV-15/NV-17 1.2.0; seed de demostración con las 12 propiedades como cuartos `demo`; seed de colonias desde OpenStreetMap; filtros de la §6; fotos con NV-13 y eventos con NV-25.
- **Estado:** APROBADO — Victor, 2026-11-07 («Apruebo y EJECUTA», T01–T13). El responsable de Mobile validó antes el contrato §6.1.
- **Fecha:** 2026-11-07.
- **Aprobador:** Victor Manuel Jose Jose.
- **Justificación:** con NV-12 y NV-21 ya hay cuartos aprobados, pero ningún endpoint público los muestra.
- **Impacto:** los seeds de colonias y de demostración en Production requieren autorización aparte (M-BE-043); la migración de favoritos y visitas queda como siguiente paso.

## M-BE-067 — NV-15 y NV-17 1.2.0 aprobadas: favoritos y visitas sobre cuartos

- **ID:** M-BE-067
- **Decisión:** favoritos y visitas apuntan a `roomId` (cuartos publicados de NV-14). Transición hasta 1.3.0: los ids de las 12 propiedades de NV-07 se aceptan y se traducen a su cuarto con el mapeo del seed de demostración, y las respuestas incluyen `propertyId`/`propertyIds`/`property`; favoritos de cuartos no publicados se ocultan sin borrarse; visitas de cuartos no publicados se siguen viendo y cancelando; `/properties` agrega encabezados de obsolescencia; el comando `--migrate-to-rooms` convierte los datos existentes.
- **Estado:** APROBADO — Victor, 2026-11-07 («Apruebo y EJECUTA», T01–T10 de cada spec). El responsable de Mobile validó antes los contratos §6.1.
- **Fecha:** 2026-11-07.
- **Aprobador:** Victor Manuel Jose Jose.
- **Justificación:** con NV-14 los cuartos publicados son el catálogo real; las visitas necesitan un cuarto con dueño para que el arrendador las confirme más adelante.
- **Impacto:** la migración en Production requiere autorización aparte; 1.3.0 retirará la transición cuando Mobile confirme.

## M-BE-068 — NV-16, NV-23 y NV-24 1.1.0 aprobadas: contacto y chat, Smart Match y explicaciones

- **ID:** M-BE-068
- **Decisión:** aprobar con sus decisiones de la §13:
  - **NV-16 1.1.0:** solicitudes de interés sobre cuartos publicados; la visita sigue en NV-17 y la solicitud muestra la activa; catálogo de 7 preguntas rápidas; chat por consulta incremental (cursor, `ETag`, `pollAfterSeconds: 10`); límites de 10 solicitudes nuevas al día, 10 activas y 30 mensajes por minuto; nombres visibles sin teléfono, correo ni apellidos.
  - **NV-23 1.1.0:** modelo base por reglas en C# (`baseline-1.0.0`, pesos 30/25/20/10/10/5) y carga del ONNX de `TheHouse-ML` con verificación y respaldo; mascotas neutral; convivencia como el filtro de NV-14; artefacto incluido en el build.
  - **NV-24 1.1.0:** ventajas y desventajas deterministas, resumen por plantilla y cliente de `TheHouse-GenAI` (`explain-match` v1) desactivado por defecto.
- **Estado:** APROBADO — Victor, 2026-11-10 («Apruebo y EJECUTA NV-16, NV-23 y NV-24»). El responsable de Mobile validó antes los contratos §6.1.
- **Fecha:** 2026-11-10.
- **Aprobador:** Victor Manuel Jose Jose.
- **Siguen PENDIENTE:** hosting y proveedor de IA de `TheHouse-GenAI` (NV-24 §13); confirmación de visita y dirección exacta (NV-17 1.3.0).
- **Impacto:** se ejecutan en orden NV-16 → NV-23 → NV-24, cada una con su PR. La T06 y la T07 de NV-23 esperan ML-04 y ML-06 de `TheHouse-ML` y una autorización que nombre `Microsoft.ML.OnnxRuntime`; sin ellas el resto se completa con el modelo base.

## M-BE-069 — NV-17 1.3.0 aprobada: confirmar, reprogramar y cancelar visitas

- **ID:** M-BE-069
- **Decisión:** aprobar NV-17 1.3.0 con sus decisiones: calendario del arrendador por los cuartos que le pertenecen (máximo 62 días); confirmar, reprogramar (queda confirmada con `previousScheduledAt`) y cancelar con motivo; el estudiante cancela también visitas confirmadas; estados `requested`, `confirmed` y `cancelled` con `cancellation.by`; dirección exacta y ubicación solo al estudiante y solo con la visita `confirmed` (RNF-02); varias visitas al mismo cuarto a la misma hora permitidas.
- **Cambio a M-BE-067:** la retirada de la transición `propertyId` ya no ocurre en 1.3.0; queda para una versión posterior, cuando Mobile confirme.
- **Estado:** APROBADO — Victor, 2026-11-11 («apruebo y ejecuta», T01–T11). El responsable de Mobile validó antes el contrato §6.1.
- **Fecha:** 2026-11-11.
- **Aprobador:** Victor Manuel Jose Jose.
- **Impacto:** NV-16 muestra también visitas confirmadas en la solicitud; sin migración ni comandos en Production.

## M-BE-070 — NV-18 1.1.0 aprobada: cierre de trato con QR, Mi renta y fin de renta

- **ID:** M-BE-070
- **Decisión:** aprobar NV-18 1.1.0 con sus decisiones: el convenio nace de una solicitud `accepted` de NV-16 (`requestId`); el código de cierre (QR opaco y código de respaldo de 8 caracteres, 10 minutos, un solo uso, solo hash) vive dentro del convenio y se entrega al crearlo; aceptar es un cambio condicional del convenio más el cambio del cuarto a `rented` con `version`, compensación y candado de Redis por cuarto, sin transacción multi-documento; Mi renta da el contacto solo por el chat de NV-16 (sin teléfono ni correo); al rentarse, las demás solicitudes del cuarto se rechazan con `not_available` y las visitas activas de otros estudiantes se cancelan; sin bus de eventos hasta NV-20; la renta solo la termina el arrendador.
- **Estado:** APROBADO — Victor, 2026-11-12 («Apruebo y EJECUTA», T01–T11). El responsable de Mobile validó antes el contrato §6.1.
- **Fecha:** 2026-11-12.
- **Aprobador:** Victor Manuel Jose Jose.
- **Impacto:** colección nueva `agreements` (módulo Rentals); los cuartos usan el estado `rented` ya existente; sin migración ni comandos en Production.

## M-BE-071 — NV-20 1.1.0 aprobada: bandeja de notificaciones

- **ID:** M-BE-071
- **Decisión:** aprobar NV-20 1.1.0 con sus decisiones: solo bandeja en la app (RF-75), sin push, correo ni SMS hasta una decisión M-BE con proveedor; los casos de uso de NV-16, NV-17, NV-18 y NV-21 llaman al puerto `INotificationSink` después de guardar y, si la notificación falla, la acción principal no se deshace (sin outbox ni bus de eventos todavía); catálogo cerrado de 16 tipos en las categorías `requests`, `visits` y `system`; mensajes agrupados por conversación con `count` y sin texto del chat; contador con `ETag` débil, `private, no-cache` y 304; retención de 90 días con TTL; el aviso de baja de precio de favoritos queda para una versión posterior.
- **Estado:** APROBADO — Victor, 2026-11-12 («Apruebo y EJECUTA», T01–T11). El responsable de Mobile validó antes el contrato §6.1.
- **Fecha:** 2026-11-12.
- **Aprobador:** Victor Manuel Jose Jose.
- **Impacto:** colección nueva `notifications` (módulo Notifications); los servicios de Messaging, Visits, Rentals y Moderation reciben el puerto; sin migración ni comandos en Production.

## M-BE-072 — NV-19 1.1.0 aprobada: reseñas y calificaciones

- **ID:** M-BE-072
- **Decisión:** aprobar NV-19 1.1.0 con sus decisiones: «visitó» es una visita `confirmed` de NV-17 cuyo horario ya pasó (NV-17 no emite `completed`) y «rentó» es un convenio `active` o `ended` de NV-18; los 9 criterios del prototipo (4 del arrendador y 5 de la propiedad) de 1 a 5, obligatorios al crear, y comentario opcional ≤ 1000; una reseña por autor y cuarto, editable 30 días; promedios calculados al leer desde las reseñas publicadas, sin `rating_summaries` ni eventos; las reseñas requieren sesión (RF-24); moderación en NV-21 (objetivo de reporte `review` y ocultar o mostrar por un `admin` con motivo y bitácora); NV-14 y NV-20 sin cambios en esta versión.
- **Estado:** APROBADO — Victor, 2026-11-13 («Apruebo y EJECUTA», T01–T10). El responsable de Mobile validó antes el contrato §6.1.
- **Fecha:** 2026-11-13.
- **Aprobador:** Victor Manuel Jose Jose.
- **Impacto:** colección nueva `reviews` (módulo Reviews); NV-21 agrega el objetivo de reporte `review` y dos rutas de admin; sin migración ni comandos en Production.

## M-BE-073 — NV-13 1.1.0 aprobada: fotografías y documentos

- **ID:** M-BE-073
- **Decisión:** aprobar NV-13 1.1.0 con sus decisiones: archivos en MongoDB GridFS dentro de Atlas M0 ($0) con cuota de 60 MB por arrendador; re-codificación de fotos con SixLabors.ImageSharp 3.x (paquete nuevo, versión fijada, licencia válida para este proyecto académico) a WebP de 1600 px y miniatura de 400 px sin metadatos; documentos cifrados con AES-256-GCM y llave de datos por documento envuelta por una llave maestra en un secreto de Container Apps (M-BE-038), que Victor crea con autorización aparte; la publicación de NV-12 exige foto del edificio, INE y comprobante; fotos por endpoint propio (públicas e inmutables con edificio verificado, privadas para dueño y revisor); fotos ≤ 5 MB y documentos ≤ 10 MB; documentos retenidos 90 días después de la decisión de revisión.
- **Estado:** APROBADO — Victor, 2026-11-17 («Apruebo y EJECUTA», T01–T10). El responsable de Mobile validó antes el contrato §6.1.
- **Fecha:** 2026-11-17.
- **Aprobador:** Victor Manuel Jose Jose.
- **Cambio (2026-11-17):** SixLabors.ImageSharp 3.2.0 exige una llave de licencia de Six Labors para compilar en Release, así que, con aprobación de Victor («Sí, usa SkiaSharp»), las fotos se procesan con **SkiaSharp 4.154.0** y `SkiaSharp.NativeAssets.Linux.NoDependencies` 4.154.0 (MIT, sin vulnerabilidades publicadas, publicados el 2026-10-28), la alternativa ya prevista en la spec. ImageSharp 2.1.x se descartó por 5 vulnerabilidades publicadas.
- **Impacto:** colecciones nuevas (`media_items`, `verification_documents` y los buckets GridFS) del módulo Media; NV-12, NV-14 y NV-21 agregan campos y pasos sin quitar ninguno; paquete NuGet nuevo; un secreto nuevo en Container Apps antes del despliegue.

## M-BE-074 — NV-22 1.1.0 aprobada: búsqueda de compañero de vivienda

- **ID:** M-BE-074
- **Decisión:** aprobar NV-22 1.1.0 con sus decisiones: perfil de compañero voluntario por usuario (presupuesto, zona, mes de llegada, duración, si tiene lugar y 6 hábitos) en lugar de publicaciones; reciprocidad (para ver a otros hay que tener el perfil propio visible) y solo la misma universidad de NV-11; orden por coincidencias de hábitos y traslape de presupuesto con una regla simple, sin porcentaje (el porcentaje queda para NV-23); contacto por una conversación de NV-16 de tipo `roommate` sin cuarto, una por pareja (cambio aditivo `kind` en NV-16); vencimiento de 60 días desde la última actualización; solo primer nombre y universidad.
- **Estado:** APROBADO — Victor, 2026-11-17 («Apruebo y EJECUTA», T01–T10). El responsable de Mobile validó antes el contrato §6.1.
- **Fecha:** 2026-11-17.
- **Aprobador:** Victor Manuel Jose Jose.
- **Impacto:** colección nueva `roommate_profiles` (módulo Roommates); `conversations` de NV-16 agrega `kind` y `pairKey` sin migración; sin paquetes, secretos ni comandos en Production.

## M-BE-075 — NV-25 1.1.0 aprobada: estadísticas del arrendador

- **ID:** M-BE-075
- **Decisión:** aprobar NV-25 1.1.0 con sus decisiones: solo estadísticas del arrendador (RF-86), las métricas de Smart Match (RF-66) pasan a NV-23/NV-24; cálculo al pedirlo sobre las colecciones existentes (favoritos, visitas, solicitudes, convenios, reseñas y fotos), sin tarea diaria ni agregados guardados; vistas solo del detalle público del cuarto y del edificio, una por persona y día, con `actorHash` de sal diaria aleatoria en Redis (sin secreto nuevo) y sin contar al dueño ni al staff; retención de 400 días en `room_views`; 6 sugerencias por reglas fijas (menos de 2 fotos, precio 20 % arriba de la mediana cercana a la misma universidad con al menos 5 cuartos, datos faltantes, 30 vistas sin solicitudes en 30 días, solicitudes sin responder más de 48 h, visitas sin confirmar más de 24 h).
- **Estado:** APROBADO — Victor, 2026-11-17 («Apruebo y EJECUTA», T01–T09). El responsable de Mobile validó antes el contrato §6.1.
- **Fecha:** 2026-11-17.
- **Aprobador:** Victor Manuel Jose Jose.
- **Impacto:** colección nueva `room_views` (módulo Analytics) con TTL; una llave diaria en Redis; el detalle público registra la vista sin cambiar su respuesta; sin paquetes, secretos, migraciones ni comandos en Production.

## M-BE-076 — NV-09 T17 y T19 ejecutadas: registro de despliegues y cierre de evidencia

- **ID:** M-BE-076
- **Decisión:** ejecutar NV-09 T17 (primer despliegue real y registro) y T19 (evidencia, costo y revisión final). T17 se acepta con el run `42180858665` (primer despliegue de `main` por el pipeline con aprobación en `production` y `deployment-record.json`) y con `VERSIONING.md` §11 completado por pull request con los 14 despliegues posteriores a la última fila. T19 cierra la evidencia del CD con resultado PASS WITH WARNINGS. T15 (RESTler) y T16 (NBomber o k6) siguen abiertas y requieren su propia autorización. Smart Match (NV-23/NV-24) y la ventana de dos réplicas (NV-03) quedan en pausa por decisión de Victor.
- **Estado:** APROBADO — Victor, 2026-11-17 («EJECUTA T17 y T19»).
- **Fecha:** 2026-11-17.
- **Aprobador:** Victor Manuel Jose Jose.
- **Impacto:** solo documentación (`VERSIONING.md`, `specs/nv-09-cd/`, `specs/README.md` y esta memoria); sin cambios en Azure, Terraform, workflows, paquetes ni secretos. Costo del grupo `rg-thehouse-u2` en noviembre (1 al 17): 0.00 USD.

## M-BE-077 — NV-10 1.2.0 aprobada: eliminar cuenta, sesión siempre viva y aviso de privacidad

- **ID:** M-BE-077
- **Decisión:** aprobar NV-10 1.2.0 con sus decisiones: eliminación inmediata e irreversible, con vista previa, contraseña actual y la palabra `ELIMINAR`; una renta activa (como estudiante o arrendador) o un rol de staff la impiden; se borran los datos personales (cuenta, perfil, preferencias, favoritos, notificaciones, perfil de arrendador, documentos, fotos, perfil de compañero y vistas) y se cancelan visitas futuras, solicitudes abiertas y convenios pendientes; conversaciones, convenios terminados y reseñas se conservan con «Usuario eliminado»; edificios y cuartos se retiran; Identity publica el puerto `IAccountDeletionParticipant` y cada módulo lo implementa (sin ciclos); la sesión ya no tiene tope absoluto de 90 días y vence tras 30 días sin uso (requisito del curso); versiones legales y URLs en configuración con la aceptación registrada en `users`; el correo queda libre al eliminar.
- **Estado:** APROBADO — Victor, 2026-11-17 («apruebo y EJECUTA NV-10», T01–T09). El responsable de Mobile validó antes el contrato §6.1.
- **Fecha:** 2026-11-17.
- **Aprobador:** Victor Manuel Jose Jose.
- **Impacto:** colección nueva `deleted_accounts` y campo `legal` en `users` (módulo Identity); cada módulo agrega su participante de eliminación; configuración `Legal__*` sin secretos; sin paquetes, secretos, migraciones ni comandos en Production. NV-20 1.2.0 y NV-21 1.2.0 siguen en borrador.

## M-BE-078 — NV-20 1.2.0 aprobada: notificaciones push con Firebase Cloud Messaging

- **ID:** M-BE-078
- **Decisión:** aprobar NV-20 1.2.0 con sus decisiones: Firebase Cloud Messaging (API HTTP v1) del proyecto de Firebase que ya usa Mobile como proveedor de push, lo que reemplaza la parte «sin push, correo ni SMS» de M-BE-071 solo para push (correo y SMS siguen fuera); cuenta de servicio con permiso solo de envío como secreto nuevo `FIREBASE_SERVICE_ACCOUNT` en la Container App, cargado por Victor fuera de Terraform (M-BE-038) y nunca en el repositorio; sin paquete nuevo (JWT RS256 y HTTP con lo que trae .NET); entrega de mejor esfuerzo después de guardar con cola en memoria (la bandeja sigue siendo la fuente de verdad); dispositivos por instalación (máximo 5, un token por cuenta); los 16 tipos actuales sin preferencias por categoría en el backend; push sin contenido privado.
- **Estado:** APROBADO — Victor, 2026-11-18 («Ya lo validó, apruebo y EJECUTA NV-20», T01–T08). El responsable de Mobile validó antes el contrato §6.1.
- **Fecha:** 2026-11-18.
- **Aprobador:** Victor Manuel Jose Jose.
- **Impacto:** colección nueva `push_devices` (módulo Notifications); un secreto nuevo en la Container App; la eliminación de cuenta (NV-10 1.2.0) también borra los dispositivos; sin paquetes, migraciones ni comandos en Production. Sin el secreto, el backend registra dispositivos y la bandeja funciona, pero no envía push.

## M-BE-079 — NV-21 1.2.0 aprobada: moderación automática antes de guardar

- **ID:** M-BE-079
- **Decisión:** aprobar NV-21 1.2.0 con sus decisiones: Azure AI Content Safety (misma nube que el backend) en plan F0 para revisar, antes de guardar, todo texto que ven otras personas (perfil, edificios y cuartos, solicitudes y chat, mensaje de visita, reseñas, perfil de compañero y reportes) y las fotos de edificios y cuartos; documentos de verificación excluidos (privados) y sin videos (la app no los sube); autenticación con la identidad administrada de la Container App y rol `Cognitive Services User` sobre el recurso, sin llave ni secreto (`local_auth_enabled = false`); se rechaza con severidad 4 o más en odio, sexual, violencia o autolesión, más una lista corta de términos; 422 `content_rejected` sin guardar; falla cerrado con 503 `moderation_unavailable` si la API no responde o se agota el cupo; registro de rechazos sin contenido (`moderation_rejections`, TTL 180 días) y vista para admin o moderador, sin suspensión automática; puerto compartido `IContentModerator` (sin ciclos entre módulos).
- **Estado:** APROBADO — Victor, 2026-11-19 («Ya lo validó, apruebo y EJECUTA NV-21», T01–T10). El responsable de Mobile validó antes el contrato §6.1. El `terraform apply` del recurso, la identidad y el rol requiere «OK PARA APPLY» por separado, con los cupos F0 verificados antes en el portal.
- **Fecha:** 2026-11-19.
- **Aprobador:** Victor Manuel Jose Jose.
- **Impacto:** recurso nuevo `azurerm_cognitive_account` (ContentSafety, F0), identidad administrada en `ca-thehouse-u2` y una asignación de rol (Terraform, con «OK PARA APPLY»); colección nueva `moderation_rejections`; las rutas que guardan texto o fotos agregan 422 y 503; sin paquetes ni secretos.
- **Actualización 2026-11-19 (M-BE-079):** en la prueba HTTP real en Azure una amenaza explícita en español («Voy a matarte…») salió con severidad 2 en violencia y se guardó. Por decisión de Victor («Violencia y odio en 2») el umbral queda en 2 para violencia y odio y en 4 para sexual y autolesión (`ContentSafety:Thresholds` en `appsettings.json`). En la misma corrección: el token de la identidad administrada tiene su propio límite de 10 s (en frío superaba los 3 s del análisis y respondía 503), la lista de términos también rechaza plurales (-s, -es) y cada falla de Content Safety se registra con su motivo, sin contenido.
- **Calibración 2026-11-19 (M-BE-079):** con un rol temporal `Cognitive Services User` para la cuenta de Victor («autorizo rol temporal de Content Safety», retirado al terminar; sobre el recurso solo queda la identidad de la app) se midieron 8 frases: las amenazas directas, en español y en inglés, salen con **Violence=0** (la categoría califica descripciones de violencia, no amenazas); odio en español **Hate=4** y contenido sexual **Sexual=6** sí se detectan. Por eso la lista de términos acepta **frases** (palabras seguidas, sin acentos ni mayúsculas) y agrega amenazas comunes («te voy a matar», «matarte», «te voy a golpear»…); la prueba en Azure usa odio para la nube y una amenaza para la lista.

## M-BE-080 — Cierre documental de NV-03 con evidencia existente

- **ID:** M-BE-080
- **Decisión:** cerrar las tasks de NV-03 que el sistema desplegado ya cumple, con evidencia de NV-04 a NV-25 y de Azure: T01 y T02 (inventario y externalización de estado), T03 a T05 (Redis: claves, TLS, fallas y estado distribuido de autenticación y límites), T06 (MongoDB: pooling, timeouts, TLS e índices), T10 (TLS 1.3, certificado administrado, HSTS y proxy), T16 y T17 (costo observado 0.00 USD y gate «OK PARA APPLY») y T22 (GHCR y `VERSIONING.md`, cubierta por NV-09). Quedan abiertas T07 (lista de acceso y rol en Atlas), T08, T09, T18 y T19 (ventana de dos réplicas), T11 y T12 (exportador de telemetría), T14 (fuera de U2) y T20 y T21 (destrucción en un entorno desechable).
- **Estado:** APROBADO — Victor, 2026-11-19 («EJECUTA cierre documental de NV-03»).
- **Fecha:** 2026-11-19.
- **Aprobador:** Victor Manuel Jose Jose.
- **Impacto:** solo documentación (`specs/nv-03-scaling-cloud/`, `specs/README.md` y esta memoria); NV-03 pasa de 5 a 15 de 25 tasks; sin cambios de código, infraestructura ni secretos.

## M-BE-081 — NV-24 1.2.0 aprobada: contrato congelado de TheHouse-GenAI

- **ID:** M-BE-081
- **Decisión:** aprobar NV-24 1.2.0, que alinea el cliente al contrato que el equipo de GenAI congeló el 2026-11-18 (`specs/nv-24-smart-match-genai/genai-contract.md`): `POST /api/v1/generative/explain-match` en camelCase, sin id del cuarto ni datos personales, respuesta `{ explanation, generated, promptVersion }`; encabezados `X-Service-Key` (secreto de Container Apps `genai-service-key` como `GenAI__ServiceKey`, entregado por canal privado) y `X-Request-ID`; timeout de 8 s, un reintento solo ante red o 5xx, 429 con `Retry-After`, circuit breaker; `generatedBy: genai` solo con `generated: true` y validación del backend; mapeo de servicios del catálogo a español; hosting en Azure App Service y proveedor Gemini por decisión del equipo de GenAI, con costo $0 demostrado por ellos antes de activar. Reemplaza el contrato `v1` de M-BE-068; el contrato con Mobile no cambia. `parse-search` sigue fuera (spec futura) y sus preguntas quedan respondidas en `genai-contract.md`.
- **Estado:** APROBADO — Victor, 2026-11-19 («Apruebo 1.2.0»). La ejecución requiere «EJECUTA» y NV-23 desplegada.
- **Fecha:** 2026-11-19.
- **Aprobador:** Victor Manuel Jose Jose.
- **Impacto:** solo documentación por ahora; al ejecutar, un secreto nuevo (`genai-service-key`) y configuración `GenAI__*` en la Container App; sin paquetes.

## M-BE-082 — NV-03 T20 y T21: ciclo de vida de la infraestructura demostrado

- **ID:** M-BE-082
- **Decisión:** demostrar crear → verificar → destruir con el mismo Terraform en el workspace `lifecycle` (`infra/terraform/lifecycle.tfvars` y `LIFECYCLE.md`). Variables nuevas con valor por defecto igual a producción: `content_safety_enabled`, `cd_identity_enabled` y `existing_environment_id`, más bloques `moved` (producción sin cambios). La suscripción admite un solo entorno de Container Apps y no permite ampliar la cuota (`ResourceNotAvailableForOffer`), así que, por decisión de Victor (opción 1), la app desechable vive dentro del entorno de producción sin administrarlo y sin otorgar roles. Se registró el proveedor `Microsoft.Quota` (sin costo) con autorización de Victor.
- **Estado:** EJECUTADO — Victor, 2026-11-19 («EJECUTA NV-03 T20 y T21», «autorizo registrar Microsoft.Quota y pedir la cuota», «opción 1» y tres «OK PARA APPLY»: dos de creación y uno de destrucción).
- **Fecha:** 2026-11-19.
- **Aprobador:** Victor Manuel Jose Jose.
- **Impacto:** sin recursos nuevos permanentes; el desechable se destruyó por completo (0 recursos residuales); costo esperado 0.00 USD, pendiente de reflejo en Cost Management.

## M-BE-083 — NV-26 1.0.0 aprobada: script de la base de datos para la entrega

- **ID:** M-BE-083
- **Decisión:** aprobar NV-26 1.0.0 para cubrir el punto 20 del PDF del curso (entregar el script de la base de datos), hueco encontrado en la matriz de requisitos del curso. Propone dos scripts de `mongosh` en `scripts/db/` (esquema: 31 colecciones, todos los índices y los buckets `media` y `documents`; catálogos: 10 universidades, 12 propiedades y 60 lugares), idempotentes, sin datos personales ni secretos, y una prueba que los compara con el código.
- **Estado:** APROBADO — Victor, 2026-11-20 («Apruebo y EJECUTA NV-26», T01–T07; decisiones de la §13 aceptadas: dos scripts de `mongosh` y README, el código como fuente de verdad, catálogos generados desde el código sin cuartos demo y sin `$jsonSchema`).
- **Fecha:** 2026-11-20.
- **Aprobador:** Victor Manuel Jose Jose.
- **Impacto:** archivos nuevos en `scripts/db/` y pruebas; sin cambios en la API, recursos ni costo.

## M-BE-084 — Imágenes sin CDN de Azure: caché HTTP `immutable` por costo cero

- **ID:** M-BE-084
- **Decisión:** no usar CDN de Azure para las fotos (opción A de la matriz del curso). Se mantienen en GridFS y `GET /api/v1/media/{id}` las sirve con `Cache-Control: public, max-age=31536000, immutable` y `ETag`/304 (NV-13), lo que permite guardarlas un año en el teléfono y en cualquier proxy. Evaluación de la opción B del 2026-11-20: Azure CDN Standard from Microsoft (classic) ya no admite perfiles nuevos y se retira el 30 de septiembre de 2027; Azure Front Door Standard cobra US$35 al mes de base más solicitudes y tráfico; un Front Door temporal solo para la evaluación costaría unos US$2–3 del crédito, que no cuenta como costo cero (constitución §17); migrar las fotos a Blob Storage no cierra la brecha porque Blob no es un CDN y cambiaría NV-13 a días de la evaluación.
- **Estado:** APROBADO — Victor, 2026-11-20 («lo hacemos así como dices, sin gastar»).
- **Fecha:** 2026-11-20.
- **Aprobador:** Victor Manuel Jose Jose.
- **Impacto:** sin cambios en código, infraestructura ni costo; la matriz del curso marca el punto como 🟡 alternativa documentada. Se reabre solo si aparece un CDN de costo cero o el curso lo exige con penalización.

## M-BE-085 — NV-23 1.2.0 aprobada: alineación con ML-04 de TheHouse-ML y métricas RF-66

- **ID:** M-BE-085
- **Decisión:** aprobar NV-23 1.2.0 porque `TheHouse-ML` aprobó e implementó ML-04 1.0.0 (`baseline-1.0.0`, esquema de features 2.0.0) después de NV-23 1.1.0. Propone: nombres de factores, 10 features, curvas y redondeo de ML-04 (1 decimal por factor; total `floor(round6(Σ) + 0.5)`); restricciones HC01–HC03 de ML-03 con convivencia estricta y mascotas desconocidas = no excluye; perfil mínimo (universidad, `budget.max`, `livingWith`, `placeType`) con 422 `missing`; contrato con Mobile con `matchScore`, `breakdown` `{ factor, label, points, maxPoints }`, `excludedBy` como lista y `dismissed`; métricas RF-66 para el rol `admin` con contadores diarios sin ids; borrado con la cuenta (NV-10) y colecciones en el script de NV-26. Pasa de 13 a 14 tasks; T06 (ONNX) y T07 (casos dorados) siguen esperando a `TheHouse-ML`.
- **Estado:** APROBADO — Victor, 2026-11-20 («Apruebo NV-23 1.2.0», con las 11 decisiones de la §13); Mobile aceptó el cambio de contrato. La autorización «EJECUTA» de M-BE-068 pasa a T01–T14 de 1.2.0.
- **Fecha:** 2026-11-20.
- **Aprobador:** Victor Manuel Jose Jose.
- **Impacto:** se implementa NV-23 1.2.0 (14 tasks); T06 y T07 quedan BLOCKED hasta que `TheHouse-ML` publique ML-06 y los casos dorados de ML-04 T05.

## M-BE-086 — NV-24 1.2.1 aprobada y en ejecución: GenAI en Container Apps interno a costo $0

- **ID:** M-BE-086
- **Decisión:** aprobar NV-24 1.2.1 con los hechos entregados por el equipo de GenAI el 2026-11-22: `TheHouse-GenAI` corre en Azure Container Apps (`ca-thehouse-genai-u2`) dentro de `cae-thehouse-u2`, con ingreso interno solo HTTPS y 0–1 réplicas (reemplaza la mención a App Service de M-BE-081); Gemini 3.5 Flash Lite en el proyecto `thehouse-genai-prod` en nivel gratuito sin facturación (15 RPM, ~250 K TPM, 500 RPD) como evidencia de costo $0; por el uso de datos del nivel gratuito, NV-24 solo envía hechos públicos del cuarto y preferencias de búsqueda con un título neutro armado por el backend. `explanations/query` responde 422 con `missing` igual que NV-23 1.2.0. El backend no guarda la clave de métricas de GenAI. Orden acordado: `explain-match` ahora (el puntaje de NV-23 ya está en producción); `parse-search` queda para una spec futura porque Mobile lo dejó fuera de esta etapa.
- **Estado:** APROBADO — Victor, 2026-11-24 («Apruebo NV-24 1.2.1 y EJECUTA», T01–T11).
- **Fecha:** 2026-11-24.
- **Aprobador:** Victor Manuel Jose Jose.
- **Impacto:** cliente HTTP a la URL interna de GenAI, desactivado por defecto; colección de caché `smart_match_explanations` (TTL 24 h); la clave se carga como secreto `genai-service-key` cuando el código esté desplegado; sin paquetes nuevos ni costo.

## M-BE-087 — NV-09-R17: el CD compara contra el último commit desplegado

- **ID:** M-BE-087
- **Decisión:** corregir NV-09-R17 (NV-09 1.1.1-u2). El job `deploy` guarda el commit realmente desplegado en el artefacto `deployed-sha` (solo con éxito, 90 días) y `resolve` decide «solo documentación» comparando contra ese commit, no contra el padre. Sin registro verificable, publica. Se descartó la API de deployments de GitHub porque registra el HEAD de `main` al terminar la CI, no el commit desplegado.
- **Estado:** APROBADO — Victor, 2026-11-24 («Arreglar regla del CD»), después de que el despliegue de NV-23 se omitiera el 2026-11-23.
- **Fecha:** 2026-11-24.
- **Aprobador:** Victor Manuel Jose Jose.
- **Impacto:** cambio en `.github/workflows/cd.yml` (permiso `actions: read` en `resolve` y un artefacto más en `deploy`); sin secretos ni costo.

## M-BE-088 — NV-03 T07: la app usa un usuario de Atlas de mínimo privilegio

- **ID:** M-BE-088
- **Decisión:** reemplazar el usuario administrador (`atlasAdmin`) de la cadena `mongodb-uri` por `thehouse-backend`, creado por el responsable de Atlas con `readWrite` solo en `thehouse_u2`. Se aceptan `0.0.0.0/0` (salida de Azure en un rango amplio de IPs) y M0 sin respaldos (costo $0; el esquema y los catálogos se recrean con `scripts/db/`).
- **Estado:** EJECUTADO — Victor, 2026-11-25 («Autorizo cambiar Mongo»); verificación 7/7.
- **Fecha:** 2026-11-25.
- **Aprobador:** Victor Manuel Jose Jose.
- **Impacto:** sin cambios de código. Riesgo aceptado por Victor (2026-11-25): no se rotan la contraseña de `thehouse-backend` (quedó escrita en una conversación) ni la del administrador anterior, porque el proyecto de Atlas se eliminará después de la entrega. NV-27 (M-BE-096) reemplaza este riesgo, pero la rotación de Atlas y Upstash quedó diferida (M-BE-098).

## M-BE-089 — NV-09 T16: performance con k6 en lugar de NBomber

- **ID:** M-BE-089
- **Decisión:** ejecutar la prueba de performance de NV-09-R13 con k6 2.3.0 (imagen oficial, AGPL-3.0) en `cd-extended.yml`, contra el entorno efímero con los límites de peticiones de producción y clientes simulados por `X-Forwarded-For` en `198.18.0.0/15`. NBomber se descarta: es gratuito solo para uso personal y su uso por una organización requiere licencia. Sin proyecto nuevo ni paquetes NuGet. Umbrales informativos hasta tener 3 ejecuciones.
- **Estado:** APROBADO Y EJECUTADO — Victor, 2026-11-25 («Apruebo y EJECUTA»); primera ejecución en verde (run 45558364271). Constitución 1.2.1 (§25) aprobada el 2026-11-25 («Apruebo 1.2.1») y aplicada.
- **Fecha:** 2026-11-25.
- **Aprobador:** Victor Manuel Jose Jose.
- **Impacto:** workflow nuevo `cd-extended.yml` (manual, semanal y en PR de sus archivos; `contents: read`, sin secretos), script `.github/perf/k6-backend.js` y comando `seed-demo` en `ephemeral_env.sh`; costo $0 (repositorio público).

## M-BE-090 — NV-03 T11/T12: telemetría con Application Insights e identidad administrada

- **ID:** M-BE-090
- **Decisión:** exportar las trazas (10 %), una lista permitida de 6 métricas y los logs Warning+ de OpenTelemetry a Application Insights `appi-thehouse-u2` basado en el workspace existente (tope propio de 0.05 GB/día, 30 días, autenticación local desactivada), con `Azure.Monitor.OpenTelemetry.Exporter` 1.10.0 y la identidad administrada de la app (rol `Monitoring Metrics Publisher` solo sobre ese recurso), sin llaves ni `Azure.Identity`. Se descartan la distro de Azure Monitor y el agente administrado de Container Apps.
- **Estado:** EJECUTADO — Victor, 2026-11-25 («Apruebo, autorizo y EJECUTA»; «Autorizo y OK PARA APPLY» para registrar `Microsoft.Insights` y aplicar). Verificación real: correlación por operación, sin datos sensibles y consumo de ~0.7 MB/h con la réplica activa.
- **Fecha:** 2026-11-25.
- **Aprobador:** Victor Manuel Jose Jose.
- **Impacto:** paquete nuevo en `TheHouse`; `infra/terraform/application_insights.tf`; variables `Observability__AzureMonitorEnabled` y `Observability__AzureMonitorConnectionString` en la Container App; costo $0.

## M-BE-091 — NV-23 1.3.0: modelo ONNX `logreg-1.0.0` de TheHouse-ML en producción

- **ID:** M-BE-091
- **Decisión:** integrar el release inmutable `model-v1.0.0` de `TheHouse-ML` con `Microsoft.ML.OnnxRuntime` 1.31.1: los 7 archivos versionados en el repositorio byte por byte (`-text`) y verificados con `SHA256SUMS` y el SHA-256 fijado en la configuración (en lugar de descargarlos en el build); una sola sesión con metadatos verificados, `maxPoints` del modelo, inferencia por lotes y respaldo automático a `baseline-1.0.0`; activación por configuración. El Dockerfile publica solo `linux-x64`.
- **Estado:** EJECUTADO — Victor, 2026-11-25 («Apruebo todo»); 109/109 y 81/81 casos dorados con diferencia 0; activado en producción (revisión `ca-thehouse-u2--0000016`).
- **Fecha:** 2026-11-25.
- **Aprobador:** Victor Manuel Jose Jose.
- **Impacto:** paquete nuevo en `TheHouse.Infrastructure`; `SmartMatch:Model` en `appsettings.json`; variable `SmartMatch__Model__Enabled=true` en la Container App; avisos a Mobile (`modelVersion` y `maxPoints`) y a TheHouse-GenAI.

## M-BE-092 — NV-01 T13, NV-03 T14 y NV-09 T15 en U2

- **ID:** M-BE-092
- **Decisión:** (1) NV-01 T13 pasa a U2: las fronteras del monolito modular se comprueban con pruebas de arquitectura por reflexión y con la base de registro de NV-26 (sin paquetes nuevos) y con el mapa `docs/arquitectura/modulos.md`; `ReviewModerationService` pertenece a Moderation. (2) NV-03 T14 pasa a U2 y se cierra con el registro de entrega de la imagen que ya produce el CD de NV-09. (3) NV-09 T15 usa RESTler `v9.3.1` fijado por commit y construido en el runner, con el OpenAPI 3.1 traducido a 3.0, un proxy nginx que declara HTTPS, dos usuarios de prueba y la exclusión de `POST /auth/logout` y `POST /users/me/deletion`, que cierran la sesión del propio fuzzer.
- **Estado:** EJECUTADO — Victor, 2026-11-26 («Apruebo y EJECUTA», PR #100). T13: 7/7 pruebas; T14: PASS; T15: ~1,770 peticiones sin errores 500 (PASS WITH WARNINGS por cobertura válida baja).
- **Fecha:** 2026-11-26.
- **Aprobador:** Victor Manuel Jose Jose.
- **Impacto:** `TheHouse.IntegrationTests/ArchitectureTests.cs`, `docs/arquitectura/modulos.md`, `.github/fuzz/` y el job `fuzzing` de `cd-extended.yml`; sin cambios en la API, sin secretos y sin costo.

## M-BE-093 — NV-03: ventana de dos réplicas adelantada al 2026-11-26

- **ID:** M-BE-093
- **Decisión:** adelantar la ventana de dos réplicas (T08, T09, T18 y T19) del 3 de diciembre al 2026-11-26 para cerrar NV-03, con `-var evaluation_mode=true -var min_replicas=2 -var max_replicas=2` sin tocar `terraform.tfvars`, y regresar a escala 0–2 el mismo día. Mantenerla 5 días se descartó: pasaría ~26 h de la concesión gratuita de noviembre (COST-001). Se reabre el 2 de diciembre para la evaluación, dentro de la concesión de diciembre.
- **Estado:** EJECUTADO — Victor, 2026-11-26 («OK PARA APPLY» para abrir y «OK PARA APPLY» para cerrar; «Regresar y reabrir el 2»). Verificación: 2 réplicas sanas, balanceo en las dos, reinicio sin caídas (225/225) y 18/18 con cuenta de prueba.
- **Fecha:** 2026-11-26.
- **Aprobador:** Victor Manuel Jose Jose.
- **Impacto:** NV-03 25/25; costo $0; pendiente reabrir la ventana el 2 de diciembre con su propio «OK PARA APPLY».

## M-BE-094 — Datos de prueba para Mobile en el backend productivo

- **ID:** M-BE-094
- **Decisión:** cargar datos sintéticos en producción para que Mobile termine de validar. Son 8 cuentas `@example.com`, 10 edificios `[PRUEBA Mobile]` cerca de 6 universidades, 26 cuartos con 3–4 ilustraciones generadas, documentos de prueba y flujos de solicitud, mensajes, visitas, convenio y renta. La carga usa la API pública con un script local (`.azure-check/mobile_testdata.py`, fuera de git), sin cambiar contratos ni código. Para aprobar los edificios se dio el rol `reviewer` temporal a una cuenta de prueba con `--grant-role` y se retiró con `--revoke-role` al terminar.
- **Estado:** EJECUTADO — Victor, 2026-11-27 («Autorizo ambos»: datos de prueba en producción y rol temporal). Rol asignado y retirado (bitácora con actor `cli`); `verify` 93/93 PASS. Evidencia en `docs/mobile/datos-prueba-mobile.md`.
- **Fecha:** 2026-11-27.
- **Aprobador:** Victor Manuel Jose Jose.
- **Impacto:** los 10 edificios de prueba se ven en la búsqueda pública hasta la limpieza. Costo $0, dentro del cupo F0 de Content Safety y con ~5 MB en Atlas. Credenciales solo en un archivo local, compartidas a Mobile por canal privado. **Pendiente:** limpieza con la fase `cleanup` (renta, convenio y las 8 cuentas) cuando Mobile termine.

## M-BE-095 — NV-13 1.1.1: las cargas de fotos y documentos no usan el límite global de 64 KiB

- **ID:** M-BE-095
- **Decisión:** `RequestBodyLimitMiddleware` (64 KiB, antes del ruteo) deja pasar solo las 3 cargas multipart de NV-13, que aplican su propio límite (5 MB por foto, 10 MB por documento) en `MediaEndpoint` después de la sesión y del rate limit. El resto de la API y el límite de Kestrel siguen en 64 KiB. Corrige el 413 que recibía Mobile con una foto de 243,964 bytes y con los documentos.
- **Estado:** APROBADO — Victor, 2026-11-30 («Apruebo y EJECUTA»). T11 implementada y desplegada el mismo día (CD `46472801676`, revisión `caaa77f5-100-1`); T12 espera la prueba de cargas en Azure.
- **Fecha:** 2026-11-30.
- **Aprobador:** Victor Manuel Jose Jose.
- **Impacto:** `MediaEndpoint.cs` y `RequestBodyLimitMiddleware.cs`; 10 casos de prueba nuevos. Sin cambios de contrato, endpoints, paquetes ni costo.

## M-BE-096 — NV-27: controles de seguridad de nivel fintech

- **ID:** M-BE-096
- **Decisión:** implementar los controles de nivel fintech que caben en el presupuesto, según la spec NV-27 1.0.0-borrador:
  - D1: MFA con TOTP (RFC 6238), sin SMS.
  - D2: MFA obligatorio para `reviewer` y `admin`; opcional para los demás usuarios.
  - D3: el login con MFA responde 202 con `mfaToken`; el 200 de siempre no cambia.
  - D4: Azure Key Vault Standard como excepción a COST-001 (costo estimado menor a $0.01 USD/mes).
  - D5: rotar las credenciales expuestas (reemplaza el riesgo aceptado de M-BE-088) y cada 90 días después.
  - D6: monitoreo diario en GitHub Actions con rol `Log Analytics Reader`.
  - D7: bitácora encadenada con SHA-256.
  Quedan fuera, por costo o porque requieren auditoría externa: WAF, HSM dedicado, red privada para la base de datos y certificaciones PCI DSS o SOC 2.
- **Estado:** APROBADO — Victor, 2026-11-30 («Apruebo y EJECUTA»: D1–D7 y T01–T09). Ejecutado en Azure el mismo día: Key Vault e identidad de monitoreo («OK PARA APPLY» dos veces y «Autorizo registrarlo» para `Microsoft.KeyVault`), llave del MFA cargada antes del CD, CD aprobado, los secretos de la app como referencias a Key Vault, llave JWT rotada y primera corrida del monitoreo. Prueba real 9/9 (T09) el 2026-12-01; 8 de 9 tasks, ver `specs/nv-27-fintech-controls/evidence.md` §4.
- **Fecha:** 2026-11-30.
- **Aprobador:** Victor Manuel Jose Jose.
- **Impacto:** colección `user_mfa`, campos nuevos en `audit_events`, Key Vault en Terraform, workflow `security-monitor.yml` y `docs/seguridad/`. Sin paquetes nuevos.

## M-BE-097 — NV-03: dos réplicas del 2026-11-27 al 2026-12-04 (riesgo de costo aceptado)

- **ID:** M-BE-097
- **Decisión:** abrir las dos réplicas el 2026-11-27 a las 21:19 UTC para el avance del proyecto (`min_replicas` 0 → 2 con `-var`, sin tocar `terraform.tfvars`, como en M-BE-093) y dejarlas abiertas hasta que termine la evaluación del 4 de diciembre, en lugar de regresarlas y reabrirlas el 2. Reemplaza la reapertura del 2 de diciembre de M-BE-093.
- **Estado:** EJECUTADO — Victor, 2026-11-27 («OK PARA APPLY»: 0 added, 1 changed, 0 destroyed; revisión `0000021` sana con 2 réplicas) y 2026-11-30 («Dejarlas hasta el 4»). El regreso a 0–2 necesita un plan nuevo, porque habrá despliegues en medio, y su propio «OK PARA APPLY». **Cerrado el 2026-12-03 (UTC), después de la evaluación:** plan nuevo con `terraform.tfvars` (0 added, 1 changed, 0 destroyed; solo `min_replicas` 2 → 0, misma imagen `sha256:511fb764…`, secretos en Key Vault sin cambios) aplicado con «OK PARA APPLY» de Victor. Revisión `ca-thehouse-u2--0000025` con el 100% del tráfico; `/health/ready`, universidades y búsqueda en 200. Costo real acumulado del 2026-11-01 al 2026-12-02: ~$0.31 USD (Container Apps $0.31, Key Vault $0.003).
- **Fecha:** 2026-11-30.
- **Aprobador:** Victor Manuel Jose Jose.
- **Impacto:** riesgo aceptado contra COST-001. Noviembre cierra con ~205 horas-réplica contra una concesión de ~200 (excedente estimado de $0.15–0.40 USD), y del 1 al 4 de diciembre se usa casi toda la concesión de diciembre. Los despliegues de NV-13 1.1.1 y NV-27 y la prueba de NV-20 1.3.0 corrieron con dos réplicas.

## M-BE-098 — NV-27 T05: rotación de Atlas y Upstash diferida

- **ID:** M-BE-098
- **Decisión:** rotar por ahora solo la llave JWT y dejar las contraseñas de Atlas (`thehouse-backend`) y Upstash para después. Las dos cadenas ya se leen desde Key Vault (`mongodb-uri` y `redis-connection`), así que rotarlas no requiere código: se carga la cadena nueva en Key Vault y se crea una revisión.
- **Estado:** APROBADO — Victor, 2026-11-30 («las quiero dejar por mientras así, después las cambiamos»). **Cerrado el 2026-12-01:** el responsable de Atlas y Upstash rotó las dos contraseñas y Victor las cargó en Key Vault con las fases `atlas` y `upstash`. El riesgo de M-BE-088 queda cerrado y NV-27 T05 completa.
- **Fecha:** 2026-11-30.
- **Aprobador:** Victor Manuel Jose Jose.
- **Impacto:** el riesgo de M-BE-088 sigue abierto hasta rotarlas; NV-27 T05 queda parcial. Regla operativa: no cambiar la contraseña en Atlas o Upstash sin cargar la cadena nueva en Key Vault en el mismo paso, porque la API falla en el siguiente reinicio.

## M-BE-099 — NV-13 1.1.2: reemplazar un documento de verificación conserva su `id`

- **ID:** M-BE-099
- **Decisión:** corregir el 503 al reemplazar `ine` o `property_proof` cuando el edificio ya tiene ese documento. El reemplazo conserva el `_id` del documento anterior (MongoDB no permite cambiarlo), borra el archivo que sustituye y borra el archivo nuevo si el guardado falla. El doble de pruebas aplica la misma regla. Sin cambios de contrato: el `PUT` sigue en 200 y Mobile no cambia nada.
- **Estado:** APROBADO — Victor, 2026-12-01 («Apruebo y EJECUTA»: D1–D4 y T13). T13 implementada (1,428/1,428 en local) y desplegada (revisión `c3b50190-106-1`); T12 en Azure 5/5. NV-13 13/13.
- **Fecha:** 2026-12-01.
- **Aprobador:** Victor Manuel Jose Jose.
- **Impacto:** `MongoMediaRepository.cs`, `MediaService` y `MediaTestDoubles.cs`, con pruebas de integración nuevas. Desbloquea T12 (prueba real en Azure) y el flujo de NV-21 en el que el revisor pide cambios y el arrendador vuelve a subir sus documentos.

## M-BE-100 — NV-28: pruebas por endpoint y MCP de solo lectura

- **ID:** M-BE-100
- **Decisión:** completar los casos por endpoint que pide la evaluación (5 caminos exitosos y 22 casos negativos que faltan en su propia ruta), agregar un reporte reproducible «endpoint → pruebas» y configurar MCP de solo lectura: Microsoft Learn habilitado y MongoDB deshabilitado con `--readOnly`. No se agregan MCP de GitHub ni de Azure, porque darían escritura al agente.
- **Estado:** EJECUTADO — Victor, 2026-12-01 («Apruebo y EJECUTA»: D1–D5 y T01–T06). 139 endpoints sin huecos de prueba (reporte con 0 huecos), 1,456/1,456 en local y consulta real al MCP de Microsoft Learn.
- **Fecha:** 2026-12-01.
- **Aprobador:** Victor Manuel Jose Jose.
- **Impacto:** solo pruebas, un script, `opencode.json`, `.mcp.json` y `docs/ia/`. Sin cambios en la API, sin paquetes NuGet y costo $0.

## M-BE-101 — NV-29: respaldos cifrados de Atlas y DAST con sesión

- **ID:** M-BE-101
- **Decisión:** agregar un respaldo semanal de `thehouse_u2` con un usuario de Atlas de solo lectura, verificado antes de cifrar y cifrado con la llave pública de `age` (el CI no puede descifrar), y un escaneo ZAP activo con sesión de estudiante y arrendador solo en el entorno efímero del CD. Staff queda fuera del escaneo para no automatizar el MFA.
- **Estado:** APROBADO — Victor, 2026-12-01 («Apruebo y EJECUTA»: D1–D5 y T01–T06). D6 (repositorio público) decidido el mismo día: **opción A**, respaldo en el repositorio privado `thehouse-team/TheHouse-Backups`. Primer respaldo real el 2026-12-01 (40 colecciones, 1,956 documentos, conteos iguales al restaurar) y DAST con sesión en el CD (0 High); 4 de 6 tasks.
- **Fecha:** 2026-12-01.
- **Aprobador:** Victor Manuel Jose Jose.
- **Impacto:** `backup.yml` y `backup_verify.py` en el repositorio privado `TheHouse-Backups` (D6 = A), el job `verify-ephemeral` de `cd.yml`, scripts en `.github/scripts/` y `docs/seguridad/respaldos.md`. Victor crea el usuario de Atlas, las llaves y el secreto. Costo $0 y sin cambios en la API.
