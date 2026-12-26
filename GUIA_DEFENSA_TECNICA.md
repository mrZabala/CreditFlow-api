# Guía de defensa técnica — CreditFlow-api

> Documento preparado a partir del código presente en este repositorio. Las capacidades que no aparecen implementadas se marcan como tales para evitar afirmaciones incorrectas en entrevista.

## 1. Resumen ejecutivo — pitch de 60 segundos

> CreditFlow es una Web API para gestionar operaciones de crédito: clientes, productos financieros, préstamos, cuotas, pagos, cobranzas, carteras, equipos y asistencia de agentes. Está construida con ASP.NET Core sobre .NET 10, C# nullable, Entity Framework Core 10 y SQL Server. También incorpora JWT Bearer, autorización por roles/policies, Swagger/OpenAPI, Serilog, health checks y migraciones de EF Core.
>
> La decisión arquitectónica principal fue separar la API, la lógica de negocio, la persistencia, el dominio y los componentes comunes. Los controladores son delgados y delegan en servicios como `LoanService`, `PaymentService` y `AuthService`; los servicios aplican reglas de negocio y usan repositorios y `CreditFlowDbContext`; los DTOs evitan exponer directamente las entidades de persistencia. Además, implementé aislamiento multi-tenant mediante `TenantId`, filtros globales de EF Core y claims del JWT, junto con transacciones explícitas en operaciones financieras críticas.

### Stack y versiones exactas

- .NET 10 en todos los proyectos (`TargetFramework: net10.0`).
- ASP.NET Core Web API.
- Entity Framework Core `10.0.12` y proveedor SQL Server `10.0.12`.
- `Microsoft.AspNetCore.Authentication.JwtBearer` `10.0.12`.
- Swashbuckle.AspNetCore `10.1.0`.
- AutoMapper `17.0.0`.
- Serilog.AspNetCore `11.0.1` y Serilog.Sinks.File `8.0.0`.
- `AspNetCore.HealthChecks.SqlServer` `9.0.0`.
- C# con nullable reference types e implicit usings habilitados.
- Paquetes adicionales: CsvHelper `33.0.1`, ClosedXML `0.104.2`, UglyToad.PdfPig `1.7.0-custom-5`.

Referencias: `CreditFlow/CreditFlow.csproj`, `CreditFlow.Service/CreditFlow.BussinesLogic.csproj`, `CreditFlow.DataAccess/CreditFlow.DataAccess.csproj`.

## 2. Arquitectura y organización de carpetas

### Patrón arquitectónico real

El proyecto usa una **arquitectura en capas / N-capas pragmática**, no Clean Architecture estricta ni Vertical Slice.

| Proyecto | Responsabilidad real |
|---|---|
| `CreditFlow` | Host ASP.NET Core, controladores, composición de DI, autenticación, autorización, Swagger, CORS, health checks y pipeline HTTP. |
| `CreditFlow.Service` | Servicios de aplicación/negocio, DTOs, perfiles AutoMapper, configuración de DI, generación JWT y worker. El nombre del proyecto conserva `BussinesLogic` por compatibilidad. |
| `CreditFlow.DataAccess` | `CreditFlowDbContext`, configuraciones `IEntityTypeConfiguration<T>`, repositorios, migraciones, factory de diseño y seeder. |
| `CreditFLow.Domain` | Entidades de dominio (`Loan`, `Client`, `Payment`, `User`, `Tenant`, etc.) e interfaces como `ITenantEntity`. |
| `CreditFlow.Common` | Excepciones, respuestas, enums, paginación, helpers, `ICurrentUserService` y utilidades transversales. |

La dirección importante de dependencias es `BussinesLogic -> DataAccess`; `DataAccess` no referencia `BussinesLogic`. La API referencia ambos para componer la aplicación. Esto puede comprobarse en los `ProjectReference` de los cinco `.csproj`.

### Flujo de una petición

Ejemplo: `POST /api/loans`.

