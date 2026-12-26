using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using CreditFlow.Common.Helpers;
using CreditFlow.Common.Constants;
using CreditFlow.Domain.Entities;
using CreditFlow.Domain.Entities.Auth;
using Microsoft.EntityFrameworkCore;

namespace CreditFlow.DataAccess
{
    public static class DatabaseSeeder
    {
        public static async Task SeedAsync(CreditFlowDbContext context, string adminPassword, CancellationToken cancellationToken = default)
        {
            // Production databases must be upgraded through EF migrations.
            // EnsureCreated bypasses the migrations history and can leave an
            // existing database inconsistent with the application model.
            await context.Database.MigrateAsync(cancellationToken);
            context.AllowCrossTenantOperations = true;

            var tenant = await context.Tenants.IgnoreQueryFilters().FirstOrDefaultAsync(x => x.TaxId == "LEGACY-CREDITFLOW", cancellationToken);
            if (tenant == null)
            {
                tenant = new Tenant
                {
                    Name = "CreditFlow Legacy",
                    TaxId = "LEGACY-CREDITFLOW",
                    Email = "admin@creditflow.local",
                    SubscriptionPlan = "Enterprise",
                    MaxUsers = 100,
                    IsActive = true,
                    Active = true
                };
                context.Tenants.Add(tenant);
                await context.SaveChangesAsync(cancellationToken);
            }

            var tenantAdminRole = await context.Roles.IgnoreQueryFilters().FirstOrDefaultAsync(x => x.Name == AppRoles.TenantAdmin, cancellationToken);
            var oldAdminRole = await context.Roles.IgnoreQueryFilters().FirstOrDefaultAsync(x => x.Name == "Admin", cancellationToken);
            if (tenantAdminRole == null && oldAdminRole != null)
            {
                oldAdminRole.Name = AppRoles.TenantAdmin;
                tenantAdminRole = oldAdminRole;
            }
            tenantAdminRole ??= new Role { Name = AppRoles.TenantAdmin, Description = "Administrador de empresa" };
            if (tenantAdminRole.Id == 0) context.Roles.Add(tenantAdminRole);
            foreach (var roleName in new[] { AppRoles.SuperAdmin, AppRoles.Supervisor, AppRoles.Analyst, AppRoles.Collector })
            {
                if (!await context.Roles.IgnoreQueryFilters().AnyAsync(x => x.Name == roleName, cancellationToken))
                    context.Roles.Add(new Role { Name = roleName, Description = $"Rol {roleName} de CreditFlow BPO" });
            }
            await context.SaveChangesAsync(cancellationToken);

            var users = await context.Users.IgnoreQueryFilters().ToListAsync(cancellationToken);
            foreach (var user in users)
            {
                if (user.TenantId == 0) user.TenantId = tenant.Id;
                if (oldAdminRole != null && user.RoleId == oldAdminRole.Id) user.RoleId = tenantAdminRole.Id;
            }
            foreach (var entity in await context.Clients.IgnoreQueryFilters().Where(x => x.TenantId == 0).ToListAsync(cancellationToken)) entity.TenantId = tenant.Id;
            foreach (var entity in await context.LoanProducts.IgnoreQueryFilters().Where(x => x.TenantId == 0).ToListAsync(cancellationToken)) entity.TenantId = tenant.Id;
            foreach (var entity in await context.Loans.IgnoreQueryFilters().Where(x => x.TenantId == 0).ToListAsync(cancellationToken)) entity.TenantId = tenant.Id;
            foreach (var entity in await context.Installments.IgnoreQueryFilters().Where(x => x.TenantId == 0).ToListAsync(cancellationToken)) entity.TenantId = tenant.Id;
            foreach (var entity in await context.Payments.IgnoreQueryFilters().Where(x => x.TenantId == 0).ToListAsync(cancellationToken)) entity.TenantId = tenant.Id;
            foreach (var entity in await context.PaymentAllocations.IgnoreQueryFilters().Where(x => x.TenantId == 0).ToListAsync(cancellationToken)) entity.TenantId = tenant.Id;
            foreach (var entity in await context.CollectionActions.IgnoreQueryFilters().Where(x => x.TenantId == 0).ToListAsync(cancellationToken)) entity.TenantId = tenant.Id;
            foreach (var entity in await context.SystemSettings.IgnoreQueryFilters().Where(x => x.TenantId == 0).ToListAsync(cancellationToken)) entity.TenantId = tenant.Id;
            foreach (var entity in await context.NotificationLogs.IgnoreQueryFilters().Where(x => x.TenantId == 0).ToListAsync(cancellationToken)) entity.TenantId = tenant.Id;
            await context.SaveChangesAsync(cancellationToken);

            var products = new (string Name, decimal Rate, decimal LateFee, int Min, int Max)[]
            {
                ("Préstamo Personal", 2.5m, 1.0m, 6, 36),
                ("Microcrédito Express", 3.5m, 1.5m, 3, 18),
                ("Préstamo Vehicular", 1.4m, 0.75m, 12, 60),
                ("Crédito PYME", 1.8m, 0.85m, 6, 48)
            };
            foreach (var product in products)
            {
                if (!await context.LoanProducts.IgnoreQueryFilters().AnyAsync(x => x.TenantId == tenant.Id && x.Name == product.Name, cancellationToken))
                {
                    context.LoanProducts.Add(new LoanProduct
                    {
                        TenantId = tenant.Id,
                        Name = product.Name,
                        DefaultInterestRate = product.Rate,
                        LateFeeRate = product.LateFee,
                        MinTermMonths = product.Min,
                        MaxTermMonths = product.Max,
                        Active = true
                    });
                }
            }
            var settings = new (string Key, string Value, string Description, string DataType)[]
            {
                ("AnalystMaxApprovalAmount", "200000", "Monto máximo que puede originar un Analyst.", "Decimal"),
                ("PayoffQuoteValidityHours", "24", "Horas de vigencia de una cotización de liquidación.", "Integer"),
                ("UpcomingDueReminderDays", "3", "Días de anticipación para recordatorios de vencimiento.", "Integer"),
                ("CollectorMaxDiscountPercentage", "15", "Porcentaje máximo de descuento/quita permitido para un Collector sin aprobación de Supervisor.", "Decimal"),
                ("PaymentPlanGraceDays", "3", "Días de tolerancia antes de marcar un acuerdo de pago como incumplido (Broken).", "Integer"),
                ("StaleCaseThresholdDays", "7", "Días sin contacto para alertar casos estancados al Administrador.", "Integer")
            };
            foreach (var setting in settings)
            {
                if (!await context.SystemSettings.IgnoreQueryFilters().AnyAsync(x => x.TenantId == tenant.Id && x.Key == setting.Key, cancellationToken))
                {
                    context.SystemSettings.Add(new SystemSetting
                    {
                        TenantId = tenant.Id,
                        Key = setting.Key,
                        Value = setting.Value,
                        Description = setting.Description,
                        DataType = setting.DataType,
                        Active = true
                    });
                }
            }
            await context.SaveChangesAsync(cancellationToken);

            // Seed multi-tenant demo companies: Empresa A & Empresa B (1 Supervisor + 1 Agente each)
            var superAdminRole = await context.Roles.IgnoreQueryFilters().SingleAsync(x => x.Name == AppRoles.SuperAdmin, cancellationToken);
            var supervisorRole = await context.Roles.IgnoreQueryFilters().SingleAsync(x => x.Name == AppRoles.Supervisor, cancellationToken);
            var collectorRole = await context.Roles.IgnoreQueryFilters().SingleAsync(x => x.Name == AppRoles.Collector, cancellationToken);
            var demoPassword = string.IsNullOrWhiteSpace(adminPassword) ? "CreditFlow2026!" : adminPassword;

            await EnsureUserAsync(context, tenant.Id, "SuperAdmin CreditFlow", "superadmin", "superadmin@creditflow.local", superAdminRole.Id, Common.Enums.AgentSpecialty.Collection, demoPassword, cancellationToken);

            // Seed realistic BPO operation in main tenant (2 Supervisors, 4 Agents, Banks, Cards, Dispositions, Templates, Portfolio & Leads)
            await SeedMainTenantBpoOperationAsync(context, tenant.Id, supervisorRole.Id, collectorRole.Id, demoPassword, cancellationToken);

            await SeedCompanyWithSupervisorAndAgentAsync(
                context,
                tenantName: "Empresa A",
                taxId: "RNC-EMPRESA-A",
                tenantEmail: "contacto@empresaa.local",
                supervisorFullName: "Supervisor Empresa A",
                supervisorUsername: "supervisor.a",
                supervisorEmail: "supervisor.a@empresaa.local",
                agentFullName: "Agente Empresa A",
                agentUsername: "agente.a",
                agentEmail: "agente.a@empresaa.local",
                supervisorRoleId: tenantAdminRole.Id,
                agentRoleId: collectorRole.Id,
                password: demoPassword,
                cancellationToken: cancellationToken);

            await SeedCompanyWithSupervisorAndAgentAsync(
                context,
                tenantName: "Empresa B",
                taxId: "RNC-EMPRESA-B",
                tenantEmail: "contacto@empresab.local",
                supervisorFullName: "Supervisor Empresa B",
                supervisorUsername: "supervisor.b",
                supervisorEmail: "supervisor.b@empresab.local",
                agentFullName: "Agente Empresa B",
                agentUsername: "agente.b",
                agentEmail: "agente.b@empresab.local",
                supervisorRoleId: tenantAdminRole.Id,
                agentRoleId: collectorRole.Id,
                password: demoPassword,
                cancellationToken: cancellationToken);

            if (string.IsNullOrWhiteSpace(adminPassword)) return;
            var adminRole = await context.Roles.IgnoreQueryFilters().SingleAsync(x => x.Name == AppRoles.TenantAdmin, cancellationToken);
            var admin = await context.Users.IgnoreQueryFilters().FirstOrDefaultAsync(x => x.Username == "admin" || x.Email == "admin@creditflow.local", cancellationToken);
            if (admin == null)
            {
                context.Users.Add(new User
                {
                    TenantId = tenant.Id,
                    FullName = "Administrador CreditFlow",
                    Username = "admin",
                    Email = "admin@creditflow.local",
                    PasswordHash = PasswordHasher.Hash(adminPassword),
                    RoleId = adminRole.Id,
                    Active = true
                });
            }
            else
            {
                admin.TenantId = tenant.Id;
                admin.RoleId = adminRole.Id;
                admin.Active = true;
            }
            await context.SaveChangesAsync(cancellationToken);
        }

