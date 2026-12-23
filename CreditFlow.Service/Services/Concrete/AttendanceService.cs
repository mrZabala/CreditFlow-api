using CreditFlow.BussinesLogic.Dtos.Attendance;
using CreditFlow.BussinesLogic.Services.Abstract;
using CreditFlow.Common.Constants;
using CreditFlow.Common.Enums;
using CreditFlow.Common.Exceptions;
using CreditFlow.Common.Services;
using CreditFlow.DataAccess;
using CreditFlow.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using System.Globalization;
using System.Net;

namespace CreditFlow.BussinesLogic.Services.Concrete
{
    public class AttendanceService : IAttendanceService
    {
        private readonly CreditFlowDbContext _context;
        private readonly ICurrentUserService _currentUser;

        public AttendanceService(CreditFlowDbContext context, ICurrentUserService currentUser)
        {
            _context = context;
            _currentUser = currentUser;
        }

        public async Task<MyAttendanceStatusDto> GetMyStatusAsync(CancellationToken cancellationToken = default)
        {
            var tenantId = RequireTenant();
            var userId = RequireUser();
            var schedule = await GetEffectiveScheduleAsync(tenantId, userId, cancellationToken);
            var localNow = GetLocalNow(schedule.TimeZoneOffsetMinutes);
            var workDate = localNow.Date;

            var log = await _context.AttendanceLogs.AsNoTracking()
                .Include(x => x.Breaks)
                .FirstOrDefaultAsync(x => x.TenantId == tenantId && x.UserId == userId && x.WorkDate == workDate && !x.IsDeleted, cancellationToken);

            return BuildMyStatus(log, schedule, workDate);
        }

        public async Task<MyAttendanceStatusDto> ClockInAsync(CancellationToken cancellationToken = default)
        {
            var tenantId = RequireTenant();
            var userId = RequireUser();
            var schedule = await GetEffectiveScheduleAsync(tenantId, userId, cancellationToken);
            var utcNow = DateTime.UtcNow;
            var localNow = utcNow.AddMinutes(schedule.TimeZoneOffsetMinutes);
            var workDate = localNow.Date;

            var log = await _context.AttendanceLogs
                .Include(x => x.Breaks)
                .FirstOrDefaultAsync(x => x.TenantId == tenantId && x.UserId == userId && x.WorkDate == workDate && !x.IsDeleted, cancellationToken);

            if (log != null && log.ClockInAt.HasValue && !log.ClockOutAt.HasValue)
                return BuildMyStatus(log, schedule, workDate);

            var scheduledStartWithGrace = workDate.Add(schedule.StartTime).AddMinutes(schedule.GracePeriodMinutes);
            var lateMinutes = localNow > scheduledStartWithGrace
                ? (int)Math.Ceiling((localNow - scheduledStartWithGrace).TotalMinutes)
                : 0;

            if (log == null)
            {
                log = new AttendanceLog
                {
                    TenantId = tenantId,
                    UserId = userId,
                    WorkDate = workDate,
                    Active = true
                };
                _context.AttendanceLogs.Add(log);
            }

            log.ClockInAt = utcNow;
            log.ClockOutAt = null;
            log.LateMinutes = lateMinutes;
            if (lateMinutes > 0)
            {
                log.Status = log.PreRegisteredLateArrival ? AttendanceStatus.ExcusedLate : AttendanceStatus.Late;
                if (log.PreRegisteredLateArrival) log.IsLateJustified = true;
            }
            else
            {
                log.Status = AttendanceStatus.Working;
            }

            await _context.SaveChangesAsync(cancellationToken);
            return BuildMyStatus(log, schedule, workDate);
        }