1. `LoansController.Create` recibe `CreateLoanDto`, exige `SecurityPolicies.CanManageCredits` y obtiene el usuario desde el claim `ClaimTypes.Name`.
2. El controlador delega en `ILoanService.CreateAsync`.
3. `LoanService` valida monto, cliente, producto, límites del analista y reglas del préstamo.
4. El servicio consulta `IClienteRepository`, `ILoanProductRepository`, `ILoanRepository` y, cuando corresponde, `CreditFlowDbContext`.
5. Los repositorios consultan SQL Server mediante EF Core. `LoanRepository` usa `AsNoTracking`, `Include`, filtros, ordenamiento y `Skip/Take` para consultas de lectura.
6. Se guardan las entidades mediante `SaveChangesAsync`. `CreditFlowDbContext` aplica reglas multi-tenant y campos de auditoría antes de persistir.
7. AutoMapper convierte entidades a `LoanDetailResponseDto`.
8. Si ocurre una `BusinessException`, una excepción de concurrencia o un error inesperado, `GlobalExceptionFilterAttribute` devuelve un `ErrorResponse` con el código y status HTTP correspondiente.

El mismo patrón aparece en `ClientsController -> ClientService -> IClienteRepository`, `PaymentsController -> PaymentService -> IPaymentRepository/ILoanRepository`, y los demás controladores.

### Patrones y principios que sí están presentes

- **Repository:** `IBaseRepository<TEntity>` y `BaseRepository<TEntity>` encapsulan operaciones comunes; repositorios específicos como `LoanRepository`, `PaymentRepository`, `ClientRepository` agregan consultas del caso de uso.
- **Unit of Work implícito:** `CreditFlowDbContext` coordina el seguimiento de cambios y `SaveChangesAsync`; no existe una interfaz o clase explícita llamada `UnitOfWork`.
- **DTO / Data Mapper:** los DTOs viven en `CreditFlow.Service/Dtos`; los perfiles `AuthProfile`, `ClientProfile`, `LoanProfile`, `PaymentProfile`, etc. configuran AutoMapper.
- **Dependency Inversion:** los controladores consumen interfaces de servicios (`ILoanService`, `IPaymentService`) y los servicios consumen interfaces de repositorios.
- **Template Method / reutilización:** `BaseRepository<TEntity>` ofrece la implementación base para entidades derivadas.
- **Factory de diseño:** `CreditFlowDbContextFactory` implementa `IDesignTimeDbContextFactory<CreditFlowDbContext>` para que EF Core cree el contexto al ejecutar migraciones sin arrancar toda la aplicación.
- **Background worker:** `OverdueInstallmentWorker` deriva de `BackgroundService` para ejecutar procesamiento periódico.
- **Soft delete y auditoría:** `BaseEntity` centraliza `IsDeleted`, `Active`, fechas y usuarios de auditoría.

No hay una implementación explícita identificable de Strategy, CQRS, MediatR, Unit of Work como abstracción independiente o Clean Architecture con inversión completa de infraestructura.

## 3. Inyección de dependencias y ciclos de vida

La composición está en `CreditFlow/Program.cs` y en `CreditFlow.Service/Configurations/DependencyInjection/ServicesConfiguration.cs`, mediante `RegisterDependencies`.

### Registros principales

- `AddDbContext<CreditFlowDbContext>`: **Scoped** por defecto. Es correcto porque `DbContext` representa una unidad de trabajo por request y no debe compartirse entre solicitudes.
- Repositorios (`IUserRepository`, `IRoleRepository`, `IClienteRepository`, `ILoanRepository`, `IPaymentRepository`, etc.): **Scoped**.
- Servicios (`IAuthService`, `ITenantService`, `IClientService`, `ILoanService`, `IPaymentService`, `IAttendanceService`, etc.): **Scoped**, para compartir el contexto y el estado de la solicitud.
- `ICurrentUserService -> CurrentUserService`: **Scoped**, porque lee el `HttpContext` y los claims del usuario actual.
- `IHttpContextAccessor`: registrado con `AddHttpContextAccessor()`.
- AutoMapper: `IMapper` se registra como **Singleton** a partir de `MapperConfiguration`.
- `JwtTokenGenerator`: **Singleton**, porque conserva únicamente la clave y los minutos de expiración y es seguro de reutilizar.
- `OverdueInstallmentWorker`: registrado con `AddHostedService`; el host lo gestiona como servicio hospedado. Crea un scope propio por ejecución porque necesita resolver el `DbContext` Scoped.
- `IMemoryCache`: registrado con `AddMemoryCache()`, aunque en los archivos revisados no se observa un caso de uso relevante de caché.

La elección evita que un singleton capture un `DbContext` o un servicio ligado a una request. La excepción lógica es el worker: no inyecta directamente el contexto Scoped, sino `IServiceScopeFactory` y crea el scope en `ProcessAsync`.

