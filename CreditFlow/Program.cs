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

        options.AddPolicy(SecurityPolicies.SuperAdminOnly, policy => policy.RequireRole(AppRoles.SuperAdmin));
        options.AddPolicy(SecurityPolicies.CanManageUsers, policy => policy.RequireRole(AppRoles.TenantAdmin, AppRoles.Supervisor, AppRoles.SuperAdmin));

        options.AddPolicy(SecurityPolicies.TenantAdminOnly, policy => policy.RequireRole(AppRoles.TenantAdmin));
        options.AddPolicy(SecurityPolicies.CanManageTeams, policy => policy.RequireRole(AppRoles.TenantAdmin, AppRoles.Supervisor));
        options.AddPolicy(SecurityPolicies.CanViewTeamPerformance, policy => policy.RequireRole(AppRoles.TenantAdmin, AppRoles.Supervisor));
        options.AddPolicy(SecurityPolicies.CanManagePortfolios, policy => policy.RequireRole(AppRoles.TenantAdmin, AppRoles.Supervisor));
        options.AddPolicy(SecurityPolicies.CanViewAllPortfolios, policy => policy.RequireRole(AppRoles.TenantAdmin, AppRoles.Supervisor));
        options.AddPolicy(SecurityPolicies.CanWorkAssignedPortfolio, policy => policy.RequireRole(AppRoles.TenantAdmin, AppRoles.Supervisor, AppRoles.Collector));
        options.AddPolicy(SecurityPolicies.CanManageCredits, policy => policy.RequireRole(AppRoles.TenantAdmin, AppRoles.Supervisor));
        options.AddPolicy(SecurityPolicies.CanRegisterPayments, policy => policy.RequireRole(AppRoles.TenantAdmin, AppRoles.Supervisor, AppRoles.Collector));
        options.AddPolicy(SecurityPolicies.CanManageCollections, policy => policy.RequireRole(AppRoles.TenantAdmin, AppRoles.Supervisor, AppRoles.Collector));
        options.AddPolicy(SecurityPolicies.CanViewReports, policy => policy.RequireRole(AppRoles.TenantAdmin, AppRoles.Supervisor, AppRoles.Collector));
        options.AddPolicy(SecurityPolicies.CanApproveOperations, policy => policy.RequireRole(AppRoles.TenantAdmin, AppRoles.Supervisor));
        options.AddPolicy(SecurityPolicies.CanManageCardSales, policy => policy.RequireRole(AppRoles.TenantAdmin, AppRoles.Supervisor, AppRoles.Collector));
        options.AddPolicy(SecurityPolicies.CanExportReports, policy => policy.RequireRole(AppRoles.TenantAdmin, AppRoles.Supervisor));
        options.AddPolicy(SecurityPolicies.CanManageWfm, policy => policy.RequireRole(AppRoles.TenantAdmin, AppRoles.Supervisor));
        options.AddPolicy(SecurityPolicies.CanViewAuditLogs, policy => policy.RequireRole(AppRoles.TenantAdmin, AppRoles.Supervisor));
    });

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

        dbCtx.AllowCrossTenantOperations = true;
        var mainTenant = await dbCtx.Tenants.IgnoreQueryFilters().OrderBy(t => t.Id).FirstOrDefaultAsync();
        if (mainTenant != null)
        {
            var deprecatedRoles = await dbCtx.Roles.IgnoreQueryFilters()
                .Where(r => r.Name == AppRoles.Analyst || r.Name == AppRoles.Auditor)
                .ToListAsync();
            foreach (var dr in deprecatedRoles) dr.Active = false;
            var oldAuditorUser = await dbCtx.Users.IgnoreQueryFilters()
                .FirstOrDefaultAsync(u => u.Username == "auditor.demo");
            if (oldAuditorUser != null) oldAuditorUser.Active = false;
            if (deprecatedRoles.Count > 0 || oldAuditorUser != null)
                await dbCtx.SaveChangesAsync();

            var supRole = await dbCtx.Roles.IgnoreQueryFilters().FirstOrDefaultAsync(r => r.Name == AppRoles.Supervisor);
            var colRole = await dbCtx.Roles.IgnoreQueryFilters().FirstOrDefaultAsync(r => r.Name == AppRoles.Collector);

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

            var demoSupervisor = await dbCtx.Users.IgnoreQueryFilters().FirstOrDefaultAsync(u => u.Username == "supervisor.demo");
            var demoAgent = await dbCtx.Users.IgnoreQueryFilters().FirstOrDefaultAsync(u => u.Username == "agente.demo");

            var hasTemplates = await dbCtx.ContactTemplates.IgnoreQueryFilters()
                .AnyAsync(t => t.TenantId == mainTenant.Id && !t.IsDeleted);
            if (!hasTemplates)
            {
                dbCtx.ContactTemplates.AddRange(
                    new CreditFlow.Domain.Entities.ContactTemplate
                    {
                        TenantId = mainTenant.Id,
                        Name = "Recordatorio amable por WhatsApp",
                        Channel = CreditFlow.Common.Enums.ContactTemplateChannel.WhatsApp,
                        Scope = CreditFlow.Common.Enums.DispositionScope.Collection,
                        Body = "Hola {{cliente}}, le contactamos respecto a su cuenta {{cuenta}} con {{banco}}. Presenta un saldo pendiente de RD${{saldo}} ({{dias_atraso}} días de atraso). Puede pagar en línea aquí: {{enlace_pago}}",
                        Active = true
                    },
                    new CreditFlow.Domain.Entities.ContactTemplate
                    {
                        TenantId = mainTenant.Id,
                        Name = "Aviso de promesa vencida por WhatsApp",
                        Channel = CreditFlow.Common.Enums.ContactTemplateChannel.WhatsApp,
                        Scope = CreditFlow.Common.Enums.DispositionScope.Collection,
                        Body = "Estimado(a) {{cliente}}, notamos que su compromiso de pago para la cuenta {{cuenta}} de {{banco}} venció. Contáctenos hoy para mantener su acuerdo vigente o realice su pago aquí: {{enlace_pago}}",
                        Active = true
                    },
                    new CreditFlow.Domain.Entities.ContactTemplate
                    {
                        TenantId = mainTenant.Id,
                        Name = "Propuesta de acuerdo por Correo",
                        Channel = CreditFlow.Common.Enums.ContactTemplateChannel.Email,
                        Scope = CreditFlow.Common.Enums.DispositionScope.Collection,
                        Subject = "Opciones de acuerdo para su cuenta {{cuenta}} - {{banco}}",
                        Body = "Estimado(a) {{cliente}},\n\nLe escribimos con relación a su cuenta {{cuenta}} en {{banco}} con saldo pendiente de RD${{saldo}}.\nTenemos opciones flexibles para regularizar su balance hoy mismo.\nEnlace de pago seguro: {{enlace_pago}}\n\nQuedamos a su orden.",
                        Active = true
                    }
                );
                await dbCtx.SaveChangesAsync();
            }

            if (demoAgent != null && demoSupervisor != null)
            {
                var hasDemoBatchBhd = await dbCtx.PortfolioBatches.IgnoreQueryFilters()
                    .AnyAsync(b => b.TenantId == mainTenant.Id && b.BatchCode == "DEMO-BHD-2026");

                if (!hasDemoBatchBhd)
                {
                    var batchPop = await dbCtx.PortfolioBatches.IgnoreQueryFilters()
                        .FirstOrDefaultAsync(b => b.TenantId == mainTenant.Id && b.BatchCode == "DEMO-POP-2026");
                    if (batchPop == null)
                    {
                        batchPop = new CreditFlow.Domain.Entities.PortfolioBatch
                        {
                            TenantId = mainTenant.Id,
                            BatchCode = "DEMO-POP-2026",
                            Name = "Tarjetas de Crédito — Banco Popular",
                            SourceEntity = "Banco Popular Dominicano",
                            Currency = "DOP",
                            CollectionType = CreditFlow.Common.Enums.PortfolioCollectionType.CreditCardRecovery,
                            FileName = "cartera-popular-demo.xlsx",
                            FileType = "xlsx",
                            TotalRecords = 4,
                            ValidRecords = 4,
                            CreatedRecords = 4,
                            TotalDebtAmount = 295500m,
                            Status = CreditFlow.Common.Enums.PortfolioBatchStatus.InProgress,
                            ImportedBy = "supervisor.demo",
                            Active = true
                        };
                        dbCtx.PortfolioBatches.Add(batchPop);
                        await dbCtx.SaveChangesAsync();
                    }

                    var batchBhd = new CreditFlow.Domain.Entities.PortfolioBatch
                    {
                        TenantId = mainTenant.Id,
                        BatchCode = "DEMO-BHD-2026",
                        Name = "Préstamos Personales — Banco BHD",
                        SourceEntity = "Banco BHD",
                        Currency = "DOP",
                        CollectionType = CreditFlow.Common.Enums.PortfolioCollectionType.PersonalLoans,
                        FileName = "cartera-bhd-demo.xlsx",
                        FileType = "xlsx",
                        TotalRecords = 4,
                        ValidRecords = 4,
                        CreatedRecords = 4,
                        TotalDebtAmount = 418000m,
                        Status = CreditFlow.Common.Enums.PortfolioBatchStatus.InProgress,
                        ImportedBy = "supervisor.demo",
                        Active = true
                    };
                    dbCtx.PortfolioBatches.Add(batchBhd);
                    await dbCtx.SaveChangesAsync();

                    async Task<CreditFlow.Domain.Entities.Client> EnsureDemoClientAsync(string doc, string name, string phone, string email)
                    {
                        var c = await dbCtx.Clients.IgnoreQueryFilters()
                            .FirstOrDefaultAsync(x => x.TenantId == mainTenant.Id && x.DocumentNumber == doc && !x.IsDeleted);
                        if (c == null)
                        {
                            c = new CreditFlow.Domain.Entities.Client
                            {
                                TenantId = mainTenant.Id,
                                DocumentNumber = doc,
                                FullName = name,
                                Phone = phone,
                                Email = email,
                                Address = "Santo Domingo, República Dominicana",
                                MonthlyIncome = 65000m,
                                CreditLimit = 150000m,
                                RiskLevel = CreditFlow.Common.Enums.RiskLevel.Medium,
                                Active = true
                            };
                            dbCtx.Clients.Add(c);
                            await dbCtx.SaveChangesAsync();
                        }
                        return c;
                    }

                    var cMaria = await EnsureDemoClientAsync("001-1489203-7", "María Altagracia Pérez", "8095551021", "maria.perez@correo.do");
                    var cCarlos = await EnsureDemoClientAsync("001-0934812-4", "Carlos Manuel Rodríguez", "8095552044", "carlos.rodriguez@correo.do");
                    var cLuis = await EnsureDemoClientAsync("031-0458912-9", "Luis Alberto Santana", "8295553098", "luis.santana@correo.do");
                    var cAna = await EnsureDemoClientAsync("402-2287145-1", "Ana Carolina Mejía", "8495554112", "ana.mejia@correo.do");
                    var cJose = await EnsureDemoClientAsync("001-1765234-2", "José Ramón Castillo", "8095555230", "jose.castillo@correo.do");

                    var now = DateTime.UtcNow;
                    var demoAccounts = new[]
                    {
                        new CreditFlow.Domain.Entities.PortfolioAccount
                        {
                            TenantId = mainTenant.Id, PortfolioBatchId = batchPop.Id, ClientId = cMaria.Id,
                            ExternalAccountNumber = "TC-4532-8810", DocumentNumber = cMaria.DocumentNumber, DebtorName = cMaria.FullName,
                            Phone = cMaria.Phone, Email = cMaria.Email, ProductName = "Tarjeta Visa Clásica",
                            PrincipalBalance = 52000m, InterestBalance = 8500m, LateFeeBalance = 4000m, TotalDebt = 64500m, PaidAmount = 15000m,
                            DaysPastDue = 45, Status = CreditFlow.Common.Enums.PortfolioAccountStatus.PromiseToPay,
                            AssignedCollectorId = demoAgent.Id, AssignedAt = now.AddDays(-5),
                            NextPromiseDate = now.Date.AddHours(17), NextPromiseAmount = 12000m,
                            NextCallbackDate = now.Date.AddHours(15), Active = true
                        },
                        new CreditFlow.Domain.Entities.PortfolioAccount
                        {
                            TenantId = mainTenant.Id, PortfolioBatchId = batchPop.Id, ClientId = cCarlos.Id,
                            ExternalAccountNumber = "TC-5412-3304", DocumentNumber = cCarlos.DocumentNumber, DebtorName = cCarlos.FullName,
                            Phone = cCarlos.Phone, Email = cCarlos.Email, ProductName = "Tarjeta Mastercard Gold",
                            PrincipalBalance = 78000m, InterestBalance = 14000m, LateFeeBalance = 6000m, TotalDebt = 98000m, PaidAmount = 0m,
                            DaysPastDue = 95, Status = CreditFlow.Common.Enums.PortfolioAccountStatus.PromiseToPay,
                            AssignedCollectorId = demoAgent.Id, AssignedAt = now.AddDays(-10),
                            NextPromiseDate = now.Date.AddDays(-3), NextPromiseAmount = 25000m,
                            NextCallbackDate = now.Date.AddHours(14), Active = true
                        },
                        new CreditFlow.Domain.Entities.PortfolioAccount
                        {
                            TenantId = mainTenant.Id, PortfolioBatchId = batchPop.Id, ClientId = cLuis.Id,
                            ExternalAccountNumber = "TC-4111-7729", DocumentNumber = cLuis.DocumentNumber, DebtorName = cLuis.FullName,
                            Phone = cLuis.Phone, Email = cLuis.Email, ProductName = "Tarjeta Visa Platinum",
                            PrincipalBalance = 110000m, InterestBalance = 16000m, LateFeeBalance = 7000m, TotalDebt = 133000m, PaidAmount = 20000m,
                            DaysPastDue = 135, Status = CreditFlow.Common.Enums.PortfolioAccountStatus.Contacted,
                            AssignedCollectorId = demoAgent.Id, AssignedAt = now.AddDays(-12), Active = true
                        },
                        new CreditFlow.Domain.Entities.PortfolioAccount
                        {
                            TenantId = mainTenant.Id, PortfolioBatchId = batchBhd.Id, ClientId = cMaria.Id,
                            ExternalAccountNumber = "PR-9021-4410", DocumentNumber = cMaria.DocumentNumber, DebtorName = cMaria.FullName,
                            Phone = cMaria.Phone, Email = cMaria.Email, ProductName = "Préstamo Personal Consumo",
                            PrincipalBalance = 115000m, InterestBalance = 18000m, LateFeeBalance = 5000m, TotalDebt = 138000m, PaidAmount = 30000m,
                            DaysPastDue = 25, Status = CreditFlow.Common.Enums.PortfolioAccountStatus.Contacted,
                            AssignedCollectorId = demoSupervisor.Id, AssignedAt = now.AddDays(-4), Active = true
                        },
                        new CreditFlow.Domain.Entities.PortfolioAccount
                        {
                            TenantId = mainTenant.Id, PortfolioBatchId = batchBhd.Id, ClientId = cAna.Id,
                            ExternalAccountNumber = "PR-8840-1129", DocumentNumber = cAna.DocumentNumber, DebtorName = cAna.FullName,
                            Phone = cAna.Phone, Email = cAna.Email, ProductName = "Préstamo Vehículo",
                            PrincipalBalance = 140000m, InterestBalance = 22000m, LateFeeBalance = 8000m, TotalDebt = 170000m, PaidAmount = 45000m,
                            DaysPastDue = 72, Status = CreditFlow.Common.Enums.PortfolioAccountStatus.PaymentAgreement,
                            AssignedCollectorId = demoAgent.Id, AssignedAt = now.AddDays(-7),
                            NextCallbackDate = now.Date.AddHours(16), Active = true
                        },
                        new CreditFlow.Domain.Entities.PortfolioAccount
                        {
                            TenantId = mainTenant.Id, PortfolioBatchId = batchBhd.Id, ClientId = cJose.Id,
                            ExternalAccountNumber = "PR-7715-6601", DocumentNumber = cJose.DocumentNumber, DebtorName = cJose.FullName,
                            Phone = cJose.Phone, Email = cJose.Email, ProductName = "Préstamo Personal",
                            PrincipalBalance = 92000m, InterestBalance = 12000m, LateFeeBalance = 6000m, TotalDebt = 110000m, PaidAmount = 0m,
                            DaysPastDue = 148, Status = CreditFlow.Common.Enums.PortfolioAccountStatus.Pending,
                            AssignedCollectorId = demoAgent.Id, AssignedAt = now.AddDays(-9), Active = true
                        }
                    };
                    dbCtx.PortfolioAccounts.AddRange(demoAccounts);
                    await dbCtx.SaveChangesAsync();

                    dbCtx.PortfolioAccountActions.AddRange(
                        new CreditFlow.Domain.Entities.PortfolioAccountAction
                        {
                            TenantId = mainTenant.Id, PortfolioAccountId = demoAccounts[3].Id,
                            ActionDate = now.AddMinutes(-35), Channel = CreditFlow.Common.Enums.CollectionChannel.Call,
                            Outcome = CreditFlow.Common.Enums.CollectionOutcome.PromiseToPay,
                            ResultingStatus = CreditFlow.Common.Enums.PortfolioAccountStatus.Contacted,
                            PhoneUsed = cMaria.Phone, Notes = "Cliente confirmó que abonará esta semana en su préstamo BHD.",
                            CreatedByUserId = demoSupervisor.Id, Active = true
                        },
                        new CreditFlow.Domain.Entities.PortfolioAccountAction
                        {
                            TenantId = mainTenant.Id, PortfolioAccountId = demoAccounts[0].Id,
                            ActionDate = now.AddHours(-2), Channel = CreditFlow.Common.Enums.CollectionChannel.WhatsApp,
                            Outcome = CreditFlow.Common.Enums.CollectionOutcome.PromiseToPay,
                            ResultingStatus = CreditFlow.Common.Enums.PortfolioAccountStatus.PromiseToPay,
                            PhoneUsed = cMaria.Phone, PromiseDate = now.Date.AddHours(17), PromisedAmount = 12000m,
                            Notes = "Se envió enlace de pago por WhatsApp y confirmó pago para hoy.",
                            CreatedByUserId = demoAgent.Id, Active = true
                        }
                    );

                    dbCtx.PortfolioAccountPayments.AddRange(
                        new CreditFlow.Domain.Entities.PortfolioAccountPayment
                        {
                            TenantId = mainTenant.Id, PortfolioAccountId = demoAccounts[0].Id,
                            ReceiptNumber = "REC-DEMO-001",
                            Amount = 15000m, PaymentMethod = CreditFlow.Common.Enums.PaymentMethod.Transfer,
                            PaymentDate = now.AddDays(-3), ReferenceNumber = "TRF-POP-88210",
                            ReconciliationStatus = CreditFlow.Common.Enums.PaymentReconciliationStatus.Reconciled,
                            CreatedByUserId = demoAgent.Id, ApprovedByUserId = demoSupervisor.Id,
                            ApprovedAt = now.AddDays(-2), Notes = "Abono confirmado en estado bancario.", Active = true
                        },
                        new CreditFlow.Domain.Entities.PortfolioAccountPayment
                        {
                            TenantId = mainTenant.Id, PortfolioAccountId = demoAccounts[4].Id,
                            ReceiptNumber = "REC-DEMO-002",
                            Amount = 45000m, PaymentMethod = CreditFlow.Common.Enums.PaymentMethod.Deposit,
                            PaymentDate = now.AddDays(-4), ReferenceNumber = "DEP-BHD-54109",
                            ReconciliationStatus = CreditFlow.Common.Enums.PaymentReconciliationStatus.Reconciled,
                            CreatedByUserId = demoAgent.Id, ApprovedByUserId = demoSupervisor.Id,
                            ApprovedAt = now.AddDays(-3), Notes = "Inicial de acuerdo de pago conciliado.", Active = true
                        }
                    );
                    await dbCtx.SaveChangesAsync();
                }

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

    if (builder.Configuration.GetValue<bool>("Seed:Enabled") &&
        (app.Environment.IsDevelopment() || builder.Configuration.GetValue<bool>("Seed:AllowInProduction")))
    {
        using var scope = app.Services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<CreditFlowDbContext>();
        await DatabaseSeeder.SeedAsync(context, builder.Configuration["Seed:AdminPassword"]);
    }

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

    }

    Console.Error.WriteLine($"CreditFlow startup failure: {ex}");
    throw;
}
finally
{
    Log.CloseAndFlush();
}