        private static async Task SeedCompanyWithSupervisorAndAgentAsync(
            CreditFlowDbContext context,
            string tenantName,
            string taxId,
            string tenantEmail,
            string supervisorFullName,
            string supervisorUsername,
            string supervisorEmail,
            string agentFullName,
            string agentUsername,
            string agentEmail,
            int supervisorRoleId,
            int agentRoleId,
            string password,
            CancellationToken cancellationToken)
        {
            var company = await context.Tenants.IgnoreQueryFilters()
                .FirstOrDefaultAsync(x => x.TaxId == taxId, cancellationToken);

            if (company == null)
            {
                company = new Tenant
                {
                    Name = tenantName,
                    TaxId = taxId,
                    Email = tenantEmail,
                    SubscriptionPlan = "Enterprise",
                    MaxUsers = 50,
                    IsActive = true,
                    Active = true
                };
                context.Tenants.Add(company);
                await context.SaveChangesAsync(cancellationToken);
            }

            var supervisor = await context.Users.IgnoreQueryFilters()
                .FirstOrDefaultAsync(x => x.Username == supervisorUsername || x.Email == supervisorEmail, cancellationToken);

            if (supervisor == null)
            {
                context.Users.Add(new User
                {
                    TenantId = company.Id,
                    FullName = supervisorFullName,
                    Username = supervisorUsername,
                    Email = supervisorEmail,
                    PasswordHash = PasswordHasher.Hash(password),
                    RoleId = supervisorRoleId,
                    Active = true
                });
            }

            var agent = await context.Users.IgnoreQueryFilters()
                .FirstOrDefaultAsync(x => x.Username == agentUsername || x.Email == agentEmail, cancellationToken);

            if (agent == null)
            {
                context.Users.Add(new User
                {
                    TenantId = company.Id,
                    FullName = agentFullName,
                    Username = agentUsername,
                    Email = agentEmail,
                    PasswordHash = PasswordHasher.Hash(password),
                    RoleId = agentRoleId,
                    Active = true
                });
            }

            var defaultSettings = new (string Key, string Value, string Description, string DataType)[]
            {
                ("CollectorMaxDiscountPercentage", "15", "Porcentaje máximo de descuento/quita permitido para un agente sin aprobación de Supervisor.", "Decimal"),
                ("PaymentPlanGraceDays", "3", "Días de tolerancia antes de marcar un acuerdo de pago como incumplido (Broken).", "Integer"),
                ("StaleCaseThresholdDays", "7", "Días sin contacto para alertar casos estancados.", "Integer")
            };

            foreach (var setting in defaultSettings)
            {
                if (!await context.SystemSettings.IgnoreQueryFilters().AnyAsync(x => x.TenantId == company.Id && x.Key == setting.Key, cancellationToken))
                {
                    context.SystemSettings.Add(new SystemSetting
                    {
                        TenantId = company.Id,
                        Key = setting.Key,
                        Value = setting.Value,
                        Description = setting.Description,
                        DataType = setting.DataType,
                        Active = true
                    });
                }
            }

            await context.SaveChangesAsync(cancellationToken);
        }