        public async Task<MyAttendanceStatusDto> ClockOutAsync(ClockOutRequestDto? request, CancellationToken cancellationToken = default)
        {
            var tenantId = RequireTenant();
            var userId = RequireUser();
            var schedule = await GetEffectiveScheduleAsync(tenantId, userId, cancellationToken);
            var utcNow = DateTime.UtcNow;
            var localNow = utcNow.AddMinutes(schedule.TimeZoneOffsetMinutes);
            var workDate = localNow.Date;

            var log = await _context.AttendanceLogs
                .Include(x => x.Breaks)
                .FirstOrDefaultAsync(x => x.TenantId == tenantId && x.UserId == userId && x.WorkDate == workDate && !x.IsDeleted, cancellationToken)
                ?? throw new BusinessException("ATT_404", "No tienes una jornada activa hoy.", HttpStatusCode.BadRequest);

            if (!log.ClockInAt.HasValue || log.ClockOutAt.HasValue)
                throw new BusinessException("ATT_CLOSED", "Tu jornada ya fue finalizada.", HttpStatusCode.BadRequest);

            var scheduledEnd = workDate.Add(log.AuthorizedEarlyExitTime ?? schedule.EndTime);
            var earlyMinutes = localNow < scheduledEnd
                ? (int)Math.Ceiling((scheduledEnd - localNow).TotalMinutes)
                : 0;

            if (earlyMinutes > 5 && !log.PreRegisteredEarlyExit && string.IsNullOrWhiteSpace(request?.Reason))
                throw new BusinessException("ATT_EARLY_REASON", "Debes indicar el motivo para retirarte antes de tu hora de salida.", HttpStatusCode.BadRequest);

            // Close any open break automatically
            foreach (var openBreak in log.Breaks.Where(b => !b.EndedAt.HasValue && !b.IsDeleted))
            {
                CloseBreak(openBreak, utcNow);
            }

            log.ClockOutAt = utcNow;
            log.EarlyDepartureMinutes = earlyMinutes;
            log.ClockOutReason = request?.Reason?.Trim();
            log.Status = earlyMinutes > 5 && !log.PreRegisteredEarlyExit
                ? AttendanceStatus.EarlyExit
                : (log.LateMinutes > 0 && !log.IsLateJustified ? AttendanceStatus.Late : AttendanceStatus.OnTime);

            await _context.SaveChangesAsync(cancellationToken);
            return BuildMyStatus(log, schedule, workDate);
        }

        public async Task<MyAttendanceStatusDto> StartBreakAsync(StartBreakRequestDto request, CancellationToken cancellationToken = default)
        {
            var tenantId = RequireTenant();
            var userId = RequireUser();
            var schedule = await GetEffectiveScheduleAsync(tenantId, userId, cancellationToken);
            var utcNow = DateTime.UtcNow;
            var workDate = utcNow.AddMinutes(schedule.TimeZoneOffsetMinutes).Date;

            var log = await _context.AttendanceLogs
                .Include(x => x.Breaks)
                .FirstOrDefaultAsync(x => x.TenantId == tenantId && x.UserId == userId && x.WorkDate == workDate && !x.IsDeleted, cancellationToken);

            if (log == null || !log.ClockInAt.HasValue || log.ClockOutAt.HasValue)
                throw new BusinessException("ATTENDANCE_REQUIRED", "Debes iniciar tu jornada antes de registrar una pausa.", HttpStatusCode.Forbidden);

            if ((request.Type == AttendanceBreakType.TechnicalIssue || request.Type == AttendanceBreakType.Other) &&
                string.IsNullOrWhiteSpace(request.JustificationNote))
            {
                throw new BusinessException("BREAK_REASON_REQUIRED", "Debes escribir un motivo o detalle para esta interrupción.", HttpStatusCode.BadRequest);
            }

            // Close any previous open break before starting a new one
            foreach (var openBreak in log.Breaks.Where(b => !b.EndedAt.HasValue && !b.IsDeleted))
            {
                CloseBreak(openBreak, utcNow);
            }

            var allowedMinutes = request.Type switch
            {
                AttendanceBreakType.Lunch => schedule.LunchDurationMinutes,
                AttendanceBreakType.Bathroom => 15,
                AttendanceBreakType.Meeting => 60,
                _ => 0
            };

            log.Breaks.Add(new AttendanceBreak
            {
                TenantId = tenantId,
                AttendanceLogId = log.Id,
                Type = request.Type,
                StartedAt = utcNow,
                AllowedMinutes = allowedMinutes,
                IsJustified = request.Type == AttendanceBreakType.Meeting,
                JustificationNote = request.JustificationNote?.Trim(),
                Active = true
            });

            await _context.SaveChangesAsync(cancellationToken);
            return BuildMyStatus(log, schedule, workDate);
        }

