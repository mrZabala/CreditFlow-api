using System.Threading;
using System.Threading.Tasks;

namespace CreditFlow.BussinesLogic.Services.Abstract
{
    public interface IAuditService
    {
        Task LogAsync(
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
            CancellationToken cancellationToken = default);
    }
}
