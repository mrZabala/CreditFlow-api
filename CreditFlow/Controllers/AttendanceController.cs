using CreditFlow.BussinesLogic.Dtos.Attendance;
using CreditFlow.BussinesLogic.Dtos.Bpo;
using CreditFlow.BussinesLogic.Services.Abstract;
using CreditFlow.Common.Constants;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CreditFlow.Controllers
{
    [ApiController]
    [Route("api/attendance")]
    [Authorize]
    public class AttendanceController : ControllerBase
    {
        private readonly IAttendanceService _service;
        private readonly IBpoCrmService _bpoService;
        public AttendanceController(IAttendanceService service, IBpoCrmService bpoService)
        {
            _service = service;
            _bpoService = bpoService;
        }

        // Collector self-service endpoints (UserId strictly derived from JWT)
        [HttpGet("my-status"), Authorize(Policy = SecurityPolicies.CanWorkAssignedPortfolio)]
        public Task<MyAttendanceStatusDto> MyStatus(CancellationToken cancellationToken)
            => _service.GetMyStatusAsync(cancellationToken);

        [HttpPatch("live-status"), Authorize(Policy = SecurityPolicies.CanWorkAssignedPortfolio)]
        public Task<LiveAgentStatusItemDto> UpdateLiveStatus([FromBody] UpdateLiveStatusRequestDto request, CancellationToken cancellationToken)
            => _bpoService.UpdateMyLiveStatusAsync(request.LiveStatus, cancellationToken);

        [HttpGet("live-board"), Authorize(Policy = SecurityPolicies.CanManageWfm)]
        public Task<IReadOnlyList<LiveAgentStatusItemDto>> LiveBoard(CancellationToken cancellationToken)
            => _bpoService.GetLiveTeamStatusBoardAsync(cancellationToken);

        [HttpPost("clock-in"), Authorize(Policy = SecurityPolicies.CanWorkAssignedPortfolio)]
        public Task<MyAttendanceStatusDto> ClockIn(CancellationToken cancellationToken)
            => _service.ClockInAsync(cancellationToken);

        [HttpPost("clock-out"), Authorize(Policy = SecurityPolicies.CanWorkAssignedPortfolio)]
        public Task<MyAttendanceStatusDto> ClockOut([FromBody] ClockOutRequestDto? request, CancellationToken cancellationToken)
            => _service.ClockOutAsync(request, cancellationToken);

        [HttpPost("breaks/start"), Authorize(Policy = SecurityPolicies.CanWorkAssignedPortfolio)]
        public Task<MyAttendanceStatusDto> StartBreak([FromBody] StartBreakRequestDto request, CancellationToken cancellationToken)
            => _service.StartBreakAsync(request, cancellationToken);

        [HttpPost("breaks/end"), Authorize(Policy = SecurityPolicies.CanWorkAssignedPortfolio)]
        public Task<MyAttendanceStatusDto> EndBreak(CancellationToken cancellationToken)
            => _service.EndBreakAsync(cancellationToken);

        // Supervisor (TenantAdmin / Supervisor / SuperAdmin) WFM endpoints
        [HttpGet("schedules"), Authorize(Policy = SecurityPolicies.CanManageWfm)]
        public Task<IReadOnlyList<AgentScheduleDto>> Schedules(CancellationToken cancellationToken)
            => _service.GetSchedulesAsync(cancellationToken);

        [HttpPut("schedules/{userId:int}"), Authorize(Policy = SecurityPolicies.CanManageWfm)]
        public Task<AgentScheduleDto> UpsertSchedule(int userId, [FromBody] UpsertAgentScheduleRequestDto request, CancellationToken cancellationToken)
            => _service.UpsertScheduleAsync(userId, request, cancellationToken);

        [HttpGet("live"), Authorize(Policy = SecurityPolicies.CanManageWfm)]
        public Task<IReadOnlyList<LiveAgentAttendanceDto>> LiveMonitor(CancellationToken cancellationToken)
            => _service.GetLiveMonitorAsync(cancellationToken);

        [HttpPost("notices"), Authorize(Policy = SecurityPolicies.CanManageWfm)]
        public async Task<IActionResult> RegisterNotice([FromBody] RegisterAttendanceNoticeRequestDto request, CancellationToken cancellationToken)
        {
            await _service.RegisterNoticeAsync(request, cancellationToken);
            return NoContent();
        }

        [HttpGet("summary"), Authorize(Policy = SecurityPolicies.CanManageWfm)]
        public Task<AttendanceSummaryReportDto> Summary([FromQuery] string period = "day", CancellationToken cancellationToken = default)
            => _service.GetSummaryAsync(period, cancellationToken);

        [HttpPost("breaks/{breakId:int}/justify"), Authorize(Policy = SecurityPolicies.CanManageWfm)]
        public async Task<IActionResult> JustifyBreak(int breakId, [FromQuery] string? note = null, CancellationToken cancellationToken = default)
        {
            await _service.JustifyBreakAsync(breakId, note, cancellationToken);
            return NoContent();
        }

        [HttpPost("logs/{logId:int}/justify-late"), Authorize(Policy = SecurityPolicies.CanManageWfm)]
        public async Task<IActionResult> JustifyLate(int logId, [FromQuery] string? note = null, CancellationToken cancellationToken = default)
        {
            await _service.JustifyLateAsync(logId, note, cancellationToken);
            return NoContent();
        }
    }
}