        public async Task<MyAttendanceStatusDto> EndBreakAsync(CancellationToken cancellationToken = default)
        {
            var tenantId = RequireTenant();
            var userId = RequireUser();
            var schedule = await GetEffectiveScheduleAsync(tenantId, userId, cancellationToken);
            var utcNow = DateTime.UtcNow;
            var workDate = utcNow.AddMinutes(schedule.TimeZoneOffsetMinutes).Date;

            var log = await _context.AttendanceLogs
                .Include(x => x.Breaks)
                .FirstOrDefaultAsync(x => x.TenantId == tenantId && x.UserId == userId && x.WorkDate == workDate && !x.IsDeleted, cancellationToken)
                ?? throw new BusinessException("ATT_404", "No tienes una jornada activa hoy.", HttpStatusCode.BadRequest);

            var openBreaks = log.Breaks.Where(b => !b.EndedAt.HasValue && !b.IsDeleted).ToList();
            foreach (var brk in openBreaks)
                CloseBreak(brk, utcNow);

            await _context.SaveChangesAsync(cancellationToken);
            return BuildMyStatus(log, schedule, workDate);
        }

        public async Task EnsureCollectorOperationalAsync(CancellationToken cancellationToken = default)
        {
            if (_currentUser.Role != AppRoles.Collector)
                return;

            var tenantId = RequireTenant();
            var userId = RequireUser();
            var schedule = await GetEffectiveScheduleAsync(tenantId, userId, cancellationToken);
            var workDate = GetLocalNow(schedule.TimeZoneOffsetMinutes).Date;

            var log = await _context.AttendanceLogs.AsNoTracking()
                .Include(x => x.Breaks)
                .FirstOrDefaultAsync(x => x.TenantId == tenantId && x.UserId == userId && x.WorkDate == workDate && !x.IsDeleted, cancellationToken);

            if (log == null || !log.ClockInAt.HasValue || log.ClockOutAt.HasValue)
                throw new BusinessException("ATTENDANCE_REQUIRED", "Debes iniciar tu jornada (Clock-In) antes de gestionar casos o registrar pagos.", HttpStatusCode.Forbidden);

            if (log.Breaks.Any(b => !b.EndedAt.HasValue && !b.IsDeleted))
                throw new BusinessException("ON_BREAK", "Tienes una pausa activa. Presiona 'Volver a mi puesto / Reanudar trabajo' para continuar gestionando.", HttpStatusCode.Forbidden);
        }

        public async Task<IReadOnlyList<AgentScheduleDto>> GetSchedulesAsync(CancellationToken cancellationToken = default)
        {
            var tenantId = RequireTenant();
            var collectors = await _context.Users.AsNoTracking()
                .Include(x => x.Role)
                .Include(x => x.Team)
                .Where(x => x.TenantId == tenantId && !x.IsDeleted && x.Active && x.Role.Name == AppRoles.Collector)
                .OrderBy(x => x.FullName)
                .ToListAsync(cancellationToken);

            var schedules = await _context.AgentSchedules.AsNoTracking()
                .Where(x => x.TenantId == tenantId && !x.IsDeleted && x.DayOfWeek == null)
                .ToDictionaryAsync(x => x.UserId, cancellationToken);

            return collectors.Select(u =>
            {
                schedules.TryGetValue(u.Id, out var s);
                return new AgentScheduleDto
                {
                    Id = s?.Id ?? 0,
                    UserId = u.Id,
                    FullName = u.FullName,
                    Username = u.Username,
                    TeamName = u.Team?.Name,
                    StartTime = FormatTime(s?.StartTime ?? new TimeSpan(8, 0, 0)),
                    LunchStartTime = FormatTime(s?.LunchStartTime ?? new TimeSpan(12, 0, 0)),
                    LunchDurationMinutes = s?.LunchDurationMinutes ?? 60,
                    EndTime = FormatTime(s?.EndTime ?? new TimeSpan(17, 0, 0)),
                    GracePeriodMinutes = s?.GracePeriodMinutes ?? 10,
                    TimeZoneOffsetMinutes = s?.TimeZoneOffsetMinutes ?? -240
                };
            }).ToList();
        }