## 4. Multi-Tenancy y seguridad

### Aislamiento multi-tenant

El aislamiento se implementa principalmente en `CreditFlow.DataAccess/CreditFlowDbContext.cs`:

- Las entidades multi-tenant implementan `ITenantEntity`, que exige `int TenantId`.
- `OnModelCreating` recorre las entidades que implementan `ITenantEntity` y agrega un filtro global que exige `!IsDeleted` y que el `TenantId` coincida con `CurrentTenantId`.
- `CurrentTenantId` proviene de `ICurrentUserService.TenantId`, leído del claim JWT `tenant_id`.
- Un usuario `SuperAdmin` puede pasar el filtro mediante `IsSuperAdmin`.
- `ApplyTenantRules` se ejecuta en `SaveChanges` y `SaveChangesAsync`: asigna automáticamente el tenant al crear entidades y rechaza crear/modificar entidades de otro tenant.
- `AllowCrossTenantOperations` existe para procesos controlados como el seeder, login y worker. El worker también usa `IgnoreQueryFilters()` porque procesa mora de todos los tenants.
- `BaseEntity.IsDeleted` y los filtros globales proporcionan soft delete para las entidades multi-tenant.

No es aislamiento por base de datos independiente ni por schema independiente de cada empresa. Es aislamiento lógico por columna `TenantId`, filtros de EF Core y validación adicional al guardar.

Importante para defenderlo con precisión: el filtro automático solo aplica a entidades que implementan `ITenantEntity`; entidades globales como roles o refresh tokens tienen reglas específicas y algunas consultas administrativas usan `IgnoreQueryFilters()` deliberadamente.

### Autenticación

- `Program.cs` configura `AddAuthentication().AddJwtBearer(...)`.
- El token se firma con HMAC-SHA256 usando `JwtTokenGenerator`.
- La validación exige la firma y el tiempo de vida; issuer y audience están deshabilitados (`ValidateIssuer = false`, `ValidateAudience = false`).
- Se configura `ClockSkew` de un minuto y los tipos de claim de role/name.
- `JwtTokenGenerator.Generate` incluye `sub`, `NameIdentifier`, `UserId`, `Username`, `ClaimTypes.Name`, `ClaimTypes.Role` y `tenant_id`.
- Login: `AuthService.LoginAsync` busca usuario, verifica la contraseña y valida usuario/tenant activos.
- Refresh: `AuthService.RefreshAsync` busca el token, comprueba expiración y estado, lo revoca y genera otro token. Es rotación de refresh token de un solo uso.
- Revocación: `AuthService.RevokeAsync` marca el refresh token como revocado.

Las contraseñas se procesan en `PasswordHasher` con PBKDF2 (`Rfc2898DeriveBytes`), salt aleatorio de 16 bytes, clave de 32 bytes, SHA-256 y 100.000 iteraciones. La comparación usa `CryptographicOperations.FixedTimeEquals`.

### Autorización RBAC

Los roles están en `SecurityPolicies.cs`: `SuperAdmin`, `TenantAdmin`, `Analyst` y `Collector`. `Program.cs` convierte las policies en requisitos de rol, por ejemplo:

- `CanManageCredits`: `TenantAdmin` o `Analyst`.
- `CanRegisterPayments`: `TenantAdmin`, `Analyst` o `Collector`.
- `CanManageCollections`: `TenantAdmin` o `Collector`.
- `CanViewReports`: `TenantAdmin`, `Analyst` o `Collector`.
- `CanManageUsers`, equipos y portfolios: administradores según la policy.

Los controladores aplican estas policies mediante `[Authorize(Policy = ...)]`. Además, `LoanService.CreateAsync` aplica una regla de negocio adicional: un analista no puede originar préstamos por encima de `AnalystMaxApprovalAmount`.

Esto es RBAC por roles y policies; no se observa un sistema independiente de permisos almacenados por usuario.

## 5. Base de datos y rendimiento

### Modelo y persistencia

