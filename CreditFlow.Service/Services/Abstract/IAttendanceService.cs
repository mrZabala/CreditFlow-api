using CreditFlow.BussinesLogic.Dtos.Attendance;

namespace CreditFlow.BussinesLogic.Services.Abstract
{
    public interface IAttendanceService
    {
        Task<MyAttendanceStatusDto> GetMyStatusAsync(CancellationToken cancellationToken = default);
        Task<MyAttendanceStatusDto> ClockInAsync(CancellationToken cancellationToken = default);
        Task<MyAttendanceStatusDto> ClockOutAsync(ClockOutRequestDto? request, CancellationToken cancellationToken = default);
        Task<MyAttendanceStatusDto> StartBreakAsync(StartBreakRequestDto request, CancellationToken cancellationToken = default);
        Task<MyAttendanceStatusDto> EndBreakAsync(CancellationToken cancellationToken = default);
        Task EnsureCollectorOperationalAsync(CancellationToken cancellationToken = default);

        // Supervisor (TenantAdmin) WFM operations
        Task<IReadOnlyList<AgentScheduleDto>> GetSchedulesAsync(CancellationToken cancellationToken = default);
        Task<AgentScheduleDto> UpsertScheduleAsync(int userId, UpsertAgentScheduleRequestDto request, CancellationToken cancellationToken = default);
        Task<IReadOnlyList<LiveAgentAttendanceDto>> GetLiveMonitorAsync(CancellationToken cancellationToken = default);
        Task RegisterNoticeAsync(RegisterAttendanceNoticeRequestDto request, CancellationToken cancellationToken = default);
        Task<AttendanceSummaryReportDto> GetSummaryAsync(string period = "day", CancellationToken cancellationToken = default);
        Task JustifyBreakAsync(int breakId, string? note, CancellationToken cancellationToken = default);
        Task JustifyLateAsync(int logId, string? note, CancellationToken cancellationToken = default);
    }
}