        public async Task<AgentScheduleDto> UpsertScheduleAsync(int userId, UpsertAgentScheduleRequestDto request, CancellationToken cancellationToken = default)
        {
            var tenantId = RequireTenant();
            var user = await _context.Users.Include(x => x.Role).Include(x => x.Team)
                .FirstOrDefaultAsync(x => x.Id == userId && x.TenantId == tenantId && !x.IsDeleted, cancellationToken)
                ?? throw new BusinessException("USER_404", "Agente no encontrado en tu empresa.", HttpStatusCode.NotFound);

            if (!TimeSpan.TryParseExact(request.StartTime, @"hh\:mm", CultureInfo.InvariantCulture, out var start))
                throw new BusinessException("SCHED_001", "Hora de entrada inválida (formato HH:mm).", HttpStatusCode.BadRequest);
            if (!TimeSpan.TryParseExact(request.LunchStartTime, @"hh\:mm", CultureInfo.InvariantCulture, out var lunch))
                throw new BusinessException("SCHED_002", "Hora de almuerzo inválida (formato HH:mm).", HttpStatusCode.BadRequest);
            if (!TimeSpan.TryParseExact(request.EndTime, @"hh\:mm", CultureInfo.InvariantCulture, out var end) || end <= start)
                throw new BusinessException("SCHED_003", "Hora de salida inválida o menor que la hora de entrada.", HttpStatusCode.BadRequest);

            var schedule = await _context.AgentSchedules
                .FirstOrDefaultAsync(x => x.TenantId == tenantId && x.UserId == userId && x.DayOfWeek == request.DayOfWeek && !x.IsDeleted, cancellationToken);

            if (schedule == null)
            {
                schedule = new AgentSchedule { TenantId = tenantId, UserId = userId, DayOfWeek = request.DayOfWeek, Active = true };
                _context.AgentSchedules.Add(schedule);
            }

            schedule.StartTime = start;
            schedule.LunchStartTime = lunch;
            schedule.LunchDurationMinutes = Math.Clamp(request.LunchDurationMinutes, 15, 180);
            schedule.EndTime = end;
            schedule.GracePeriodMinutes = Math.Clamp(request.GracePeriodMinutes, 0, 60);
            schedule.TimeZoneOffsetMinutes = request.TimeZoneOffsetMinutes;

            await _context.SaveChangesAsync(cancellationToken);

            return new AgentScheduleDto
            {
                Id = schedule.Id,
                UserId = user.Id,
                FullName = user.FullName,
                Username = user.Username,
                TeamName = user.Team?.Name,
                DayOfWeek = schedule.DayOfWeek,
                StartTime = FormatTime(schedule.StartTime),
                LunchStartTime = FormatTime(schedule.LunchStartTime),
                LunchDurationMinutes = schedule.LunchDurationMinutes,
                EndTime = FormatTime(schedule.EndTime),
                GracePeriodMinutes = schedule.GracePeriodMinutes,
                TimeZoneOffsetMinutes = schedule.TimeZoneOffsetMinutes
            };
        }

