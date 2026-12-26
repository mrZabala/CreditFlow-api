using CreditFlow.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CreditFlow.DataAccess.Configurations.EntityConfigurations
{
    public class PortfolioPaymentPlanConfiguration : IEntityTypeConfiguration<PortfolioPaymentPlan>
    {
        public void Configure(EntityTypeBuilder<PortfolioPaymentPlan> builder)
        {
            builder.ToTable("PortfolioPaymentPlans", "collections");
            builder.HasKey(x => x.Id);
            builder.Property(x => x.AgreedTotalAmount).HasPrecision(18, 2);
            builder.Property(x => x.DownPaymentAmount).HasPrecision(18, 2);
            builder.Property(x => x.DiscountAmount).HasPrecision(18, 2);
            builder.Property(x => x.DiscountPercentage).HasPrecision(5, 2);
            builder.Property(x => x.ApprovedBy).HasMaxLength(120);
            builder.Property(x => x.RejectionReason).HasMaxLength(500);
            builder.Property(x => x.Notes).HasMaxLength(1000);
            builder.HasOne(x => x.Tenant).WithMany().HasForeignKey(x => x.TenantId).OnDelete(DeleteBehavior.Restrict);
            builder.HasOne(x => x.PortfolioAccount).WithMany(x => x.PaymentPlans).HasForeignKey(x => x.PortfolioAccountId).OnDelete(DeleteBehavior.Restrict);
            builder.HasOne(x => x.CreatedByUser).WithMany().HasForeignKey(x => x.CreatedByUserId).OnDelete(DeleteBehavior.Restrict);
            builder.HasIndex(x => new { x.TenantId, x.PortfolioAccountId, x.Status });
        }
    }

    public class PortfolioPaymentPlanInstallmentConfiguration : IEntityTypeConfiguration<PortfolioPaymentPlanInstallment>
    {
        public void Configure(EntityTypeBuilder<PortfolioPaymentPlanInstallment> builder)
        {
            builder.ToTable("PortfolioPaymentPlanInstallments", "collections");
            builder.HasKey(x => x.Id);
            builder.Property(x => x.ScheduledAmount).HasPrecision(18, 2);
            builder.Property(x => x.PaidAmount).HasPrecision(18, 2);
            builder.HasOne(x => x.Tenant).WithMany().HasForeignKey(x => x.TenantId).OnDelete(DeleteBehavior.Restrict);
            builder.HasOne(x => x.PaymentPlan).WithMany(x => x.Installments).HasForeignKey(x => x.PaymentPlanId).OnDelete(DeleteBehavior.Cascade);
            builder.HasIndex(x => new { x.TenantId, x.PaymentPlanId, x.InstallmentNumber }).IsUnique().HasFilter("[IsDeleted] = 0");
            builder.HasIndex(x => new { x.TenantId, x.DueDate, x.Status });
        }
    }

    public class PortfolioAccountPaymentConfiguration : IEntityTypeConfiguration<PortfolioAccountPayment>
    {
        public void Configure(EntityTypeBuilder<PortfolioAccountPayment> builder)
        {
            builder.ToTable("PortfolioAccountPayments", "collections");
            builder.HasKey(x => x.Id);
            builder.Property(x => x.ReceiptNumber).IsRequired().HasMaxLength(40);
            builder.Property(x => x.Amount).HasPrecision(18, 2);
            builder.Property(x => x.ReferenceNumber).HasMaxLength(120);
            builder.Property(x => x.IdempotencyKey).HasMaxLength(120);
            builder.Property(x => x.EvidenceFileName).HasMaxLength(200);
            builder.Property(x => x.EvidenceContentType).HasMaxLength(100);
            builder.Property(x => x.EvidenceDataBase64).HasColumnType("nvarchar(max)");
            builder.Property(x => x.Notes).HasMaxLength(1000);
            builder.Property(x => x.ReconciliationStatus).HasDefaultValue(CreditFlow.Common.Enums.PaymentReconciliationStatus.Reported);
            builder.Property(x => x.RejectionReason).HasMaxLength(500);
            builder.Property(x => x.ReversalReason).HasMaxLength(500);
            builder.HasOne(x => x.Tenant).WithMany().HasForeignKey(x => x.TenantId).OnDelete(DeleteBehavior.Restrict);
            builder.HasOne(x => x.PortfolioAccount).WithMany(x => x.Payments).HasForeignKey(x => x.PortfolioAccountId).OnDelete(DeleteBehavior.Restrict);
            builder.HasOne(x => x.PaymentPlan).WithMany().HasForeignKey(x => x.PaymentPlanId).OnDelete(DeleteBehavior.Restrict);
            builder.HasOne(x => x.CreatedByUser).WithMany().HasForeignKey(x => x.CreatedByUserId).OnDelete(DeleteBehavior.Restrict);
            builder.HasOne(x => x.ApprovedByUser).WithMany().HasForeignKey(x => x.ApprovedByUserId).OnDelete(DeleteBehavior.Restrict);
            builder.HasOne(x => x.ReconciledBatch).WithMany().HasForeignKey(x => x.ReconciledBatchId).OnDelete(DeleteBehavior.Restrict);
            builder.HasIndex(x => new { x.TenantId, x.ReceiptNumber }).IsUnique().HasFilter("[IsDeleted] = 0");
            builder.HasIndex(x => new { x.TenantId, x.IdempotencyKey }).IsUnique().HasFilter("[IdempotencyKey] IS NOT NULL AND [IsDeleted] = 0");
            builder.HasIndex(x => new { x.TenantId, x.PortfolioAccountId, x.PaymentDate });
            builder.HasIndex(x => new { x.TenantId, x.ReconciliationStatus, x.PaymentDate });
        }
    }

    public class PortfolioAuditLogConfiguration : IEntityTypeConfiguration<PortfolioAuditLog>
    {
        public void Configure(EntityTypeBuilder<PortfolioAuditLog> builder)
        {
            builder.ToTable("PortfolioAuditLogs", "collections");
            builder.HasKey(x => x.Id);
            builder.Property(x => x.EntityType).IsRequired().HasMaxLength(60).HasDefaultValue("PortfolioAccount");
            builder.Property(x => x.ActionType).IsRequired().HasMaxLength(80);
            builder.Property(x => x.PreviousValue).HasMaxLength(200);
            builder.Property(x => x.NewValue).HasMaxLength(200);
            builder.Property(x => x.Reason).IsRequired().HasMaxLength(1000);
            builder.Property(x => x.PerformedBy).IsRequired().HasMaxLength(120);
            builder.HasOne(x => x.Tenant).WithMany().HasForeignKey(x => x.TenantId).OnDelete(DeleteBehavior.Restrict);
            builder.HasOne(x => x.PortfolioAccount).WithMany().HasForeignKey(x => x.PortfolioAccountId).OnDelete(DeleteBehavior.Restrict);
            builder.HasOne(x => x.PerformedByUser).WithMany().HasForeignKey(x => x.PerformedByUserId).OnDelete(DeleteBehavior.Restrict);
            builder.HasIndex(x => new { x.TenantId, x.PerformedAt });
            builder.HasIndex(x => new { x.TenantId, x.PortfolioAccountId });
            builder.HasIndex(x => new { x.TenantId, x.EntityType, x.EntityId });
        }
    }
}