- ORM: EF Core 10 con SQL Server.
- Contexto: `CreditFlowDbContext`.
- Entidades principales: `Tenant`, `User`, `Role`, `Client`, `LoanProduct`, `Loan`, `Installment`, `Payment`, `PaymentAllocation`, `CollectionAction`, portfolios, equipos, objetivos y workforce/asistencia.
- Las configuraciones están separadas en `DataAccess/Configurations/EntityConfigurations` y se cargan con `ApplyConfigurationsFromAssembly`.
- Se usan schemas funcionales como `auth`, `crm`, `lending`, `billing`, `tenancy`, `collections`, `portfolios` y `workforce`.
- Existen migraciones EF Core desde `InitialCreate` hasta módulos de multi-tenancy, portfolios, pagos, auditoría/ciclo de vida y workforce. `DatabaseSeeder.SeedAsync` ejecuta `MigrateAsync` antes de sembrar datos.
- `CreditFlowDbContextFactory` usa `CREDITFLOW_CONNECTION_STRING` o LocalDB para operaciones de diseño.

### Índices y consistencia

Ejemplos reales:

- `UserConfiguration`: índices únicos en username y email.
- `ClientConfiguration`: índices únicos por `{ TenantId, DocumentNumber }` y `{ TenantId, Email }`, con filtro de no eliminados.
- `LoanConfiguration`: índice único por `{ TenantId, LoanNumber }`, índice por `{ ClientId, Status }` y por `AssignedCollectorId`.
- `PaymentConfiguration`: índice único por recibo y por `{ TenantId, IdempotencyKey }` cuando la clave no es nula.
- Los importes monetarios usan precisión decimal, por ejemplo `decimal(18,2)`.
- `LoanConfiguration` marca `RowVersion` como `IsRowVersion()`, permitiendo detectar actualizaciones concurrentes. El filtro global convierte `DbUpdateConcurrencyException` en HTTP 409.

### Consultas y paginación

`LoanRepository.GetPagedAsync`:

- Normaliza la solicitud.
- Usa `AsNoTracking()` para lectura.
- Aplica filtros de estado, cliente y búsqueda.
- Calcula el total con `CountAsync`.
- Ordena y aplica `Skip/Take`.
- Propaga `CancellationToken`.

También hay consultas con `Include` para obtener detalles de préstamos, cuotas y productos. La paginación está representada por `PagedRequestDto`/`PagedResponseDto`; en `Common` existe además `IQueryableExtensions.ToPagedResponse`, que ejecuta operaciones síncronas y no parece ser la ruta principal de los endpoints actuales.

### Operaciones críticas y transacciones

`PaymentService.RegisterPaymentAsync` abre una transacción explícita. Dentro de ella distribuye el pago en orden de mora, interés y principal, actualiza cuotas, actualiza el saldo del préstamo, crea allocations y hace commit. Si falla, ejecuta rollback.

`PaymentService.ReverseAsync`, `LoanService.CreateAsync`, `TenantService` y ciertas operaciones de `PortfolioService` también usan transacciones explícitas. El pago además soporta `IdempotencyKey` para devolver el pago ya registrado y tiene un índice único en SQL Server como protección adicional.

El worker `OverdueInstallmentWorker` calcula mora periódicamente, marca cuotas y préstamos vencidos, actualiza riesgo de clientes y procesa planes de pago de cartera.

### Respuesta honesta sobre rendimiento

Sí hay `AsNoTracking`, paginación, índices, cancelación y transacciones. No se observa una estrategia de caché aplicada a consultas, consultas compiladas, profiling, particionamiento, read replicas o colas para el procesamiento pesado. `AddMemoryCache()` está registrado, pero no es evidencia por sí sola de que exista caché funcional.

## 6. Buenas prácticas, errores y despliegue

### Errores y validaciones

- `GlobalExceptionFilterAttribute` es un **filtro global**, no un middleware de excepciones. Mapea `BusinessException`, `DbUpdateConcurrencyException`, `KeyNotFoundException` y errores no controlados a `ErrorResponse`.
- `ApiController` habilita el binding y la validación estándar de ASP.NET Core.
- Muchas reglas se validan manualmente en servicios: montos, estados, duplicados, límites, clientes bloqueados y productos activos.
- No se observa FluentValidation ni un pipeline de validadores dedicado.
- `ErrorCatalog` y `ErrorCodes` centralizan códigos de negocio.

### Logging y operación

- Serilog se configura desde `appsettings.json` y se conecta con `UseSerilog()`.
- `UseSerilogRequestLogging()` registra requests.
- Servicios como `PaymentService`, `ClientService` y el worker escriben logs estructurados con placeholders.
- El arranque registra errores fatales en `startup-error.log` si la aplicación no puede iniciar.
- Hay health checks SQL Server en `/health` y `/hc`.
- `/` devuelve `{ service = "CreditFlow API", status = "ok" }`.

