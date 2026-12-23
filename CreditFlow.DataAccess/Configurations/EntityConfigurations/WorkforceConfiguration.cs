using CreditFlow.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CreditFlow.DataAccess.Configurations.EntityConfigurations
{
    public class AgentScheduleConfiguration : IEntityTypeConfiguration<AgentSchedule>
    {
        public void Configure(EntityTypeBuilder<AgentSchedule> builder)
        {
            builder.ToTable("AgentSchedules", "workforce");
            builder.HasKey(x => x.Id);
            builder.HasOne(x => x.Tenant).WithMany().HasForeignKey(x => x.TenantId).OnDelete(DeleteBehavior.Restrict);
            builder.HasOne(x => x.User).WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Restrict);
            builder.HasIndex(x => new { x.TenantId, x.UserId, x.DayOfWeek }).IsUnique().HasFilter("[IsDeleted] = 0");
        }
    }

    public class AttendanceLogConfiguration : IEntityTypeConfiguration<AttendanceLog>
    {
        public void Configure(EntityTypeBuilder<AttendanceLog> builder)
        {
            builder.ToTable("AttendanceLogs", "workforce");
            builder.HasKey(x => x.Id);
            builder.Property(x => x.LateNoticeReason).HasMaxLength(500);
            builder.Property(x => x.EarlyExitReason).HasMaxLength(500);
            builder.Property(x => x.ClockOutReason).HasMaxLength(500);
            builder.HasOne(x => x.Tenant).WithMany().HasForeignKey(x => x.TenantId).OnDelete(DeleteBehavior.Restrict);
            builder.HasOne(x => x.User).WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Restrict);
            builder.HasIndex(x => new { x.TenantId, x.UserId, x.WorkDate }).IsUnique().HasFilter("[IsDeleted] = 0");
        }
    }

    public class AttendanceBreakConfiguration : IEntityTypeConfiguration<AttendanceBreak>
    {
        public void Configure(EntityTypeBuilder<AttendanceBreak> builder)
        {
            builder.ToTable("AttendanceBreaks", "workforce");
            builder.HasKey(x => x.Id);
            builder.Property(x => x.JustificationNote).HasMaxLength(500);
            builder.HasOne(x => x.Tenant).WithMany().HasForeignKey(x => x.TenantId).OnDelete(DeleteBehavior.Restrict);
            builder.HasOne(x => x.AttendanceLog).WithMany(x => x.Breaks).HasForeignKey(x => x.AttendanceLogId).OnDelete(DeleteBehavior.Cascade);
            builder.HasIndex(x => new { x.TenantId, x.AttendanceLogId, x.StartedAt });
        }
    }
}
