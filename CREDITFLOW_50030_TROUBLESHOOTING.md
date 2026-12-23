# Diagnóstico de HTTP 500.30 en CreditFlow

## Estado actual

El proyecto `CreditFlow` compila correctamente en .NET 10. El error `HTTP Error 500.30 - ASP.NET Core app failed to start` ocurre durante el startup, antes de atender solicitudes.

## Causa más probable

Durante el inicio, `Program.cs` ejecuta el seeder cuando `Seed:Enabled=true`:

```csharp
await DatabaseSeeder.SeedAsync(context, builder.Configuration["Seed:AdminPassword"]);
```

El seeder ejecuta:

```csharp
await context.Database.MigrateAsync(cancellationToken);
```

El snapshot EF actual no contiene las entidades nuevas de carteras, equipos y metas (`PortfolioBatch`, `PortfolioAccount`, `PortfolioAccountAction`, `CollectorTeam`, `CollectorGoal` y `User.TeamId`). Además, la migración correspondiente no pudo generarse de forma verificable con el CLI EF del entorno actual. Si la base publicada no tiene esas tablas/columnas, `MigrateAsync` puede fallar y provocar 500.30.

## Cambio aplicado

El bloque de startup ahora:

- Registra la excepción completa en `startup-error.log` junto al ensamblado publicado.
- La imprime en stderr.
- La vuelve a lanzar para que IIS no oculte el stack trace.

Después de publicar nuevamente, revisar:

```text
<directorio-publicado>\startup-error.log
```

El App Pool debe tener permisos de escritura sobre ese directorio durante el diagnóstico.

## Pasos recomendados en IIS

1. Publicar nuevamente el proyecto después del cambio de `Program.cs`.
2. Confirmar que el App Pool utiliza **No Managed Code**.
3. Confirmar que el Hosting Bundle de ASP.NET Core compatible con .NET 10 está instalado.
4. Revisar el Event Viewer de Windows:
   - Windows Logs
   - Application
   - Source: `IIS AspNetCore Module V2` o `.NET Runtime`
5. Revisar `startup-error.log`.
6. Confirmar que la cadena de conexión apunta a una instancia SQL Server accesible desde IIS.
7. Confirmar permisos de lectura de configuración y acceso de red a SQL Server.

## Base de datos y migraciones

No ejecutar `database update` a ciegas. Primero debe generarse y revisarse una migración que contenga como mínimo:

- Tabla `portfolios.PortfolioBatches`.
- Tabla `portfolios.PortfolioAccounts`.
- Tabla `portfolios.PortfolioMappingTemplates`.
- Tabla `collections.PortfolioAccountActions`.
- Tabla `portfolios.CollectorTeams`.
- Tabla `collections.CollectorGoals`.
- Columna `TeamId` en `auth.Users`.
- Claves foráneas, índices tenant-scoped y restricciones configuradas en EF.

Comandos recomendados desde una terminal con salida visible:

```powershell
dotnet tool update --global dotnet-ef --version 10.0.12

dotnet ef migrations add AddPortfolioOperationalSlices `
  --project CreditFlow.DataAccess\CreditFlow.DataAccess.csproj `
  --startup-project CreditFlow\CreditFlow.csproj `
  --output-dir Migrations `
  --verbose

dotnet ef migrations list `
  --project CreditFlow.DataAccess\CreditFlow.DataAccess.csproj `
  --startup-project CreditFlow\CreditFlow.csproj
```

Revisar el archivo generado y el snapshot antes de aplicar:

```powershell
dotnet ef database update `
  --project CreditFlow.DataAccess\CreditFlow.DataAccess.csproj `
  --startup-project CreditFlow\CreditFlow.csproj
```

## Aislamiento temporal del seeder

Para comprobar si la falla está en conexión/migración/seeder, usar temporalmente una variable de entorno en el entorno de diagnóstico:

```text
Seed__Enabled=false
```

Si la aplicación inicia con el seeder deshabilitado, la causa está en `MigrateAsync` o en la lógica de `DatabaseSeeder`. No debe dejarse deshabilitado permanentemente en producción sin ejecutar las migraciones manualmente.

## Configuración requerida

El proceso necesita:

```json
{
  "ConnectionStrings": {
	"DefaultConnection": "..."
  },
  "Jwt": {
	"Key": "una-clave-secreta-larga-y-segura",
	"ExpirationMinutes": 60
  }
}
```

En producción, reemplazar la clave JWT de desarrollo y configurar la conexión mediante variables de entorno o secretos del servidor.
