using CreditFlow.BussinesLogic.Dtos.Tenants;
using CreditFlow.BussinesLogic.Services.Abstract;
using CreditFlow.Common.Exceptions;
using CreditFlow.Common.Helpers;
using CreditFlow.DataAccess;
using CreditFlow.Domain.Entities;
using CreditFlow.Domain.Entities.Auth;
using Microsoft.EntityFrameworkCore;
using System.Net;

namespace CreditFlow.BussinesLogic.Services.Concrete
{
    public class TenantService : ITenantService
    {
        private readonly CreditFlowDbContext _context;

        public TenantService(CreditFlowDbContext context) => _context = context;

        public async Task<TenantResponseDto> OnboardAsync(OnboardTenantDto request, CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(request.CompanyName) || string.IsNullOrWhiteSpace(request.TaxId))
                throw new BusinessException("TENANT_001", "El nombre y la identificación fiscal son obligatorios.", HttpStatusCode.BadRequest);
            if (request.MaxUsers <= 0)
                throw new BusinessException("TENANT_002", "El límite de usuarios debe ser mayor que cero.", HttpStatusCode.BadRequest);
            if (string.IsNullOrWhiteSpace(request.AdminPassword))
                throw new BusinessException("TENANT_003", "La contraseña del administrador es obligatoria.", HttpStatusCode.BadRequest);

            if (await _context.Tenants.AnyAsync(x => x.TaxId == request.TaxId.Trim(), cancellationToken))
                throw new BusinessException("TENANT_004", "Ya existe una empresa con esa identificación fiscal.", HttpStatusCode.Conflict);

            if (await _context.Users.IgnoreQueryFilters().AnyAsync(x => x.Email == request.AdminEmail || x.Username == request.AdminUsername, cancellationToken))
                throw new BusinessException("AUTH_003", "El email o username ya está registrado.", HttpStatusCode.Conflict);

            await using var transaction = await _context.Database.BeginTransactionAsync(cancellationToken);
            var previousCrossTenantMode = _context.AllowCrossTenantOperations;
            _context.AllowCrossTenantOperations = true;
            try
            {
                var tenant = new Tenant
                {
                    Name = request.CompanyName.Trim(),
                    TaxId = request.TaxId.Trim(),
                    Email = request.CompanyEmail.Trim(),
                    Phone = request.Phone.Trim(),
                    Address = request.Address.Trim(),
                    SubscriptionPlan = string.IsNullOrWhiteSpace(request.SubscriptionPlan) ? "Basic" : request.SubscriptionPlan.Trim(),
                    MaxUsers = request.MaxUsers,
                    IsActive = true,
                    Active = true
                };
                _context.Tenants.Add(tenant);
                await _context.SaveChangesAsync(cancellationToken);

                var tenantAdminRole = await _context.Roles.SingleOrDefaultAsync(x => x.Name == "TenantAdmin", cancellationToken);
                if (tenantAdminRole == null)
                    throw new BusinessException("AUTH_ROLE_003", "El rol TenantAdmin no está configurado.", HttpStatusCode.InternalServerError);

                _context.Users.Add(new User
                {
                    TenantId = tenant.Id,
                    FullName = request.AdminFullName.Trim(),
                    Username = request.AdminUsername.Trim(),
                    Email = request.AdminEmail.Trim(),
                    PasswordHash = PasswordHasher.Hash(request.AdminPassword),
                    RoleId = tenantAdminRole.Id,
                    Active = true
                });

                foreach (var product in DefaultProducts())
                    _context.LoanProducts.Add(new LoanProduct
                    {
                        TenantId = tenant.Id,
                        Name = product.Name,
                        DefaultInterestRate = product.Rate,
                        LateFeeRate = product.LateFee,
                        MinTermMonths = product.Min,
                        MaxTermMonths = product.Max,
                        Active = true
                    });

                foreach (var setting in DefaultSettings(request.TimeZone))
                    _context.SystemSettings.Add(new SystemSetting
                    {
                        TenantId = tenant.Id,
                        Key = setting.Key,
                        Value = setting.Value,
                        Description = setting.Description,
                        DataType = setting.DataType,
                        Active = true
                    });

                await _context.SaveChangesAsync(cancellationToken);
                await transaction.CommitAsync(cancellationToken);
                return ToDto(tenant, 1);
            }
            catch
            {
                await transaction.RollbackAsync(cancellationToken);
                throw;
            }
            finally
            {
                _context.AllowCrossTenantOperations = previousCrossTenantMode;
            }
        }

