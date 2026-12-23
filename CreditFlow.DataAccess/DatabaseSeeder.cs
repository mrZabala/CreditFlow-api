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
            foreach (var roleName in new[] { AppRoles.SuperAdmin, AppRoles.Analyst, AppRoles.Collector })
            {
                if (!await context.Roles.IgnoreQueryFilters().AnyAsync(x => x.Name == roleName, cancellationToken))
                    context.Roles.Add(new Role { Name = roleName, Description = "Rol predeterminado de CreditFlow" });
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
    }
}