        public async Task<IReadOnlyList<LiveAgentAttendanceDto>> GetLiveMonitorAsync(CancellationToken cancellationToken = default)
        {
            var tenantId = RequireTenant();
            var utcNow = DateTime.UtcNow;

            var collectors = await _context.Users.AsNoTracking()
                .Include(x => x.Role)
                .Include(x => x.Team)
                .Where(x => x.TenantId == tenantId && !x.IsDeleted && x.Active && x.Role.Name == AppRoles.Collector)
                .OrderBy(x => x.FullName)
                .ToListAsync(cancellationToken);

            var schedules = await _context.AgentSchedules.AsNoTracking()
                .Where(x => x.TenantId == tenantId && !x.IsDeleted && x.DayOfWeek == null)
                .ToDictionaryAsync(x => x.UserId, cancellationToken);

            var todayDefault = utcNow.AddMinutes(-240).Date;
            var logs = await _context.AttendanceLogs.AsNoTracking()
                .Include(x => x.Breaks)
                .Where(x => x.TenantId == tenantId && !x.IsDeleted && x.WorkDate >= todayDefault.AddDays(-1) && x.WorkDate <= todayDefault.AddDays(1))
                .ToListAsync(cancellationToken);

            return collectors.Select(u =>
            {
                schedules.TryGetValue(u.Id, out var s);
                var offset = s?.TimeZoneOffsetMinutes ?? -240;
                var startTime = s?.StartTime ?? new TimeSpan(8, 0, 0);
                var endTime = s?.EndTime ?? new TimeSpan(17, 0, 0);
                var grace = s?.GracePeriodMinutes ?? 10;
                var localNow = utcNow.AddMinutes(offset);
                var workDate = localNow.Date;
                var log = logs.FirstOrDefault(l => l.UserId == u.Id && l.WorkDate == workDate);
                var activeBreak = log?.Breaks.FirstOrDefault(b => !b.EndedAt.HasValue && !b.IsDeleted);

                string liveState;
                if (log?.ClockInAt != null && log.ClockOutAt == null)
                    liveState = activeBreak != null ? "OnBreak" : "Working";
                else if (log?.ClockOutAt != null)
                    liveState = "ClockedOut";
                else if (localNow > workDate.Add(startTime).AddMinutes(grace))
                    liveState = "LateNotClockedIn";
                else
                    liveState = "NotClockedIn";

                return new LiveAgentAttendanceDto
                {
                    UserId = u.Id,
                    FullName = u.FullName,
                    Username = u.Username,
                    TeamName = u.Team?.Name,
                    LiveState = liveState,
                    AttendanceLogId = log?.Id,
                    ClockInAt = log?.ClockInAt,
                    ClockOutAt = log?.ClockOutAt,
                    LateMinutes = log?.LateMinutes ?? 0,
                    ActiveBreak = activeBreak != null ? MapBreak(activeBreak, utcNow) : null,
                    ScheduleStartTime = FormatTime(startTime),
                    ScheduleEndTime = FormatTime(endTime),
                    GracePeriodMinutes = grace,
                    PreRegisteredLateArrival = log?.PreRegisteredLateArrival ?? false,
                    LateNoticeReason = log?.LateNoticeReason,
                    PreRegisteredEarlyExit = log?.PreRegisteredEarlyExit ?? false,
                    EarlyExitReason = log?.EarlyExitReason,
                    ServerUtcNow = utcNow
                };
            }).ToList();
        }

        public async Task RegisterNoticeAsync(RegisterAttendanceNoticeRequestDto request, CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(request.Reason))
                throw new BusinessException("ATT_NOTICE_001", "El motivo de la novedad es obligatorio.", HttpStatusCode.BadRequest);

            var tenantId = RequireTenant();
            var user = await _context.Users.FirstOrDefaultAsync(x => x.Id == request.UserId && x.TenantId == tenantId && !x.IsDeleted, cancellationToken)
                ?? throw new BusinessException("USER_404", "Agente no encontrado en tu empresa.", HttpStatusCode.NotFound);

            var schedule = await GetEffectiveScheduleAsync(tenantId, user.Id, cancellationToken);
            var workDate = (request.WorkDate ?? GetLocalNow(schedule.TimeZoneOffsetMinutes)).Date;

            var log = await _context.AttendanceLogs
                .FirstOrDefaultAsync(x => x.TenantId == tenantId && x.UserId == user.Id && x.WorkDate == workDate && !x.IsDeleted, cancellationToken);

            if (log == null)
            {
                log = new AttendanceLog
                {
                    TenantId = tenantId,
                    UserId = user.Id,
                    WorkDate = workDate,
                    Status = AttendanceStatus.Absent,
                    Active = true
                };
                _context.AttendanceLogs.Add(log);
            }

            TimeSpan? parsedTime = !string.IsNullOrWhiteSpace(request.ExpectedTime) &&
                TimeSpan.TryParseExact(request.ExpectedTime, @"hh\:mm", CultureInfo.InvariantCulture, out var t) ? t : null;

            if (request.IsLateArrival)
            {
                log.PreRegisteredLateArrival = true;
                log.ExpectedLateArrivalTime = parsedTime;
                log.LateNoticeReason = request.Reason.Trim();
                log.IsLateJustified = true;
            }
            else
            {
                log.PreRegisteredEarlyExit = true;
                log.AuthorizedEarlyExitTime = parsedTime;
                log.EarlyExitReason = request.Reason.Trim();
            }

            log.ApprovedByUserId = RequireUser();
            log.ApprovedAt = DateTime.UtcNow;

            await _context.SaveChangesAsync(cancellationToken);
        }