### Configuración y seguridad de secretos

La configuración usa `ConnectionStrings`, `Jwt`, `Seed` y `Workers`. En el repositorio `appsettings.json` aparecen valores de desarrollo como LocalDB, una clave JWT placeholder y `Seed:AdminPassword` vacío. No deben defenderse como valores de producción: la mejora correcta es usar secretos de usuario, variables de entorno o un secret store y deshabilitar el seeding administrativo en producción.

CORS usa `Cors:AllowedOrigins`; si no está configurado o es `*`, permite cualquier origen, header y método. En producción conviene configurar una allowlist concreta.

### Swagger, Docker y CI/CD

- Swagger/OpenAPI se configura en `Program.cs` con documento `v1` y esquema Bearer JWT.
- Swagger UI solo se expone cuando `IsDevelopment()` es true.
- `Dockerfile` usa build multi-stage con `mcr.microsoft.com/dotnet/sdk:10.0` y runtime `mcr.microsoft.com/dotnet/aspnet:10.0`, publica Release y expone el puerto 8080.
- `.github/workflows/deploy.yml` se ejecuta en un runner self-hosted al hacer push a `main`; hace `git pull`, invoca `docker compose up -d --build backend` desde el directorio padre y limpia imágenes.
- No existe un `docker-compose.yml` dentro de este repositorio; el workflow presupone que está disponible en `~/CreditFlowEnv`.
- No hay proyecto de pruebas automatizadas ni archivos de tests en la solución analizada. Las pruebas con xUnit/NUnit/MSTest no están implementadas aquí.

## 7. Diez preguntas difíciles y respuestas defendibles

### 1. ¿Por qué dices que esto es N-capas y no Clean Architecture?

**Respuesta:** “Porque la solución está separada en API, `BussinesLogic`, `DataAccess`, `Domain` y `Common`, pero la lógica de negocio referencia directamente `DataAccess` para usar `CreditFlowDbContext` y repositorios. Por eso lo describo honestamente como arquitectura en capas pragmática. No afirmaría que es Clean Architecture estricta porque la infraestructura no está completamente invertida detrás de puertos del dominio.”

### 2. ¿Cómo evitas que un tenant vea datos de otro?

**Respuesta:** “El JWT contiene `tenant_id`, `CurrentUserService` lo expone como `TenantId` y `CreditFlowDbContext.OnModelCreating` crea filtros globales para entidades que implementan `ITenantEntity`. El filtro exige que coincidan `TenantId` y que el registro no esté eliminado. Además, `ApplyTenantRules` valida altas, modificaciones y borrados antes de `SaveChanges`. El `SuperAdmin` y procesos controlados usan bypass explícito, así que esos casos están identificados y no ocurren accidentalmente en una request normal.”

### 3. ¿El filtro global es suficiente como única defensa?

**Respuesta:** “Es la defensa transversal principal, pero no lo considero la única garantía. También hay reglas de escritura en `ApplyTenantRules`, relaciones con `TenantId`, índices compuestos por tenant y autorización por roles. Aun así, revisaría cuidadosamente cada uso de `IgnoreQueryFilters()` porque es una operación privilegiada, especialmente en refresh, seeder y worker.”

### 4. ¿Cómo funciona el registro de un usuario?

**Respuesta:** “`AuthController.Register` está protegido por la policy administrativa y delega en `AuthService.RegisterAsync`. El servicio verifica email o username, valida el rol, impide crear un `SuperAdmin`, exige tenant actual, genera el hash con PBKDF2 mediante `PasswordHasher`, asigna el tenant y guarda con el repositorio. Después devuelve la respuesta de autenticación.”

### 5. ¿Qué ocurre si dos usuarios registran el mismo pago al mismo tiempo?

**Respuesta:** “La API acepta `IdempotencyKey`; primero busca un pago existente y, si lo encuentra, devuelve ese resultado. Además, `PaymentConfiguration` crea un índice único por tenant y clave. La operación financiera se ejecuta dentro de una transacción, y `Loan.RowVersion` permite detectar ciertos conflictos de concurrencia y convertirlos en 409. Como mejora, agregaría una prueba de carrera y revisaría el aislamiento y el reintento ante colisiones concurrentes.”

### 6. ¿Por qué `PaymentService` usa una transacción explícita?

