using System;
using System.Security.Claims;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using CreditFlow.BussinesLogic.Services.Abstract;
using CreditFlow.Common.Services;
using CreditFlow.DataAccess;
using CreditFlow.Domain.Entities;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;

namespace CreditFlow.BussinesLogic.Services.Concrete
{
    public class AuditService : IAuditService
    {
        private readonly CreditFlowDbContext _context;
        private readonly ICurrentUserService _currentUser;
        private readonly IHttpContextAccessor _httpContextAccessor;
        private readonly ILogger<AuditService> _logger;

        private static readonly JsonSerializerOptions JsonOpts = new()
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            WriteIndented = false
        };

        public AuditService(
            CreditFlowDbContext context,
            ICurrentUserService currentUser,
            IHttpContextAccessor httpContextAccessor,
            ILogger<AuditService> logger)
        {
            _context = context;
            _currentUser = currentUser;
            _httpContextAccessor = httpContextAccessor;
            _logger = logger;
        }

        public async Task LogAsync(
            string module,
            string action,
            string entityType,
            string entityId,
            string summary,
            object? oldValues = null,
            object? newValues = null,
            int? overrideTenantId = null,
            int? overrideUserId = null,
            string? overrideUserName = null,
            string? overrideUserRole = null,
            CancellationToken cancellationToken = default)
        {
            try
            {
                var http = _httpContextAccessor.HttpContext;
                var tenantId = overrideTenantId ?? _currentUser.TenantId;
                if (!tenantId.HasValue || tenantId.Value <= 0)
                    return;
                var userId = overrideUserId ?? _currentUser.UserId;
                var userName = overrideUserName
                    ?? _currentUser.Username
                    ?? http?.User?.FindFirstValue(ClaimTypes.Name)
                    ?? "system";
                var userRole = overrideUserRole
                    ?? _currentUser.Role
                    ?? http?.User?.FindFirstValue(ClaimTypes.Role)
                    ?? "System";

                var ip = http?.Connection?.RemoteIpAddress?.ToString();
                if (http?.Request?.Headers.TryGetValue("X-Forwarded-For", out var xff) == true && !string.IsNullOrWhiteSpace(xff))
                {
                    ip = xff.ToString().Split(',')[0].Trim();
                }

                var ua = http?.Request?.Headers.UserAgent.ToString();
                if (ua != null && ua.Length > 290) ua = ua[..290];

                var entry = new CrmAuditLog
                {
                    TenantId = tenantId.Value,
                    UserId = userId,
                    UserName = userName.Length > 145 ? userName[..145] : userName,
                    UserRole = userRole.Length > 55 ? userRole[..55] : userRole,
                    Module = module.Length > 55 ? module[..55] : module,
                    Action = action.Length > 75 ? action[..75] : action,
                    EntityType = entityType.Length > 75 ? entityType[..75] : entityType,
                    EntityId = (entityId ?? string.Empty).Length > 75 ? entityId![..75] : (entityId ?? string.Empty),
                    Summary = summary.Length > 495 ? summary[..495] : summary,
                    OldValuesJson = oldValues != null ? JsonSerializer.Serialize(oldValues, JsonOpts) : null,
                    NewValuesJson = newValues != null ? JsonSerializer.Serialize(newValues, JsonOpts) : null,
                    IpAddress = ip,
                    UserAgent = ua,
                    CreatedAtUtc = DateTime.UtcNow,
                    Active = true,
                    CreationDate = DateTime.UtcNow,
                    CreateBy = userName
                };

                _context.CrmAuditLogs.Add(entry);
                await _context.SaveChangesAsync(cancellationToken);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Error registrando evento de auditoría {Module}/{Action}.", module, action);
            }
        }
    }
}
