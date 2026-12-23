using CreditFlow.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CreditFlow.DataAccess.Configurations.EntityConfigurations
{
    public class PaymentConfiguration : IEntityTypeConfiguration<Payment>
    {
        public void Configure(EntityTypeBuilder<Payment> builder)
        {
            builder.ToTable("Payments", "billing");
            builder.HasKey(x => x.Id);
            builder.Property(x => x.ReceiptNumber).IsRequired().HasMaxLength(30);
            builder.HasOne(x => x.Tenant).WithMany().HasForeignKey(x => x.TenantId).OnDelete(DeleteBehavior.Restrict);
            builder.HasIndex(x => new { x.TenantId, x.ReceiptNumber }).IsUnique().HasFilter("[IsDeleted] = 0");
            builder.Property(x => x.TotalPaid).HasPrecision(18, 2);
            builder.Property(x => x.ReferenceNumber).HasMaxLength(100);
            builder.Property(x => x.IdempotencyKey).HasMaxLength(100);
            builder.Property(x => x.ReversalReason).HasMaxLength(500);
            builder.HasIndex(x => new { x.TenantId, x.IdempotencyKey }).IsUnique().HasFilter("[IdempotencyKey] IS NOT NULL AND [IsDeleted] = 0");
            builder.HasOne(x => x.Loan).WithMany().HasForeignKey(x => x.LoanId).OnDelete(DeleteBehavior.Restrict);
        }
    }
}
