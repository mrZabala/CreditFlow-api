# Corrección de `PendingModelChangesWarning`

## Causa

El modelo actual de `CreditFlowDbContext` incluía cambios que no estaban en el snapshot de EF Core:

- `User.TeamId`.
- `CollectorTeam`.
- `CollectorGoal`.
- `PortfolioBatch`.
- `PortfolioAccount`.
- `PortfolioMappingTemplate`.
- `PortfolioAccountAction`.

Además, el comando de EF usaba el proyecto Web como startup y ejecutaba el seeder durante el diseño. Eso hacía que `DatabaseSeeder.SeedAsync()` llamara `MigrateAsync()` antes de que EF generara la nueva migración.

## Cambios realizados

- Se agregó `CreditFlowDbContextFactory` para que EF Core pueda construir el contexto sin ejecutar `Program.cs` ni el seeder.
- Se conservó la migración completa:

```text
CreditFlow.DataAccess/Migrations/20261215025901_AddPortfoliosTeamsAndGoals.cs
CreditFlow.DataAccess/Migrations/20261215025901_AddPortfoliosTeamsAndGoals.Designer.cs
```

- Se eliminó el duplicado que causaba errores de compilación:

```text
20261215025920_AddPortfoliosTeamsAndGoals.cs
20261215025920_AddPortfoliosTeamsAndGoals.Designer.cs
```

- El snapshot ya contiene el modelo nuevo.
- El build completo pasa correctamente.

## Aplicar la migración

Desde Package Manager Console de Visual Studio:

```powershell
Update-Database -Project CreditFlow.DataAccess -StartupProject CreditFlow
```

Desde una terminal PowerShell en la raíz:

```powershell
dotnet ef database update `
  --project CreditFlow.DataAccess\CreditFlow.DataAccess.csproj `
  --startup-project CreditFlow\CreditFlow.csproj `
  --verbose
```

La conexión usada por defecto es:

```text
Server=(localdb)\MSSQLLocalDB;Database=CreditFlow;Trusted_Connection=True;TrustServerCertificate=True;MultipleActiveResultSets=True
```

Si la base está en otro servidor, configurar antes:

```powershell
$env:CREDITFLOW_CONNECTION_STRING="Server=...;Database=CreditFlow;Trusted_Connection=True;TrustServerCertificate=True;"
```

## Validación posterior

1. Ejecutar `Update-Database` o `dotnet ef database update`.
2. Confirmar que `__EFMigrationsHistory` contiene:

```text
20261215025901_AddPortfoliosTeamsAndGoals
```

3. Confirmar la existencia de:
   - `auth.Users.TeamId`
   - `portfolios.CollectorTeams`
   - `collections.CollectorGoals`
   - `portfolios.PortfolioBatches`
   - `portfolios.PortfolioAccounts`
   - `portfolios.PortfolioMappingTemplates`
   - `collections.PortfolioAccountActions`
4. Iniciar nuevamente la API.
5. Confirmar que `MigrateAsync()` ya no lanza `PendingModelChangesWarning`.

## Nota

El terminal integrado utilizado durante la validación no devolvió salida ni código de retorno verificable para `dotnet ef database update`. Por esa razón no se afirma que la base haya sido actualizada automáticamente. La migración está corregida y lista para ejecutarse desde Visual Studio o una terminal externa con salida visible.
