using CreditFlow.BussinesLogic.Configurations.DependencyInjection;
using CreditFlow.BussinesLogic.Services.Abstract;
using CreditFlow.BussinesLogic.Services.Concrete;
using CreditFlow.Common.Helpers;
using CreditFlow.Domain.Entities.Auth;
using CreditFlow.DataAccess;
using CreditFlow.Filters;
using CreditFlow.Common.Constants;
using CreditFlow.Common.Models;
using CreditFlow.BussinesLogic.Workers;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi;
using Serilog;
using System.Security.Claims;
using System.Text;
using System.Threading.RateLimiting;

var builder = WebApplication.CreateBuilder(args);

// 1. Configurar Serilog leyendo desde appsettings.json
Log.Logger = new LoggerConfiguration()
    .ReadFrom.Configuration(builder.Configuration)
    .CreateLogger();

builder.Host.UseSerilog();

try
{
    Log.Information("Iniciando CreditFlow Web API...");

    var jwtKey = builder.Configuration["Jwt:Key"];
    if (string.IsNullOrWhiteSpace(jwtKey))
        throw new InvalidOperationException("Debe configurarse Jwt:Key en appsettings.json.");

    // 2. Controladores y Filtro Global de Excepciones
    builder.Services.AddControllers(options =>
    {
        options.Filters.Add<GlobalExceptionFilterAttribute>();
    }).AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.PropertyNamingPolicy = System.Text.Json.JsonNamingPolicy.CamelCase;
        options.JsonSerializerOptions.DictionaryKeyPolicy = System.Text.Json.JsonNamingPolicy.CamelCase;
    });
    builder.Services.AddMemoryCache();
    builder.Services.AddEndpointsApiExplorer();
    builder.Services.AddSwaggerGen(options =>
    {
        options.SwaggerDoc("v1", new OpenApiInfo
        {
            Title = "CreditFlow API",
            Version = "v1",
            Description = "API de gestión crediticia de CreditFlow."
        });
        options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
        {
            Name = "Authorization",
            Type = SecuritySchemeType.Http,
            Scheme = "bearer",
            BearerFormat = "JWT",
            In = ParameterLocation.Header,
            Description = "Introduzca el token JWT con el formato: Bearer {token}."
        });
        options.AddSecurityRequirement(document => new OpenApiSecurityRequirement
        {
            [new OpenApiSecuritySchemeReference("Bearer", document)] = []
        });
    });

    // 3. Inyección de Dependencias (Repositorios, Servicios, AutoMapper, DbContext)
    builder.Services.RegisterDependencies(builder.Configuration);
    builder.Services.AddScoped<IAuditService, AuditService>();
    builder.Services.AddHttpContextAccessor();
    builder.Services.AddHealthChecks()
        .AddSqlServer(
            builder.Configuration.GetConnectionString("DefaultConnection")
                ?? builder.Configuration.GetConnectionString("CreditFlow")
                ?? throw new InvalidOperationException("Debe configurarse ConnectionStrings:DefaultConnection."));
    builder.Services.AddHostedService<OverdueInstallmentWorker>();
    builder.Services.AddHostedService<BrokenPromiseWorker>();
    builder.Services.AddHostedService<NotificationDispatcherWorker>();

    // 4. Autenticación JWT
    var jwtIssuer = builder.Configuration["Jwt:Issuer"];
    var jwtAudience = builder.Configuration["Jwt:Audience"];
    builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
        .AddJwtBearer(options =>
        {
            options.TokenValidationParameters = new TokenValidationParameters
            {
                ValidateIssuerSigningKey = true,
                IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey)),
                ValidateIssuer = !string.IsNullOrWhiteSpace(jwtIssuer),
                ValidIssuer = jwtIssuer,
                ValidateAudience = !string.IsNullOrWhiteSpace(jwtAudience),
                ValidAudience = jwtAudience,
                ValidateLifetime = true,
                ClockSkew = TimeSpan.FromMinutes(1),
                RoleClaimType = ClaimTypes.Role,
                NameClaimType = ClaimTypes.Name
            };
            options.Events = new JwtBearerEvents
            {
                OnForbidden = async context =>
                {
                    context.Response.StatusCode = StatusCodes.Status403Forbidden;
                    context.Response.ContentType = "application/json";
                    await context.Response.WriteAsJsonAsync(new ErrorResponse
                    {
                        Code = "AUTH_FORBIDDEN",
                        Message = "No tienes permisos suficientes para realizar esta acción.",
                        StatusCode = StatusCodes.Status403Forbidden
                    });
                }
            };
        });

    builder.Services.AddAuthorization(options =>
    {
        // Backoffice SaaS (SuperAdmin): SOLO gestión de Empresas (Tenants) y Usuarios
        options.AddPolicy(SecurityPolicies.SuperAdminOnly, policy => policy.RequireRole(AppRoles.SuperAdmin));
        options.AddPolicy(SecurityPolicies.CanManageUsers, policy => policy.RequireRole(AppRoles.TenantAdmin, AppRoles.SuperAdmin));

        // Operación CreditFlow (exclusivo para roles de empresa; SuperAdmin no opera carteras ni cobranza)
        options.AddPolicy(SecurityPolicies.TenantAdminOnly, policy => policy.RequireRole(AppRoles.TenantAdmin));
        options.AddPolicy(SecurityPolicies.CanManageTeams, policy => policy.RequireRole(AppRoles.TenantAdmin, AppRoles.Supervisor));
        options.AddPolicy(SecurityPolicies.CanViewTeamPerformance, policy => policy.RequireRole(AppRoles.TenantAdmin, AppRoles.Supervisor, AppRoles.Analyst, AppRoles.Auditor));
        options.AddPolicy(SecurityPolicies.CanManagePortfolios, policy => policy.RequireRole(AppRoles.TenantAdmin, AppRoles.Supervisor));
        options.AddPolicy(SecurityPolicies.CanViewAllPortfolios, policy => policy.RequireRole(AppRoles.TenantAdmin, AppRoles.Supervisor, AppRoles.Analyst, AppRoles.Auditor));
        options.AddPolicy(SecurityPolicies.CanWorkAssignedPortfolio, policy => policy.RequireRole(AppRoles.TenantAdmin, AppRoles.Supervisor, AppRoles.Collector));
        options.AddPolicy(SecurityPolicies.CanManageCredits, policy => policy.RequireRole(AppRoles.TenantAdmin, AppRoles.Supervisor, AppRoles.Analyst));
        options.AddPolicy(SecurityPolicies.CanRegisterPayments, policy => policy.RequireRole(AppRoles.TenantAdmin, AppRoles.Supervisor, AppRoles.Analyst, AppRoles.Collector));
        options.AddPolicy(SecurityPolicies.CanManageCollections, policy => policy.RequireRole(AppRoles.TenantAdmin, AppRoles.Supervisor, AppRoles.Collector));
        options.AddPolicy(SecurityPolicies.CanViewReports, policy => policy.RequireRole(AppRoles.TenantAdmin, AppRoles.Supervisor, AppRoles.Analyst, AppRoles.Collector, AppRoles.Auditor));
        options.AddPolicy(SecurityPolicies.CanApproveOperations, policy => policy.RequireRole(AppRoles.TenantAdmin, AppRoles.Supervisor));
        options.AddPolicy(SecurityPolicies.CanManageCardSales, policy => policy.RequireRole(AppRoles.TenantAdmin, AppRoles.Supervisor, AppRoles.Collector));
        options.AddPolicy(SecurityPolicies.CanExportReports, policy => policy.RequireRole(AppRoles.TenantAdmin, AppRoles.Supervisor, AppRoles.Analyst, AppRoles.Auditor));
        options.AddPolicy(SecurityPolicies.CanManageWfm, policy => policy.RequireRole(AppRoles.TenantAdmin, AppRoles.Supervisor));
        options.AddPolicy(SecurityPolicies.CanViewAuditLogs, policy => policy.RequireRole(AppRoles.TenantAdmin, AppRoles.Supervisor, AppRoles.Auditor));
    });

    // 5. Rate Limiting para Auth y endpoints públicos
    builder.Services.AddRateLimiter(options =>
    {
        options.AddPolicy("AuthPolicy", httpContext =>
            RateLimitPartition.GetFixedWindowLimiter(
                httpContext.Connection.RemoteIpAddress?.ToString() ?? "anon",
                _ => new FixedWindowRateLimiterOptions
                {
                    PermitLimit = 10,
                    Window = TimeSpan.FromMinutes(1),
                    QueueLimit = 0
                }));

        options.AddPolicy("PublicPolicy", httpContext =>
            RateLimitPartition.GetFixedWindowLimiter(
                httpContext.Connection.RemoteIpAddress?.ToString() ?? "anon",
                _ => new FixedWindowRateLimiterOptions
                {
                    PermitLimit = 15,
                    Window = TimeSpan.FromMinutes(1),
                    QueueLimit = 0
                }));

        options.OnRejected = async (context, token) =>
        {
            context.HttpContext.Response.StatusCode = StatusCodes.Status429TooManyRequests;
            context.HttpContext.Response.ContentType = "application/json";
            await context.HttpContext.Response.WriteAsJsonAsync(new ErrorResponse
            {
                Code = "RATE_LIMIT_EXCEEDED",
                Message = "Demasiadas solicitudes. Intenta nuevamente en un minuto.",
                StatusCode = StatusCodes.Status429TooManyRequests
            }, token);
        };
    });

    builder.Services.Configure<ForwardedHeadersOptions>(options =>
    {
        options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
        options.KnownIPNetworks.Clear();
        options.KnownProxies.Clear();
    });

    // 6. CORS restringido en Producción o abierto en Desarrollo
    var allowedOriginsRaw = builder.Configuration["Cors:AllowedOrigins"];
    builder.Services.AddCors(o => o.AddPolicy("EveryOne", policy =>
    {
        if (!string.IsNullOrWhiteSpace(allowedOriginsRaw) && allowedOriginsRaw.Trim() != "*")
        {
            var origins = allowedOriginsRaw
                .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            policy.WithOrigins(origins)
                  .AllowAnyHeader()
                  .AllowAnyMethod();
        }
        else if (builder.Environment.IsDevelopment())
        {
            policy.AllowAnyOrigin()
                  .AllowAnyHeader()
                  .AllowAnyMethod();
        }
        else
        {
            policy.WithOrigins("https://creditflow.epena.dev")
                  .AllowAnyHeader()
                  .AllowAnyMethod();
        }
    }));

    var app = builder.Build();
    app.UseForwardedHeaders();

    if (app.Environment.IsDevelopment())
    {
        app.UseSwagger();
        app.UseSwaggerUI(options =>
        {
            options.SwaggerEndpoint("/swagger/v1/swagger.json", "CreditFlow API v1");
            options.RoutePrefix = "swagger";
        });
    }

    // 6.5 Garantizar tablas Enterprise V2 de forma idempotente en arranque
    try
    {
        using var schemaScope = app.Services.CreateScope();
        var dbCtx = schemaScope.ServiceProvider.GetRequiredService<CreditFlowDbContext>();
        await dbCtx.Database.ExecuteSqlRawAsync(@"
IF NOT EXISTS (SELECT * FROM sys.schemas WHERE name = 'security') EXEC('CREATE SCHEMA [security]');
IF NOT EXISTS (SELECT * FROM sys.schemas WHERE name = 'bpo') EXEC('CREATE SCHEMA [bpo]');
IF OBJECT_ID('security.PasswordResetTokens', 'U') IS NULL
    CREATE TABLE [security].[PasswordResetTokens] ([Id] INT IDENTITY(1,1) PRIMARY KEY, [UserId] INT NOT NULL, [TokenHash] NVARCHAR(128) NOT NULL, [ExpiresAt] DATETIME2 NOT NULL, [IsUsed] BIT NOT NULL DEFAULT 0, [UsedAt] DATETIME2 NULL, [CreationDate] DATETIME2 NOT NULL DEFAULT GETUTCDATE(), [ModificationDate] DATETIME2 NULL, [Active] BIT NOT NULL DEFAULT 1, [IsDeleted] BIT NOT NULL DEFAULT 0, [CreateBy] NVARCHAR(100) NULL, [ModifiedBy] NVARCHAR(100) NULL);
IF OBJECT_ID('bpo.CommissionSettlements', 'U') IS NULL
    CREATE TABLE [bpo].[CommissionSettlements] ([Id] INT IDENTITY(1,1) PRIMARY KEY, [TenantId] INT NOT NULL, [PeriodFrom] DATETIME2 NOT NULL, [PeriodTo] DATETIME2 NOT NULL, [Currency] NVARCHAR(10) NOT NULL DEFAULT 'DOP', [AgentCount] INT NOT NULL DEFAULT 0, [TotalRecovery] DECIMAL(18,2) NOT NULL DEFAULT 0, [TotalCommission] DECIMAL(18,2) NOT NULL DEFAULT 0, [TotalCardBonus] DECIMAL(18,2) NOT NULL DEFAULT 0, [TotalPayout] DECIMAL(18,2) NOT NULL DEFAULT 0, [ClosedByUserId] INT NOT NULL, [ClosedAt] DATETIME2 NOT NULL DEFAULT GETUTCDATE(), [SnapshotJson] NVARCHAR(MAX) NOT NULL DEFAULT '[]', [Notes] NVARCHAR(500) NULL, [CreationDate] DATETIME2 NOT NULL DEFAULT GETUTCDATE(), [ModificationDate] DATETIME2 NULL, [Active] BIT NOT NULL DEFAULT 1, [IsDeleted] BIT NOT NULL DEFAULT 0, [CreateBy] NVARCHAR(100) NULL, [ModifiedBy] NVARCHAR(100) NULL);
IF OBJECT_ID('bpo.LegalCases', 'U') IS NULL
    CREATE TABLE [bpo].[LegalCases] ([Id] INT IDENTITY(1,1) PRIMARY KEY, [TenantId] INT NOT NULL, [PortfolioAccountId] INT NOT NULL, [ClientId] INT NOT NULL, [CaseNumber] NVARCHAR(80) NOT NULL, [AssignedLawyer] NVARCHAR(150) NOT NULL, [CourtName] NVARCHAR(200) NULL, [Stage] NVARCHAR(40) NOT NULL DEFAULT 'Notice', [ClaimedAmount] DECIMAL(18,2) NOT NULL DEFAULT 0, [LegalFees] DECIMAL(18,2) NOT NULL DEFAULT 0, [OpenedAt] DATETIME2 NOT NULL DEFAULT GETUTCDATE(), [NextHearingAt] DATETIME2 NULL, [Notes] NVARCHAR(MAX) NULL, [CreationDate] DATETIME2 NOT NULL DEFAULT GETUTCDATE(), [ModificationDate] DATETIME2 NULL, [Active] BIT NOT NULL DEFAULT 1, [IsDeleted] BIT NOT NULL DEFAULT 0, [CreateBy] NVARCHAR(100) NULL, [ModifiedBy] NVARCHAR(100) NULL);
IF OBJECT_ID('bpo.ReassignmentRules', 'U') IS NULL
    CREATE TABLE [bpo].[ReassignmentRules] ([Id] INT IDENTITY(1,1) PRIMARY KEY, [TenantId] INT NOT NULL, [Name] NVARCHAR(150) NOT NULL, [StaleDaysThreshold] INT NOT NULL DEFAULT 7, [BrokenPromisesThreshold] INT NOT NULL DEFAULT 2, [ActionType] NVARCHAR(40) NOT NULL DEFAULT 'ReassignCollector', [IsEnabled] BIT NOT NULL DEFAULT 1, [Notes] NVARCHAR(500) NULL, [CreationDate] DATETIME2 NOT NULL DEFAULT GETUTCDATE(), [ModificationDate] DATETIME2 NULL, [Active] BIT NOT NULL DEFAULT 1, [IsDeleted] BIT NOT NULL DEFAULT 0, [CreateBy] NVARCHAR(100) NULL, [ModifiedBy] NVARCHAR(100) NULL);
IF NOT EXISTS (SELECT * FROM sys.schemas WHERE name = 'audit') EXEC('CREATE SCHEMA [audit]');
IF OBJECT_ID('audit.CrmAuditLogs', 'U') IS NULL
    CREATE TABLE [audit].[CrmAuditLogs] (
        [Id] INT IDENTITY(1,1) PRIMARY KEY,
        [TenantId] INT NOT NULL,
        [UserId] INT NULL,
        [UserName] NVARCHAR(150) NOT NULL DEFAULT '',
        [UserRole] NVARCHAR(60) NOT NULL DEFAULT '',
        [Module] NVARCHAR(60) NOT NULL DEFAULT '',
        [Action] NVARCHAR(80) NOT NULL DEFAULT '',
        [EntityType] NVARCHAR(80) NOT NULL DEFAULT '',
        [EntityId] NVARCHAR(80) NOT NULL DEFAULT '',
        [Summary] NVARCHAR(500) NOT NULL DEFAULT '',
        [OldValuesJson] NVARCHAR(MAX) NULL,
        [NewValuesJson] NVARCHAR(MAX) NULL,
        [IpAddress] NVARCHAR(64) NULL,
        [UserAgent] NVARCHAR(300) NULL,
        [CreatedAtUtc] DATETIME2 NOT NULL DEFAULT GETUTCDATE(),
        [CreationDate] DATETIME2 NOT NULL DEFAULT GETUTCDATE(),
        [ModificationDate] DATETIME2 NULL,
        [Active] BIT NOT NULL DEFAULT 1,
        [IsDeleted] BIT NOT NULL DEFAULT 0,
        [CreateBy] NVARCHAR(100) NULL,
        [ModifiedBy] NVARCHAR(100) NULL
    );
");

        // Garantizar rol Auditor y cuentas de prueba por rol en el tenant principal (idempotente)
        dbCtx.AllowCrossTenantOperations = true;
        var mainTenant = await dbCtx.Tenants.IgnoreQueryFilters().OrderBy(t => t.Id).FirstOrDefaultAsync();
        if (mainTenant != null)
        {
            if (!await dbCtx.Roles.IgnoreQueryFilters().AnyAsync(r => r.Name == AppRoles.Auditor))
            {
                dbCtx.Roles.Add(new Role { Name = AppRoles.Auditor, Description = "Auditor general de solo lectura", Active = true });
                await dbCtx.SaveChangesAsync();
            }

            var supRole = await dbCtx.Roles.IgnoreQueryFilters().FirstOrDefaultAsync(r => r.Name == AppRoles.Supervisor);
            var colRole = await dbCtx.Roles.IgnoreQueryFilters().FirstOrDefaultAsync(r => r.Name == AppRoles.Collector);
            var audRole = await dbCtx.Roles.IgnoreQueryFilters().FirstOrDefaultAsync(r => r.Name == AppRoles.Auditor);

            async Task EnsureDemoRoleUserAsync(string username, string fullName, string email, int? roleId, string password)
            {
                if (!roleId.HasValue) return;
                var existing = await dbCtx.Users.IgnoreQueryFilters().FirstOrDefaultAsync(u => u.Username == username);
                if (existing == null)
                {
                    dbCtx.Users.Add(new User
                    {
                        TenantId = mainTenant.Id,
                        Username = username,
                        FullName = fullName,
                        Email = email,
                        PasswordHash = PasswordHasher.Hash(password),
                        RoleId = roleId.Value,
                        AgentSpecialty = CreditFlow.Common.Enums.AgentSpecialty.Collection,
                        Active = true
                    });
                    await dbCtx.SaveChangesAsync();
                }
            }

            await EnsureDemoRoleUserAsync("supervisor.demo", "Supervisor Operaciones", "supervisor.demo@creditflow.local", supRole?.Id, "CreditFlow2026!");
            await EnsureDemoRoleUserAsync("agente.demo", "Agente Cobranza Demo", "agente.demo@creditflow.local", colRole?.Id, "CreditFlow2026!");
            await EnsureDemoRoleUserAsync("auditor.demo", "Auditor General Demo", "auditor.demo@creditflow.local", audRole?.Id, "CreditFlow2026!");

            // Asegurar que agente.demo tenga al menos 5 casos asignados si existen cuentas en el tenant
            var demoAgent = await dbCtx.Users.IgnoreQueryFilters().FirstOrDefaultAsync(u => u.Username == "agente.demo");
            if (demoAgent != null)
            {
                var assignedCount = await dbCtx.PortfolioAccounts.IgnoreQueryFilters()
                    .CountAsync(a => a.TenantId == mainTenant.Id && a.AssignedCollectorId == demoAgent.Id && !a.IsDeleted);
                if (assignedCount == 0)
                {
                    var sampleAccounts = await dbCtx.PortfolioAccounts.IgnoreQueryFilters()
                        .Where(a => a.TenantId == mainTenant.Id && !a.IsDeleted)
                        .OrderBy(a => a.AssignedCollectorId.HasValue)
                        .ThenByDescending(a => a.TotalDebt)
                        .Take(5)
                        .ToListAsync();
                    foreach (var acc in sampleAccounts)
                    {
                        acc.AssignedCollectorId = demoAgent.Id;
                        acc.AssignedAt = DateTime.UtcNow;
                    }
                    if (sampleAccounts.Count > 0) await dbCtx.SaveChangesAsync();
                }
            }
        }
    }
    catch (Exception ex)
    {
        Log.Warning(ex, "No se pudo verificar esquema Enterprise V2 al iniciar.");
    }

    // 7. Seeder inicial de Roles y Usuario Admin (deshabilitado en producción salvo opt-in explícito)
    if (builder.Configuration.GetValue<bool>("Seed:Enabled") &&
        (app.Environment.IsDevelopment() || builder.Configuration.GetValue<bool>("Seed:AllowInProduction")))
    {
        using var scope = app.Services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<CreditFlowDbContext>();
        await DatabaseSeeder.SeedAsync(context, builder.Configuration["Seed:AdminPassword"]);
    }

    // 8. Pipeline HTTP
    app.MapHealthChecks("/health");
    app.MapHealthChecks("/hc");
    app.MapGet("/", () => Results.Ok(new { service = "CreditFlow API", status = "ok" }));

    app.UseSerilogRequestLogging();
    app.UseHttpsRedirection();
    app.UseCors("EveryOne");
    app.UseRateLimiter();
    app.UseAuthentication();
    app.UseAuthorization();
    app.MapControllers();

    app.Run();
}
catch (Exception ex)
{
    Log.Fatal(ex, "CreditFlow API falló inesperadamente al iniciar.");
    var startupError = $"{DateTime.UtcNow:O}{Environment.NewLine}{ex}{Environment.NewLine}{Environment.NewLine}";
    try
    {
        File.AppendAllText(Path.Combine(AppContext.BaseDirectory, "startup-error.log"), startupError);
    }
    catch
    {
        // Preserve the original startup exception if the application directory is not writable.
    }

    Console.Error.WriteLine($"CreditFlow startup failure: {ex}");
    throw;
}
finally
{
    Log.CloseAndFlush();
}