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
    }
}