        public async Task<AttendanceSummaryReportDto> GetSummaryAsync(string period = "day", CancellationToken cancellationToken = default)
        {
            var tenantId = RequireTenant();
            var utcNow = DateTime.UtcNow;
            var today = utcNow.AddMinutes(-240).Date;
            var normalized = (period ?? "day").Trim().ToLowerInvariant();
            var fromDate = normalized switch
            {
                "week" => today.AddDays(-6),
                "month" => new DateTime(today.Year, today.Month, 1),
                _ => today
            };

            var collectors = await _context.Users.AsNoTracking()
                .Include(x => x.Role)
                .Include(x => x.Team)
                .Where(x => x.TenantId == tenantId && !x.IsDeleted && x.Active && x.Role.Name == AppRoles.Collector)
                .OrderBy(x => x.FullName)
                .ToListAsync(cancellationToken);

            var logs = await _context.AttendanceLogs.AsNoTracking()
                .Include(x => x.Breaks)
                .Where(x => x.TenantId == tenantId && !x.IsDeleted && x.WorkDate >= fromDate && x.WorkDate <= today)
                .ToListAsync(cancellationToken);

            var rows = new List<AgentAttendanceSummaryRowDto>();
            var pendingReviews = new List<AttendancePendingReviewItemDto>();

            foreach (var u in collectors)
            {
                var userLogs = logs.Where(l => l.UserId == u.Id).ToList();
                var userBreaks = userLogs.SelectMany(l => l.Breaks.Where(b => !b.IsDeleted)).ToList();

                int BreakMinutes(IEnumerable<AttendanceBreak> list) =>
                    list.Sum(b => (int)Math.Ceiling((b.EndedAt.HasValue ? b.DurationSeconds : Math.Max(0, (utcNow - b.StartedAt).TotalSeconds)) / 60.0));

                rows.Add(new AgentAttendanceSummaryRowDto
                {
                    UserId = u.Id,
                    FullName = u.FullName,
                    Username = u.Username,
                    TeamName = u.Team?.Name,
                    DaysWorked = userLogs.Count(l => l.ClockInAt.HasValue),
                    TotalLateMinutes = userLogs.Sum(l => l.LateMinutes),
                    UnjustifiedLateMinutes = userLogs.Where(l => !l.IsLateJustified).Sum(l => l.LateMinutes),
                    LunchMinutes = BreakMinutes(userBreaks.Where(b => b.Type == AttendanceBreakType.Lunch)),
                    LunchExcessMinutes = userBreaks.Where(b => b.Type == AttendanceBreakType.Lunch).Sum(b => b.ExcessMinutes),
                    BathroomMinutes = BreakMinutes(userBreaks.Where(b => b.Type == AttendanceBreakType.Bathroom)),
                    TechnicalIssueMinutes = BreakMinutes(userBreaks.Where(b => b.Type == AttendanceBreakType.TechnicalIssue)),
                    OtherBreakMinutes = BreakMinutes(userBreaks.Where(b => b.Type is AttendanceBreakType.Other or AttendanceBreakType.Personal)),
                    JustifiedBreakMinutes = BreakMinutes(userBreaks.Where(b => b.IsJustified)),
                    UnjustifiedBreakMinutes = BreakMinutes(userBreaks.Where(b => !b.IsJustified && b.Type != AttendanceBreakType.Lunch))
                });

                foreach (var l in userLogs.Where(l => l.LateMinutes > 0 && !l.IsLateJustified))
                {
                    pendingReviews.Add(new AttendancePendingReviewItemDto
                    {
                        Kind = "Late",
                        Id = l.Id,
                        UserId = u.Id,
                        FullName = u.FullName,
                        Date = l.WorkDate,
                        Category = "Tardanza",
                        Minutes = l.LateMinutes,
                        ExcessMinutes = l.LateMinutes,
                        Note = l.LateNoticeReason
                    });
                }

                foreach (var b in userBreaks.Where(b => !b.IsJustified && (b.ExcessMinutes > 0 || b.Type is AttendanceBreakType.TechnicalIssue or AttendanceBreakType.Other)))
                {
                    var mins = (int)Math.Ceiling((b.EndedAt.HasValue ? b.DurationSeconds : Math.Max(0, (utcNow - b.StartedAt).TotalSeconds)) / 60.0);
                    pendingReviews.Add(new AttendancePendingReviewItemDto
                    {
                        Kind = "Break",
                        Id = b.Id,
                        UserId = u.Id,
                        FullName = u.FullName,
                        Date = b.StartedAt,
                        Category = b.Type.ToString(),
                        Minutes = mins,
                        ExcessMinutes = b.ExcessMinutes,
                        Note = b.JustificationNote
                    });
                }
            }

            return new AttendanceSummaryReportDto
            {
                Period = normalized,
                FromDate = fromDate,
                ToDate = today,
                Agents = rows,
                PendingReviews = pendingReviews.OrderByDescending(x => x.Date).ToList()
            };
        }