        private static async Task SeedMainTenantBpoOperationAsync(
            CreditFlowDbContext context,
            int tenantId,
            int supervisorRoleId,
            int collectorRoleId,
            string password,
            CancellationToken ct)
        {
            // 1. Two Supervisors
            var sup1 = await EnsureUserAsync(context, tenantId, "Carlos Méndez (Sup. Cobranza)", "sup.cobranza", "sup.cobranza@creditflow.local", supervisorRoleId, Common.Enums.AgentSpecialty.Collection, password, ct);
            var sup2 = await EnsureUserAsync(context, tenantId, "Laura Gómez (Sup. Tarjetas)", "sup.tarjetas", "sup.tarjetas@creditflow.local", supervisorRoleId, Common.Enums.AgentSpecialty.CardSales, password, ct);

            // 2. Two Teams
            var teamCob = await context.CollectorTeams.IgnoreQueryFilters().FirstOrDefaultAsync(t => t.TenantId == tenantId && t.Name == "Equipo Cobranza Bancaria", ct);
            if (teamCob == null)
            {
                teamCob = new CollectorTeam { TenantId = tenantId, Name = "Equipo Cobranza Bancaria", Description = "Carteras preventivas y tardías", SupervisorUserId = sup1.Id, Active = true };
                context.CollectorTeams.Add(teamCob);
                await context.SaveChangesAsync(ct);
            }
            var teamSales = await context.CollectorTeams.IgnoreQueryFilters().FirstOrDefaultAsync(t => t.TenantId == tenantId && t.Name == "Equipo Colocación Tarjetas", ct);
            if (teamSales == null)
            {
                teamSales = new CollectorTeam { TenantId = tenantId, Name = "Equipo Colocación Tarjetas", Description = "Telemarketing y cross-selling de tarjetas", SupervisorUserId = sup2.Id, Active = true };
                context.CollectorTeams.Add(teamSales);
                await context.SaveChangesAsync(ct);
            }

            // 3. Four Agents (Collection, Collection, CardSales, Mixed)
            var ag1 = await EnsureUserAsync(context, tenantId, "Ana Rodríguez", "ag.cobranza1", "ag.cobranza1@creditflow.local", collectorRoleId, Common.Enums.AgentSpecialty.Collection, password, ct, teamCob.Id);
            var ag2 = await EnsureUserAsync(context, tenantId, "Luis Pérez", "ag.cobranza2", "ag.cobranza2@creditflow.local", collectorRoleId, Common.Enums.AgentSpecialty.Collection, password, ct, teamCob.Id);
            var ag3 = await EnsureUserAsync(context, tenantId, "Sofía Martínez", "ag.ventas1", "ag.ventas1@creditflow.local", collectorRoleId, Common.Enums.AgentSpecialty.CardSales, password, ct, teamSales.Id);
            var ag4 = await EnsureUserAsync(context, tenantId, "Miguel Santos", "ag.mixto1", "ag.mixto1@creditflow.local", collectorRoleId, Common.Enums.AgentSpecialty.Mixed, password, ct, teamCob.Id);

            // 4. Goals
            var monthEnd = new DateTime(DateTime.UtcNow.Year, DateTime.UtcNow.Month, DateTime.DaysInMonth(DateTime.UtcNow.Year, DateTime.UtcNow.Month), 23, 59, 59, DateTimeKind.Utc);
            foreach (var (u, teamId, amt, cards) in new[] { (ag1, teamCob.Id, 250000m, 0), (ag2, teamCob.Id, 200000m, 0), (ag3, teamSales.Id, 0m, 25), (ag4, teamCob.Id, 150000m, 12) })
            {
                if (!await context.CollectorGoals.IgnoreQueryFilters().AnyAsync(g => g.TenantId == tenantId && g.UserId == u.Id && g.IsCurrent, ct))
                {
                    context.CollectorGoals.Add(new CollectorGoal
                    {
                        TenantId = tenantId, UserId = u.Id, TeamId = teamId,
                        PeriodType = Common.Enums.GoalPeriodType.Monthly,
                        CollectionGoalAmount = amt, TargetClientsCount = 60, TargetCardsActivated = cards,
                        GoalDueDate = monthEnd, Currency = "DOP", IsCurrent = true, Active = true
                    });
                }
            }
            await context.SaveChangesAsync(ct);

            // 5. Two Banks
            var bank1 = await context.Banks.IgnoreQueryFilters().FirstOrDefaultAsync(b => b.TenantId == tenantId && b.Code == "BPD", ct);
            if (bank1 == null)
            {
                bank1 = new Bank { TenantId = tenantId, Code = "BPD", Name = "Banco Popular Dominicano", DefaultCurrency = "DOP", ContactName = "Gerencia Recuperaciones", ContactEmail = "carteras@bpd.do", Active = true };
                context.Banks.Add(bank1);
            }
            var bank2 = await context.Banks.IgnoreQueryFilters().FirstOrDefaultAsync(b => b.TenantId == tenantId && b.Code == "BRES", ct);
            if (bank2 == null)
            {
                bank2 = new Bank { TenantId = tenantId, Code = "BRES", Name = "Banreservas", DefaultCurrency = "DOP", ContactName = "Operaciones Tarjetas", ContactEmail = "bpo@banreservas.do", Active = true };
                context.Banks.Add(bank2);
            }
            await context.SaveChangesAsync(ct);

            // 6. Two Credit Cards in Catalog
            var card1 = await context.CardCatalogs.IgnoreQueryFilters().FirstOrDefaultAsync(c => c.TenantId == tenantId && c.Code == "BPD-VISA-CLASICA", ct);
            if (card1 == null)
            {
                card1 = new CardCatalog
                {
                    TenantId = tenantId, BankId = bank1.Id, Code = "BPD-VISA-CLASICA", Name = "Visa Clásica Popular",
                    Network = "Visa", Currency = "DOP", MinLimit = 25000m, MaxLimit = 150000m, AnnualFee = 1500m, InterestRate = 60m,
                    Requirements = "Cédula vigente, ingresos mínimos RD$20,000, 6 meses laborales.",
                    Benefits = "Millas Popular, 0% interés a 3 meses en comercios aliados, seguro de compras.", Active = true
                };
                context.CardCatalogs.Add(card1);
            }
            var card2 = await context.CardCatalogs.IgnoreQueryFilters().FirstOrDefaultAsync(c => c.TenantId == tenantId && c.Code == "BRES-MC-GOLD", ct);
            if (card2 == null)
            {
                card2 = new CardCatalog
                {
                    TenantId = tenantId, BankId = bank2.Id, Code = "BRES-MC-GOLD", Name = "Mastercard Gold Banreservas",
                    Network = "Mastercard", Currency = "DOP", MinLimit = 80000m, MaxLimit = 350000m, AnnualFee = 2800m, InterestRate = 54m,
                    Requirements = "Cédula vigente, ingresos mínimos RD$45,000, score crediticio saludable.",
                    Benefits = "Cashback 3% en supermercados y combustible, asistencia vial y protección de precio.", Active = true
                };
                context.CardCatalogs.Add(card2);
            }
            await context.SaveChangesAsync(ct);

            // 7. Banking Disposition Tree
            if (!await context.DispositionCategories.IgnoreQueryFilters().AnyAsync(c => c.TenantId == tenantId, ct))
            {
                var catEff = new DispositionCategory { TenantId = tenantId, Code = "CONTACTO_EFECTIVO", Name = "Contacto Efectivo", Scope = Common.Enums.DispositionScope.Collection, SortOrder = 1, Active = true };
                var catNo = new DispositionCategory { TenantId = tenantId, Code = "NO_CONTACTO", Name = "No Contacto", Scope = Common.Enums.DispositionScope.Both, SortOrder = 2, Active = true };
                var catEsc = new DispositionCategory { TenantId = tenantId, Code = "ESCALACION", Name = "Negativa / Escalación", Scope = Common.Enums.DispositionScope.Collection, SortOrder = 3, Active = true };
                var catSales = new DispositionCategory { TenantId = tenantId, Code = "VENTA_TC", Name = "Gestión Tarjetas", Scope = Common.Enums.DispositionScope.CardSales, SortOrder = 4, Active = true };
                context.DispositionCategories.AddRange(catEff, catNo, catEsc, catSales);
                await context.SaveChangesAsync(ct);

                context.Dispositions.AddRange(
                    new Disposition { TenantId = tenantId, CategoryId = catEff.Id, Code = "PTP", Name = "Promesa de Pago", IsEffectiveContact = true, RequiresPromiseAmountAndDate = true, SuggestedAccountStatus = Common.Enums.PortfolioAccountStatus.PromiseToPay, SortOrder = 1, Active = true },
                    new Disposition { TenantId = tenantId, CategoryId = catEff.Id, Code = "CALLBACK_TITULAR", Name = "Titular solicita volver a llamar", IsEffectiveContact = true, RequiresCallbackDate = true, SuggestedAccountStatus = Common.Enums.PortfolioAccountStatus.Contacted, SortOrder = 2, Active = true },
                    new Disposition { TenantId = tenantId, CategoryId = catEff.Id, Code = "PAGO_REPORTADO", Name = "Cliente reporta pago realizado", IsEffectiveContact = true, SuggestedAccountStatus = Common.Enums.PortfolioAccountStatus.Contacted, SortOrder = 3, Active = true },
                    new Disposition { TenantId = tenantId, CategoryId = catNo.Id, Code = "BUZON", Name = "No contesta / Buzón de voz", IsEffectiveContact = false, RequiresCallbackDate = true, SuggestedAccountStatus = Common.Enums.PortfolioAccountStatus.Pending, SortOrder = 1, Active = true },
                    new Disposition { TenantId = tenantId, CategoryId = catNo.Id, Code = "TEL_ERRADO", Name = "Teléfono errado / Fuera de servicio", IsEffectiveContact = false, SuggestedAccountStatus = Common.Enums.PortfolioAccountStatus.Unreachable, SortOrder = 2, Active = true },
                    new Disposition { TenantId = tenantId, CategoryId = catEsc.Id, Code = "NEGADO_PAGO", Name = "Negado a Pago (Escalar a Supervisor)", IsEffectiveContact = true, SuggestedAccountStatus = Common.Enums.PortfolioAccountStatus.RefusedToPay, SortOrder = 1, Active = true },
                    new Disposition { TenantId = tenantId, CategoryId = catSales.Id, Code = "TC_INTERESADO", Name = "Interesado en Tarjeta Preaprobada", IsEffectiveContact = true, RequiresCallbackDate = true, SuggestedLeadStage = Common.Enums.CardLeadStage.OfferPresented, SortOrder = 1, Active = true },
                    new Disposition { TenantId = tenantId, CategoryId = catSales.Id, Code = "TC_DOC_PEND", Name = "Documentación solicitada", IsEffectiveContact = true, RequiresCallbackDate = true, SuggestedLeadStage = Common.Enums.CardLeadStage.Documentation, SortOrder = 2, Active = true }
                );
                await context.SaveChangesAsync(ct);
            }

            // 8. Contact Templates
            if (!await context.ContactTemplates.IgnoreQueryFilters().AnyAsync(t => t.TenantId == tenantId, ct))
            {
                context.ContactTemplates.AddRange(
                    new ContactTemplate { TenantId = tenantId, Code = "WA_RECORDATORIO", Name = "WhatsApp Recordatorio de Mora", Channel = Common.Enums.ContactTemplateChannel.WhatsApp, Scope = Common.Enums.DispositionScope.Collection, Body = "Hola {{cliente}}, te contactamos de {{banco}} respecto a tu cuenta {{cuenta}} con saldo pendiente RD${{saldo}}. ¿Podemos coordinar tu acuerdo hoy?", Active = true },
                    new ContactTemplate { TenantId = tenantId, Code = "WA_OFERTA_TC", Name = "WhatsApp Oferta Tarjeta Preaprobada", Channel = Common.Enums.ContactTemplateChannel.WhatsApp, Scope = Common.Enums.DispositionScope.CardSales, Body = "¡Hola {{cliente}}! Tienes preaprobada tu {{tarjeta}} con límite hasta RD${{limite}}. Responde SÍ para activarla en minutos.", Active = true },
                    new ContactTemplate { TenantId = tenantId, Code = "EMAIL_PROMESA", Name = "Correo Confirmación de Promesa", Channel = Common.Enums.ContactTemplateChannel.Email, Scope = Common.Enums.DispositionScope.Collection, Subject = "Confirmación de compromiso de pago - {{cuenta}}", Body = "Estimado/a {{cliente}}, confirmamos tu compromiso de pago por RD${{monto}} para el {{fecha}}.", Active = true }
                );
                await context.SaveChangesAsync(ct);
            }

            // 9. Sample Portfolio Batch + Clients + Accounts + Payments + Card Leads
            if (!await context.PortfolioBatches.IgnoreQueryFilters().AnyAsync(b => b.TenantId == tenantId && b.BatchCode == "CART-DEMO-001", ct))
            {
                var batch = new PortfolioBatch
                {
                    TenantId = tenantId, BankId = bank1.Id, BatchCode = "CART-DEMO-001",
                    Name = "Cartera Demo Bancaria Q1", SourceEntity = bank1.Name, Currency = "DOP",
                    CollectionType = Common.Enums.PortfolioCollectionType.CreditCardRecovery,
                    FileName = "cartera_ejemplo_banco.csv", FileType = "csv",
                    TotalRecords = 4, ValidRecords = 4, CreatedRecords = 4, TotalDebtAmount = 324200m,
                    Status = Common.Enums.PortfolioBatchStatus.InProgress, ImportedBy = sup1.Username, Active = true
                };
                context.PortfolioBatches.Add(batch);
                await context.SaveChangesAsync(ct);

                var c1 = await EnsureDemoClientAsync(context, tenantId, "001-1234567-8", "Juan Carlos Pérez Gómez", "809-555-0101", "juan.perez@correo.do", true, card2.Id, card2.Name, 120000m, ct);
                var c2 = await EnsureDemoClientAsync(context, tenantId, "001-2345678-9", "María Fernanda Rodríguez", "809-555-0102", "maria.rodriguez@correo.do", false, null, null, null, ct);
                var c3 = await EnsureDemoClientAsync(context, tenantId, "001-3456789-0", "Luis Miguel Santana Mejía", "829-555-0103", "luis.santana@correo.do", true, card1.Id, card1.Name, 95000m, ct);
                var c4 = await EnsureDemoClientAsync(context, tenantId, "001-5678901-2", "Carlos Alberto Jiménez", "849-555-0105", "carlos.jimenez@correo.do", false, null, null, null, ct);

                var acc1 = new PortfolioAccount
                {
                    TenantId = tenantId, PortfolioBatchId = batch.Id, BankId = bank1.Id, ClientId = c1.Id,
                    ExternalAccountNumber = "CTA-BPD-900101", DocumentNumber = c1.DocumentNumber, DebtorName = c1.FullName,
                    Phone = c1.Phone, Email = c1.Email, ProductName = "Tarjeta Visa Clásica",
                    TotalDebt = 48500m, PaidAmount = 15000m, DaysPastDue = 45,
                    Status = Common.Enums.PortfolioAccountStatus.PromiseToPay, LifecycleStatus = Common.Enums.CaseLifecycleStatus.Managed,
                    AssignedCollectorId = ag1.Id, AssignedAt = DateTime.UtcNow.AddDays(-5),
                    LastActionDate = DateTime.UtcNow.AddDays(-1), NextCallbackDate = DateTime.UtcNow.AddHours(2),
                    NextPromiseDate = DateTime.UtcNow.Date, NextPromiseAmount = 15000m, Active = true
                };
                var acc2 = new PortfolioAccount
                {
                    TenantId = tenantId, PortfolioBatchId = batch.Id, BankId = bank1.Id, ClientId = c2.Id,
                    ExternalAccountNumber = "CTA-BPD-900102", DocumentNumber = c2.DocumentNumber, DebtorName = c2.FullName,
                    Phone = c2.Phone, Email = c2.Email, ProductName = "Préstamo Personal",
                    TotalDebt = 135200m, PaidAmount = 0m, DaysPastDue = 92,
                    Status = Common.Enums.PortfolioAccountStatus.RefusedToPay, LifecycleStatus = Common.Enums.CaseLifecycleStatus.Managed,
                    RefusalReason = "Cliente manifiesta desacuerdo con intereses moratorios y solicita revisión de Supervisor.",
                    EscalatedAt = DateTime.UtcNow.AddHours(-4),
                    AssignedCollectorId = ag1.Id, AssignedAt = DateTime.UtcNow.AddDays(-7),
                    LastActionDate = DateTime.UtcNow.AddHours(-4), Active = true
                };
                var acc3 = new PortfolioAccount
                {
                    TenantId = tenantId, PortfolioBatchId = batch.Id, BankId = bank2.Id, ClientId = c3.Id,
                    ExternalAccountNumber = "CTA-BRES-900103", DocumentNumber = c3.DocumentNumber, DebtorName = c3.FullName,
                    Phone = c3.Phone, Email = c3.Email, ProductName = "Tarjeta Mastercard Gold",
                    TotalDebt = 82400m, PaidAmount = 0m, DaysPastDue = 18,
                    Status = Common.Enums.PortfolioAccountStatus.Contacted, LifecycleStatus = Common.Enums.CaseLifecycleStatus.InProgress,
                    AssignedCollectorId = ag2.Id, AssignedAt = DateTime.UtcNow.AddDays(-3),
                    NextCallbackDate = DateTime.UtcNow.AddHours(1), Active = true
                };
                var acc4 = new PortfolioAccount
                {
                    TenantId = tenantId, PortfolioBatchId = batch.Id, BankId = bank1.Id, ClientId = c4.Id,
                    ExternalAccountNumber = "CTA-BPD-900105", DocumentNumber = c4.DocumentNumber, DebtorName = c4.FullName,
                    Phone = c4.Phone, Email = c4.Email, ProductName = "Préstamo Vehicular",
                    TotalDebt = 58100m, PaidAmount = 0m, DaysPastDue = 120,
                    Status = Common.Enums.PortfolioAccountStatus.Pending, LifecycleStatus = Common.Enums.CaseLifecycleStatus.New,
                    AssignedCollectorId = ag4.Id, AssignedAt = DateTime.UtcNow.AddDays(-2), Active = true
                };
                context.PortfolioAccounts.AddRange(acc1, acc2, acc3, acc4);
                await context.SaveChangesAsync(ct);

                // Seed 1 Reconciled payment & 1 Reported payment pending Supervisor approval
                context.PortfolioAccountPayments.AddRange(
                    new PortfolioAccountPayment
                    {
                        TenantId = tenantId, PortfolioAccountId = acc1.Id, ReceiptNumber = "CAR-PAG-DEMO-0001",
                        PaymentDate = DateTime.UtcNow.AddDays(-3), Amount = 15000m, PaymentMethod = Common.Enums.PaymentMethod.Transfer,
                        ReferenceNumber = "TRF-998811", ReconciliationStatus = Common.Enums.PaymentReconciliationStatus.Reconciled,
                        ApprovedByUserId = sup1.Id, ApprovedAt = DateTime.UtcNow.AddDays(-2), CreatedByUserId = ag1.Id, Active = true
                    },
                    new PortfolioAccountPayment
                    {
                        TenantId = tenantId, PortfolioAccountId = acc3.Id, ReceiptNumber = "CAR-PAG-DEMO-0002",
                        PaymentDate = DateTime.UtcNow.AddHours(-2), Amount = 12500m, PaymentMethod = Common.Enums.PaymentMethod.Deposit,
                        ReferenceNumber = "DEP-774422", ReconciliationStatus = Common.Enums.PaymentReconciliationStatus.Reported,
                        Notes = "Comprobante enviado por WhatsApp, pendiente de conciliación.", CreatedByUserId = ag2.Id, Active = true
                    }
                );

                // Seed Card Leads across pipeline stages
                context.CardLeads.AddRange(
                    new CardLead
                    {
                        TenantId = tenantId, ClientId = c1.Id, BankId = bank2.Id, CardCatalogId = card2.Id,
                        AssignedAgentId = ag3.Id, AssignedAt = DateTime.UtcNow.AddDays(-2),
                        Stage = Common.Enums.CardLeadStage.OfferPresented, PreapprovedLimit = 120000m,
                        Source = "CrossSell360", NextCallbackAt = DateTime.UtcNow.AddHours(3),
                        Notes = "Interesado en Mastercard Gold, enviará constancia laboral.", Active = true
                    },
                    new CardLead
                    {
                        TenantId = tenantId, ClientId = c3.Id, BankId = bank1.Id, CardCatalogId = card1.Id,
                        AssignedAgentId = ag4.Id, AssignedAt = DateTime.UtcNow.AddDays(-1),
                        Stage = Common.Enums.CardLeadStage.Lead, PreapprovedLimit = 95000m,
                        Source = "BankFile", Notes = "Oferta preaprobada cargada desde base del banco.", Active = true
                    }
                );

                await context.SaveChangesAsync(ct);
            }

            // 10. Default Commission Rules
            if (!await context.CommissionRules.IgnoreQueryFilters().AnyAsync(r => r.TenantId == tenantId, ct))
            {
                context.CommissionRules.AddRange(
                    new CommissionRule { TenantId = tenantId, Name = "Mora Preventiva (0-30 días)", MinDaysPastDue = 0, MaxDaysPastDue = 30, RecoveryCommissionPercentage = 1.5m, CardActivationBonus = 750m, Currency = "DOP", Active = true },
                    new CommissionRule { TenantId = tenantId, Name = "Mora Media (31-90 días)", MinDaysPastDue = 31, MaxDaysPastDue = 90, RecoveryCommissionPercentage = 3.0m, CardActivationBonus = 750m, Currency = "DOP", Active = true },
                    new CommissionRule { TenantId = tenantId, Name = "Mora Tardía / Castigada (90+ días)", MinDaysPastDue = 91, MaxDaysPastDue = 9999, RecoveryCommissionPercentage = 5.0m, CardActivationBonus = 750m, Currency = "DOP", Active = true }
                );
                await context.SaveChangesAsync(ct);
            }
        }