**Respuesta:** “Porque registrar un pago modifica varias cosas que deben ser atómicas: el pago, sus allocations, el estado y saldo del préstamo y el estado de las cuotas. Si una parte falla, `RollbackAsync` evita dejar un pago guardado con cuotas o saldo inconsistentes. La anulación usa la misma idea para restaurar los importes.”

### 7. ¿Qué ciclo de vida tiene `DbContext` y por qué?

**Respuesta:** “`AddDbContext` lo registra Scoped, igual que servicios y repositorios. Así cada request comparte una unidad de trabajo y un change tracker, pero dos requests no comparten estado. El worker crea un scope con `IServiceScopeFactory` porque un `BackgroundService` es de larga duración y no debe reutilizar un contexto Scoped entre ejecuciones.”

### 8. ¿Qué optimizaciones concretas puedes señalar?

**Respuesta:** “En lecturas uso `AsNoTracking`, filtros en SQL, índices compuestos, `CountAsync` más `Skip/Take` para paginación y `CancellationToken`. Por ejemplo, `LoanRepository.GetPagedAsync` aplica esos pasos. No afirmaría que hay caching productivo: `AddMemoryCache` está registrado, pero no encontré una estrategia de caché aplicada a estos endpoints.”

### 9. ¿Cómo manejas errores de negocio y errores técnicos?

**Respuesta:** “Las reglas lanzan `BusinessException` con código y status HTTP; el `GlobalExceptionFilterAttribute` las transforma en `ErrorResponse`. También captura `DbUpdateConcurrencyException` como 409 y registra errores inesperados como 500 sin exponer el detalle interno. Es un filtro MVC global, no un middleware, y esa distinción es importante.”

### 10. ¿Qué falta para considerar el proyecto listo para producción?

**Respuesta:** “Implementaría pruebas unitarias y de integración, eliminaría valores sensibles o inseguros de `appsettings.json`, restringiría CORS, incorporaría observabilidad con métricas y trazas, y validaría el compose usado por el workflow porque no está dentro de este repositorio. También probaría exhaustivamente los bypass multi-tenant y las carreras de pagos. La base ya tiene migraciones, health checks, logging, Dockerfile y transacciones, pero no presentaría el proyecto como completamente probado en producción porque no hay suite automatizada en esta solución.”

## 8. Áreas de mejora a gran escala

1. **Pruebas automatizadas y contract testing.** Crear proyectos unitarios para servicios y tests de integración con SQL Server/Testcontainers. Cubrir autorización por tenant, pagos idempotentes, concurrencia, refresh tokens, migraciones y el worker.
2. **Observabilidad completa.** Añadir OpenTelemetry para traces, métricas y correlación de requests; centralizar logs y medir latencia, errores 4xx/5xx, conflictos 409, tiempos de consultas y ejecución del worker.
3. **Procesamiento asíncrono.** Mover tareas masivas del worker, generación de reportes y notificaciones a una cola durable con reintentos, dead-letter queue e idempotencia.
4. **Caché selectiva y escalabilidad de lecturas.** Cachear catálogos estables como productos y configuraciones con invalidación por tenant; evaluar Redis si se despliegan varias instancias. No cachearía saldos o pagos sin una estrategia clara de invalidación.
5. **Endurecimiento de producción.** Secret manager, claves JWT rotadas, issuer/audience validados, CORS cerrado, rate limiting, políticas de refresh más robustas, revisión de todos los `IgnoreQueryFilters()`, migraciones ejecutadas como paso controlado del despliegue y un `docker-compose`/manifiesto versionado junto al backend.

## Checklist corto antes de la entrevista

- Poder explicar `CreditFlowDbContext.OnModelCreating`, `ApplyTenantRules` y `CurrentUserService` sin confundir tenant con rol.
- Recordar que `GlobalExceptionFilterAttribute` es filtro, no middleware.
- Nombrar una operación transaccional concreta: `PaymentService.RegisterPaymentAsync`.
- Nombrar un índice concreto: `{ TenantId, IdempotencyKey }` en pagos o `{ TenantId, DocumentNumber }` en clientes.
- Reconocer que no hay tests automatizados en esta solución y convertirlo en una mejora, no ocultarlo.
- No decir que existe `UnitOfWork`, CQRS, Strategy o Clean Architecture estricta: el código no contiene esas abstracciones como tales.
- No presentar la clave JWT placeholder, el password de seed vacío o CORS `*` como configuración de producción.
