using CreditFlow.Common.Constants;
using CreditFlow.Common.Models;
using CreditFlow.DataAccess;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CreditFlow.Controllers
{
    [ApiController]
    [Route("api/notifications")]
    [Authorize(Policy = SecurityPolicies.CanViewReports)]
    public class NotificationsController : ControllerBase
    {
        private readonly CreditFlowDbContext _context;

        public NotificationsController(CreditFlowDbContext context) => _context = context;

        [HttpGet("paged")]
        public async Task<ActionResult<PagedResponseDto<object>>> GetPaged(
            [FromQuery] int pageNumber = 1,
            [FromQuery] int pageSize = 20,
            [FromQuery] string? status = null,
            CancellationToken ct = default)
        {
            pageNumber = Math.Max(1, pageNumber);
            pageSize = Math.Clamp(pageSize, 1, 100);

            var query = _context.NotificationLogs.AsNoTracking()
                .Where(n => !n.IsDeleted);

            if (!string.IsNullOrWhiteSpace(status))
                query = query.Where(n => n.Status == status.Trim());

            var totalCount = await query.CountAsync(ct);
            var items = await query
                .OrderByDescending(n => n.CreationDate)
                .Skip((pageNumber - 1) * pageSize)
                .Take(pageSize)
                .Select(n => new
                {
                    n.Id,
                    n.ClientId,
                    n.LoanId,
                    Channel = n.Channel.ToString(),
                    n.Recipient,
                    n.Subject,
                    n.Message,
                    n.Status,
                    IsRead = n.Status == "Read",
                    n.SentAt,
                    n.CreationDate,
                    n.ErrorMessage
                })
                .ToListAsync(ct);

            return Ok(new PagedResponseDto<object>
            {
                Items = items.Cast<object>().ToList(),
                PageNumber = pageNumber,
                PageSize = pageSize,
                TotalCount = totalCount
            });
        }

        [HttpGet("unread-count")]
        public async Task<IActionResult> UnreadCount(CancellationToken ct = default)
        {
            var count = await _context.NotificationLogs.AsNoTracking()
                .CountAsync(n => !n.IsDeleted && n.Status != "Read", ct);
            return Ok(new { unreadCount = count });
        }

        [HttpPatch("{id:int}/read")]
        public async Task<IActionResult> MarkRead(int id, CancellationToken ct = default)
        {
            var item = await _context.NotificationLogs
                .FirstOrDefaultAsync(n => n.Id == id && !n.IsDeleted, ct);
            if (item == null) return NotFound();

            item.Status = "Read";
            item.SentAt ??= DateTime.UtcNow;
            await _context.SaveChangesAsync(ct);
            return NoContent();
        }

        [HttpPatch("read-all")]
        public async Task<IActionResult> MarkAllRead(CancellationToken ct = default)
        {
            var items = await _context.NotificationLogs
                .Where(n => !n.IsDeleted && n.Status != "Read")
                .ToListAsync(ct);
            var now = DateTime.UtcNow;
            foreach (var item in items)
            {
                item.Status = "Read";
                item.SentAt ??= now;
            }
            await _context.SaveChangesAsync(ct);
            return Ok(new { updated = items.Count });
        }

        [HttpPost("send")]
        public async Task<IActionResult> SendManual([FromBody] SendNotificationRequest req, CancellationToken ct = default)
        {
            if (req == null || string.IsNullOrWhiteSpace(req.Recipient) || string.IsNullOrWhiteSpace(req.Message))
                return BadRequest(new { message = "Destinatario y mensaje son obligatorios." });

            var tenantClaim = User.FindFirst("TenantId")?.Value;
            if (!int.TryParse(tenantClaim, out var tenantId) || tenantId <= 0)
                return Forbid();

            var channel = Enum.TryParse<CreditFlow.Common.Enums.CollectionChannel>(req.Channel, true, out var ch)
                ? ch
                : CreditFlow.Common.Enums.CollectionChannel.Email;

            var log = new CreditFlow.Domain.Entities.NotificationLog
            {
                TenantId = tenantId,
                ClientId = req.ClientId,
                LoanId = req.LoanId,
                Channel = channel,
                Recipient = req.Recipient.Trim(),
                Subject = string.IsNullOrWhiteSpace(req.Subject) ? "Notificación CreditFlow" : req.Subject.Trim(),
                Message = req.Message.Trim(),
                Status = "Queued",
                Active = true
            };
            _context.NotificationLogs.Add(log);
            await _context.SaveChangesAsync(ct);
            return Ok(new { log.Id, log.Status });
        }

        [HttpPost("{id:int}/retry")]
        public async Task<IActionResult> Retry(int id, CancellationToken ct = default)
        {
            var item = await _context.NotificationLogs.FirstOrDefaultAsync(n => n.Id == id && !n.IsDeleted, ct);
            if (item == null) return NotFound();
            item.Status = "Queued";
            item.ErrorMessage = null;
            await _context.SaveChangesAsync(ct);
            return Ok(new { item.Id, item.Status });
        }
    }

    public sealed class SendNotificationRequest
    {
        public int ClientId { get; set; }
        public int? LoanId { get; set; }
        public string Channel { get; set; } = "Email";
        public string Recipient { get; set; } = string.Empty;
        public string? Subject { get; set; }
        public string Message { get; set; } = string.Empty;
    }
}
