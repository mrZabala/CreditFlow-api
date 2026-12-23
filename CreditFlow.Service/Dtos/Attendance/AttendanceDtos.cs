using CreditFlow.Common.Enums;

namespace CreditFlow.BussinesLogic.Dtos.Attendance
{
    public class AgentScheduleDto
    {
        public int Id { get; set; }
        public int UserId { get; set; }
        public string FullName { get; set; } = string.Empty;
        public string Username { get; set; } = string.Empty;
        public string? TeamName { get; set; }
        public int? DayOfWeek { get; set; }
        public string StartTime { get; set; } = "08:00";
        public string LunchStartTime { get; set; } = "12:00";
        public int LunchDurationMinutes { get; set; } = 60;
        public string EndTime { get; set; } = "17:00";
        public int GracePeriodMinutes { get; set; } = 10;
        public int TimeZoneOffsetMinutes { get; set; } = -240;
    }

    public class UpsertAgentScheduleRequestDto
    {
        public int? DayOfWeek { get; set; }
        public string StartTime { get; set; } = "08:00";
        public string LunchStartTime { get; set; } = "12:00";
        public int LunchDurationMinutes { get; set; } = 60;
        public string EndTime { get; set; } = "17:00";
        public int GracePeriodMinutes { get; set; } = 10;
        public int TimeZoneOffsetMinutes { get; set; } = -240;
    }

    public class AttendanceBreakDto
    {
        public int Id { get; set; }
        public int AttendanceLogId { get; set; }
        public AttendanceBreakType Type { get; set; }
        public DateTime StartedAt { get; set; }
        public DateTime? EndedAt { get; set; }
        public int DurationSeconds { get; set; }
        public int AllowedMinutes { get; set; }
        public int ExcessMinutes { get; set; }
        public bool IsJustified { get; set; }
        public string? JustificationNote { get; set; }
        public DateTime? ApprovedAt { get; set; }
    }

    public class MyAttendanceStatusDto
    {
        public DateTime ServerUtcNow { get; set; } = DateTime.UtcNow;
        public DateTime WorkDate { get; set; }
        public int? AttendanceLogId { get; set; }
        public bool IsClockedIn { get; set; }
        public bool IsClockedOut { get; set; }
        public DateTime? ClockInAt { get; set; }
        public DateTime? ClockOutAt { get; set; }
        public int LateMinutes { get; set; }
        public int EarlyDepartureMinutes { get; set; }
        public AttendanceStatus? Status { get; set; }
        public bool HasActiveBreak { get; set; }
        public AttendanceBreakDto? ActiveBreak { get; set; }
        public int CompletedBreakSeconds { get; set; }
        public int EffectiveWorkSeconds { get; set; }
        public bool PreRegisteredLateArrival { get; set; }
        public string? LateNoticeReason { get; set; }
        public bool PreRegisteredEarlyExit { get; set; }
        public string? AuthorizedEarlyExitTime { get; set; }
        public string? EarlyExitReason { get; set; }
        public AgentScheduleDto Schedule { get; set; } = new();
        public IReadOnlyList<AttendanceBreakDto> TodayBreaks { get; set; } = Array.Empty<AttendanceBreakDto>();
    }

    public class StartBreakRequestDto
    {
        public AttendanceBreakType Type { get; set; }
        public string? JustificationNote { get; set; }
    }

    public class ClockOutRequestDto
    {
        public string? Reason { get; set; }
    }

    public class RegisterAttendanceNoticeRequestDto
    {
        public int UserId { get; set; }
        public DateTime? WorkDate { get; set; }
        public bool IsLateArrival { get; set; }
        public string? ExpectedTime { get; set; }
        public string Reason { get; set; } = string.Empty;
    }

    public class LiveAgentAttendanceDto
    {
        public int UserId { get; set; }
        public string FullName { get; set; } = string.Empty;
        public string Username { get; set; } = string.Empty;
        public string? TeamName { get; set; }
        public string LiveState { get; set; } = "Offline"; // Working, OnBreak, ClockedOut, LateNotClockedIn, NotClockedIn
        public int? AttendanceLogId { get; set; }
        public DateTime? ClockInAt { get; set; }
        public DateTime? ClockOutAt { get; set; }
        public int LateMinutes { get; set; }
        public AttendanceBreakDto? ActiveBreak { get; set; }
        public string ScheduleStartTime { get; set; } = "08:00";
        public string ScheduleEndTime { get; set; } = "17:00";
        public int GracePeriodMinutes { get; set; } = 10;
        public bool PreRegisteredLateArrival { get; set; }
        public string? LateNoticeReason { get; set; }
        public bool PreRegisteredEarlyExit { get; set; }
        public string? EarlyExitReason { get; set; }
        public DateTime ServerUtcNow { get; set; } = DateTime.UtcNow;
    }

    public class AttendancePendingReviewItemDto
    {
        public string Kind { get; set; } = string.Empty; // "Late" | "Break"
        public int Id { get; set; }
        public int UserId { get; set; }
        public string FullName { get; set; } = string.Empty;
        public DateTime Date { get; set; }
        public string Category { get; set; } = string.Empty;
        public int Minutes { get; set; }
        public int ExcessMinutes { get; set; }
        public string? Note { get; set; }
    }

    public class AgentAttendanceSummaryRowDto
    {
        public int UserId { get; set; }
        public string FullName { get; set; } = string.Empty;
        public string Username { get; set; } = string.Empty;
        public string? TeamName { get; set; }
        public int DaysWorked { get; set; }
        public int TotalLateMinutes { get; set; }
        public int UnjustifiedLateMinutes { get; set; }
        public int LunchMinutes { get; set; }
        public int LunchExcessMinutes { get; set; }
        public int BathroomMinutes { get; set; }
        public int TechnicalIssueMinutes { get; set; }
        public int OtherBreakMinutes { get; set; }
        public int JustifiedBreakMinutes { get; set; }
        public int UnjustifiedBreakMinutes { get; set; }
    }

    public class AttendanceSummaryReportDto
    {
        public string Period { get; set; } = "day";
        public DateTime FromDate { get; set; }
        public DateTime ToDate { get; set; }
        public IReadOnlyList<AgentAttendanceSummaryRowDto> Agents { get; set; } = Array.Empty<AgentAttendanceSummaryRowDto>();
        public IReadOnlyList<AttendancePendingReviewItemDto> PendingReviews { get; set; } = Array.Empty<AttendancePendingReviewItemDto>();
    }
}
