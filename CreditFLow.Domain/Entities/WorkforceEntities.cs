using CreditFlow.Common.Enums;
using CreditFlow.Domain.Entities.Auth;

namespace CreditFlow.Domain.Entities
{
    public class AgentSchedule : BaseEntity, ITenantEntity
    {
        public int TenantId { get; set; }
        public Tenant Tenant { get; set; } = null!;
        public int UserId { get; set; }
        public User User { get; set; } = null!;
        public int? DayOfWeek { get; set; }
        public TimeSpan StartTime { get; set; } = new(8, 0, 0);
        public TimeSpan LunchStartTime { get; set; } = new(12, 0, 0);
        public int LunchDurationMinutes { get; set; } = 60;
        public TimeSpan EndTime { get; set; } = new(17, 0, 0);
        public int GracePeriodMinutes { get; set; } = 10;
        public int TimeZoneOffsetMinutes { get; set; } = -240; // UTC-4 (RD / AST)
    }

    public class AttendanceLog : BaseEntity, ITenantEntity
    {
        public int TenantId { get; set; }
        public Tenant Tenant { get; set; } = null!;
        public int UserId { get; set; }
        public User User { get; set; } = null!;
        public DateTime WorkDate { get; set; }
        public DateTime? ClockInAt { get; set; }
        public DateTime? ClockOutAt { get; set; }
        public int LateMinutes { get; set; }
        public int EarlyDepartureMinutes { get; set; }
        public AttendanceStatus Status { get; set; } = AttendanceStatus.Working;
        public AgentLiveStatus LiveStatus { get; set; } = AgentLiveStatus.Available;
        public DateTime? LastStatusChangeAt { get; set; }
        public bool PreRegisteredLateArrival { get; set; }
        public TimeSpan? ExpectedLateArrivalTime { get; set; }
        public string? LateNoticeReason { get; set; }
        public bool PreRegisteredEarlyExit { get; set; }
        public TimeSpan? AuthorizedEarlyExitTime { get; set; }
        public string? EarlyExitReason { get; set; }
        public string? ClockOutReason { get; set; }
        public bool IsLateJustified { get; set; }
        public int? ApprovedByUserId { get; set; }
        public DateTime? ApprovedAt { get; set; }
        public ICollection<AttendanceBreak> Breaks { get; set; } = new List<AttendanceBreak>();
    }

    public class AttendanceBreak : BaseEntity, ITenantEntity
    {
        public int TenantId { get; set; }
        public Tenant Tenant { get; set; } = null!;
        public int AttendanceLogId { get; set; }
        public AttendanceLog AttendanceLog { get; set; } = null!;
        public AttendanceBreakType Type { get; set; }
        public DateTime StartedAt { get; set; }
        public DateTime? EndedAt { get; set; }
        public int DurationSeconds { get; set; }
        public int AllowedMinutes { get; set; }
        public int ExcessMinutes { get; set; }
        public bool IsJustified { get; set; }
        public string? JustificationNote { get; set; }
        public int? ApprovedByUserId { get; set; }
        public DateTime? ApprovedAt { get; set; }
    }
}
