using CreditFlow.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CreditFlow.DataAccess.Configurations.EntityConfigurations
{
    public class NotificationLogConfiguration : IEntityTypeConfiguration<NotificationLog>
    {
        public void Configure(EntityTypeBuilder<NotificationLog> builder)
        {
            builder.ToTable("NotificationLogs", "notifications");
            builder.HasKey(x => x.Id);
            builder.HasOne(x => x.Tenant).WithMany().HasForeignKey(x => x.TenantId).OnDelete(DeleteBehavior.Restrict);
            builder.Property(x => x.Recipient).IsRequired().HasMaxLength(250);
            builder.Property(x => x.Subject).IsRequired().HasMaxLength(250);
            builder.Property(x => x.Message).IsRequired().HasMaxLength(4000);
            builder.Property(x => x.Status).IsRequired().HasMaxLength(30);
            builder.Property(x => x.ErrorMessage).HasMaxLength(2000);
            builder.HasOne(x => x.Client).WithMany().HasForeignKey(x => x.ClientId).OnDelete(DeleteBehavior.Restrict);
            builder.HasOne(x => x.Loan).WithMany().HasForeignKey(x => x.LoanId).OnDelete(DeleteBehavior.Restrict);
            builder.HasIndex(x => new { x.ClientId, x.CreationDate });
        }
    }
}