        public async Task<IReadOnlyList<TenantResponseDto>> GetAllAsync(CancellationToken cancellationToken = default)
        {
            var userCounts = await _context.Users.IgnoreQueryFilters()
                .AsNoTracking()
                .Where(u => !u.IsDeleted && u.Active)
                .GroupBy(u => u.TenantId)
                .Select(g => new { TenantId = g.Key, Count = g.Count() })
                .ToDictionaryAsync(x => x.TenantId, x => x.Count, cancellationToken);

            var tenants = await _context.Tenants.AsNoTracking()
                .OrderByDescending(x => x.CreationDate)
                .ToListAsync(cancellationToken);

            return tenants.Select(x => ToDto(x, userCounts.TryGetValue(x.Id, out var c) ? c : 0)).ToList();
        }

        public async Task<TenantResponseDto> SetStatusAsync(int id, bool isActive, CancellationToken cancellationToken = default)
        {
            var tenant = await _context.Tenants.FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
            if (tenant == null)
                throw new BusinessException("TENANT_005", "No se encontró la empresa.", HttpStatusCode.NotFound);
            tenant.IsActive = isActive;
            tenant.Active = isActive;
            await _context.SaveChangesAsync(cancellationToken);
            var count = await _context.Users.IgnoreQueryFilters().CountAsync(u => u.TenantId == id && !u.IsDeleted && u.Active, cancellationToken);
            return ToDto(tenant, count);
        }

        public async Task<TenantResponseDto> UpdateLimitsAsync(int id, UpdateTenantLimitsDto request, CancellationToken cancellationToken = default)
        {
            if (request.MaxUsers <= 0)
                throw new BusinessException("TENANT_002", "El límite de usuarios debe ser mayor que cero.", HttpStatusCode.BadRequest);

            var tenant = await _context.Tenants.FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
            if (tenant == null)
                throw new BusinessException("TENANT_005", "No se encontró la empresa.", HttpStatusCode.NotFound);

            if (!string.IsNullOrWhiteSpace(request.SubscriptionPlan))
                tenant.SubscriptionPlan = request.SubscriptionPlan.Trim();
            tenant.MaxUsers = request.MaxUsers;
            await _context.SaveChangesAsync(cancellationToken);

            var count = await _context.Users.IgnoreQueryFilters().CountAsync(u => u.TenantId == id && !u.IsDeleted && u.Active, cancellationToken);
            return ToDto(tenant, count);
        }

        private static TenantResponseDto ToDto(Tenant tenant, int currentUsersCount = 0) => new()
        {
            Id = tenant.Id, Name = tenant.Name, TaxId = tenant.TaxId, Email = tenant.Email,
            Phone = tenant.Phone, Address = tenant.Address, SubscriptionPlan = tenant.SubscriptionPlan,
            MaxUsers = tenant.MaxUsers, CurrentUsersCount = currentUsersCount, IsActive = tenant.IsActive,
            CreationDate = tenant.CreationDate
        };

        private static IEnumerable<(string Name, decimal Rate, decimal LateFee, int Min, int Max)> DefaultProducts() =>
        [
            ("Préstamo Personal", 2.5m, 1.0m, 6, 36),
            ("Microcrédito Express", 3.5m, 1.5m, 3, 18),
            ("Préstamo Vehicular", 1.4m, 0.75m, 12, 60),
            ("Crédito PYME", 1.8m, 0.85m, 6, 48)
        ];

        private static IEnumerable<(string Key, string Value, string Description, string DataType)> DefaultSettings(string? timeZone) =>
        [
            ("AnalystMaxApprovalAmount", "200000", "Monto máximo que puede originar un Analyst.", "Decimal"),
            ("PayoffQuoteValidityHours", "24", "Horas de vigencia de una cotización de liquidación.", "Integer"),
            ("UpcomingDueReminderDays", "3", "Días de anticipación para recordatorios de vencimiento.", "Integer"),
            ("CollectorMaxDiscountPercentage", "15", "Porcentaje máximo de descuento/quita permitido para un Collector sin aprobación de Supervisor.", "Decimal"),
            ("PaymentPlanGraceDays", "3", "Días de tolerancia antes de marcar un acuerdo de pago como incumplido (Broken).", "Integer"),
            ("StaleCaseThresholdDays", "7", "Días sin contacto para alertar casos estancados al Administrador.", "Integer"),
            ("TimeZone", string.IsNullOrWhiteSpace(timeZone) ? "America/Santo_Domingo" : timeZone.Trim(), "Zona horaria operativa de la empresa.", "String")
        ];
    }
}