        public async Task JustifyBreakAsync(int breakId, string? note, CancellationToken cancellationToken = default)
        {
            var tenantId = RequireTenant();
            var brk = await _context.AttendanceBreaks
                .FirstOrDefaultAsync(x => x.Id == breakId && x.TenantId == tenantId && !x.IsDeleted, cancellationToken)
                ?? throw new BusinessException("ATT_BREAK_404", "Interrupción no encontrada.", HttpStatusCode.NotFound);

            brk.IsJustified = true;
            if (!string.IsNullOrWhiteSpace(note)) brk.JustificationNote = note.Trim();
            brk.ApprovedByUserId = RequireUser();
            brk.ApprovedAt = DateTime.UtcNow;

            _context.PortfolioAuditLogs.Add(new PortfolioAuditLog
            {
                TenantId = tenantId,
                ActionType = "AttendanceBreakJustified",
                PreviousValue = brk.Type.ToString(),
                NewValue = "Justified",
                Reason = note ?? brk.JustificationNote ?? "Interrupción aprobada por supervisor.",
                PerformedBy = _currentUser.Username ?? "admin",
                PerformedAt = DateTime.UtcNow
            });
            await _context.SaveChangesAsync(cancellationToken);
        }

        public async Task JustifyLateAsync(int logId, string? note, CancellationToken cancellationToken = default)
        {
            var tenantId = RequireTenant();
            var log = await _context.AttendanceLogs
                .FirstOrDefaultAsync(x => x.Id == logId && x.TenantId == tenantId && !x.IsDeleted, cancellationToken)
                ?? throw new BusinessException("ATT_LOG_404", "Registro de asistencia no encontrado.", HttpStatusCode.NotFound);

            log.IsLateJustified = true;
            log.Status = AttendanceStatus.ExcusedLate;
            if (!string.IsNullOrWhiteSpace(note)) log.LateNoticeReason = note.Trim();
            log.ApprovedByUserId = RequireUser();
            log.ApprovedAt = DateTime.UtcNow;

            _context.PortfolioAuditLogs.Add(new PortfolioAuditLog
            {
                TenantId = tenantId,
                ActionType = "AttendanceLateJustified",
                PreviousValue = $"{log.LateMinutes}m Late",
                NewValue = "ExcusedLate",
                Reason = note ?? log.LateNoticeReason ?? "Tardanza justificada por supervisor.",
                PerformedBy = _currentUser.Username ?? "admin",
                PerformedAt = DateTime.UtcNow
            });
            await _context.SaveChangesAsync(cancellationToken);
        }

        private async Task<AgentSchedule> GetEffectiveScheduleAsync(int tenantId, int userId, CancellationToken cancellationToken)
        {
            var schedule = await _context.AgentSchedules.AsNoTracking()
                .FirstOrDefaultAsync(x => x.TenantId == tenantId && x.UserId == userId && x.DayOfWeek == null && !x.IsDeleted, cancellationToken);

            return schedule ?? new AgentSchedule
            {
                TenantId = tenantId,
                UserId = userId,
                StartTime = new TimeSpan(8, 0, 0),
                LunchStartTime = new TimeSpan(12, 0, 0),
                LunchDurationMinutes = 60,
                EndTime = new TimeSpan(17, 0, 0),
                GracePeriodMinutes = 10,
                TimeZoneOffsetMinutes = -240
            };
        }

        private static void CloseBreak(AttendanceBreak brk, DateTime utcNow)
        {
            brk.EndedAt = utcNow;
            brk.DurationSeconds = Math.Max(0, (int)Math.Floor((utcNow - brk.StartedAt).TotalSeconds));
            var minutes = (int)Math.Ceiling(brk.DurationSeconds / 60.0);
            brk.ExcessMinutes = brk.AllowedMinutes > 0 ? Math.Max(0, minutes - brk.AllowedMinutes) : 0;
        }