        private static async Task<User> EnsureUserAsync(
            CreditFlowDbContext context, int tenantId, string fullName, string username, string email,
            int roleId, Common.Enums.AgentSpecialty specialty, string password, CancellationToken ct, int? teamId = null)
        {
            var user = await context.Users.IgnoreQueryFilters().FirstOrDefaultAsync(u => u.Username == username || u.Email == email, ct);
            if (user != null) return user;
            user = new User
            {
                TenantId = tenantId, FullName = fullName, Username = username, Email = email,
                PasswordHash = PasswordHasher.Hash(password), RoleId = roleId, TeamId = teamId,
                AgentSpecialty = specialty, LiveStatus = Common.Enums.AgentLiveStatus.Available,
                LiveStatusUpdatedAt = DateTime.UtcNow, Active = true
            };
            context.Users.Add(user);
            await context.SaveChangesAsync(ct);
            return user;
        }

        private static async Task<Client> EnsureDemoClientAsync(
            CreditFlowDbContext context, int tenantId, string doc, string name, string phone, string email,
            bool hasPreapproved, int? cardCatalogId, string? cardName, decimal? preapprovedLimit, CancellationToken ct)
        {
            var client = await context.Clients.IgnoreQueryFilters().FirstOrDefaultAsync(c => c.TenantId == tenantId && c.DocumentNumber == doc, ct);
            if (client != null) return client;
            client = new Client
            {
                TenantId = tenantId, DocumentNumber = doc, FullName = name, Phone = phone, Email = email,
                Address = "Santo Domingo, RD", MonthlyIncome = 65000m, CreditLimit = 100000m,
                RiskLevel = Common.Enums.RiskLevel.Medium, HasPreapprovedCard = hasPreapproved,
                PreapprovedCardCatalogId = cardCatalogId, PreapprovedCardName = cardName,
                PreapprovedLimit = preapprovedLimit, Active = true
            };
            context.Clients.Add(client);
            await context.SaveChangesAsync(ct);

            context.ClientPhones.AddRange(
                new ClientPhone { TenantId = tenantId, ClientId = client.Id, PhoneNumber = phone, Type = Common.Enums.PhoneType.Mobile, Status = Common.Enums.PhoneStatus.ActiveValidated, IsPrimary = true, IsWhatsAppEnabled = true, IsVerified = true, AttemptCount = 2, SuccessfulContacts = 1, Active = true },
                new ClientPhone { TenantId = tenantId, ClientId = client.Id, PhoneNumber = phone.Replace("809", "829").Replace("849", "809"), Type = Common.Enums.PhoneType.Home, Status = Common.Enums.PhoneStatus.NoAnswerVoicemail, Relationship = "Casa / Familiar", AttemptCount = 3, SuccessfulContacts = 0, Active = true }
            );
            await context.SaveChangesAsync(ct);
            return client;
        }
    }
}
