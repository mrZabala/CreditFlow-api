using CreditFlow.Common.Constants;
using CreditFlow.DataAccess;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CreditFlow.Controllers
{
    [ApiController]
    [Route("api/system-settings")]
    [Authorize(Policy = SecurityPolicies.TenantAdminOnly)]
    public class SystemSettingsController : ControllerBase
    {
        private readonly CreditFlowDbContext _context;

        public SystemSettingsController(CreditFlowDbContext context) => _context = context;

        [HttpGet]
        public async Task<IActionResult> GetAll(CancellationToken ct = default)
        {
            var items = await _context.SystemSettings.AsNoTracking()
                .Where(s => !s.IsDeleted)
                .OrderBy(s => s.Key)
                .Select(s => new { s.Id, s.Key, s.Value, s.Description, s.DataType, s.Active })
                .ToListAsync(ct);
            return Ok(items);
        }

        [HttpPut("{key}")]
        public async Task<IActionResult> Upsert(string key, [FromBody] UpdateSystemSettingRequest request, CancellationToken ct = default)
        {
            if (string.IsNullOrWhiteSpace(key) || request == null)
                return BadRequest(new { message = "Clave y valor son requeridos." });

            var normalizedKey = key.Trim();
            var existing = await _context.SystemSettings
                .FirstOrDefaultAsync(s => s.Key == normalizedKey && !s.IsDeleted, ct);
            if (existing == null)
                return NotFound(new { message = $"Configuración '{normalizedKey}' no encontrada." });

            existing.Value = request.Value?.Trim() ?? string.Empty;
            if (!string.IsNullOrWhiteSpace(request.Description))
                existing.Description = request.Description.Trim();
            await _context.SaveChangesAsync(ct);
            return Ok(new { existing.Id, existing.Key, existing.Value, existing.Description, existing.DataType });
        }
    }

    public sealed class UpdateSystemSettingRequest
    {
        public string Value { get; set; } = string.Empty;
        public string? Description { get; set; }
    }
}