        private static MyAttendanceStatusDto BuildMyStatus(AttendanceLog? log, AgentSchedule schedule, DateTime workDate)
        {
            var utcNow = DateTime.UtcNow;
            var breaks = log?.Breaks.Where(b => !b.IsDeleted).OrderByDescending(b => b.StartedAt).ToList() ?? new();
            var activeBreak = breaks.FirstOrDefault(b => !b.EndedAt.HasValue);
            var completedBreakSeconds = breaks.Where(b => b.EndedAt.HasValue).Sum(b => b.DurationSeconds);
            var activeBreakSeconds = activeBreak != null ? Math.Max(0, (int)Math.Floor((utcNow - activeBreak.StartedAt).TotalSeconds)) : 0;

            var totalElapsed = 0;
            if (log?.ClockInAt != null)
            {
                var endRef = log.ClockOutAt ?? utcNow;
                totalElapsed = Math.Max(0, (int)Math.Floor((endRef - log.ClockInAt.Value).TotalSeconds));
            }

            return new MyAttendanceStatusDto
            {
                ServerUtcNow = utcNow,
                WorkDate = workDate,
                AttendanceLogId = log?.Id,
                IsClockedIn = log?.ClockInAt != null && log.ClockOutAt == null,
                IsClockedOut = log?.ClockOutAt != null,
                ClockInAt = log?.ClockInAt,
                ClockOutAt = log?.ClockOutAt,
                LateMinutes = log?.LateMinutes ?? 0,
                EarlyDepartureMinutes = log?.EarlyDepartureMinutes ?? 0,
                Status = log?.Status,
                HasActiveBreak = activeBreak != null,
                ActiveBreak = activeBreak != null ? MapBreak(activeBreak, utcNow) : null,
                CompletedBreakSeconds = completedBreakSeconds,
                EffectiveWorkSeconds = Math.Max(0, totalElapsed - completedBreakSeconds - activeBreakSeconds),
                PreRegisteredLateArrival = log?.PreRegisteredLateArrival ?? false,
                LateNoticeReason = log?.LateNoticeReason,
                PreRegisteredEarlyExit = log?.PreRegisteredEarlyExit ?? false,
                AuthorizedEarlyExitTime = log?.AuthorizedEarlyExitTime.HasValue == true ? FormatTime(log.AuthorizedEarlyExitTime.Value) : null,
                EarlyExitReason = log?.EarlyExitReason,
                Schedule = new AgentScheduleDto
                {
                    Id = schedule.Id,
                    UserId = schedule.UserId,
                    StartTime = FormatTime(schedule.StartTime),
                    LunchStartTime = FormatTime(schedule.LunchStartTime),
                    LunchDurationMinutes = schedule.LunchDurationMinutes,
                    EndTime = FormatTime(schedule.EndTime),
                    GracePeriodMinutes = schedule.GracePeriodMinutes,
                    TimeZoneOffsetMinutes = schedule.TimeZoneOffsetMinutes
                },
                TodayBreaks = breaks.Select(b => MapBreak(b, utcNow)).ToList()
            };
        }

        private static AttendanceBreakDto MapBreak(AttendanceBreak b, DateTime utcNow) => new()
        {
            Id = b.Id,
            AttendanceLogId = b.AttendanceLogId,
            Type = b.Type,
            StartedAt = b.StartedAt,
            EndedAt = b.EndedAt,
            DurationSeconds = b.EndedAt.HasValue ? b.DurationSeconds : Math.Max(0, (int)Math.Floor((utcNow - b.StartedAt).TotalSeconds)),
            AllowedMinutes = b.AllowedMinutes,
            ExcessMinutes = b.ExcessMinutes,
            IsJustified = b.IsJustified,
            JustificationNote = b.JustificationNote,
            ApprovedAt = b.ApprovedAt
        };

        private static DateTime GetLocalNow(int offsetMinutes) => DateTime.UtcNow.AddMinutes(offsetMinutes);
        private static string FormatTime(TimeSpan ts) => $"{ts.Hours:00}:{ts.Minutes:00}";
        private int RequireTenant() => _currentUser.TenantId ?? throw new BusinessException("TENANT_CONTEXT_REQUIRED", "El tenant activo es obligatorio.", HttpStatusCode.Forbidden);
        private int RequireUser() => _currentUser.UserId ?? throw new BusinessException("AUTH_REQUIRED", "El usuario autenticado es obligatorio.", HttpStatusCode.Unauthorized);
    }
}
