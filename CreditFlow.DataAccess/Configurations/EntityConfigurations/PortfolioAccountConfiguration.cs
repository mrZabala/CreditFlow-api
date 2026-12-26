using CreditFlow.Common.Enums;
using CreditFlow.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CreditFlow.DataAccess.Configurations.EntityConfigurations
{
    public class PortfolioAccountConfiguration : IEntityTypeConfiguration<PortfolioAccount>
    {
        public void Configure(EntityTypeBuilder<PortfolioAccount> builder)
        {
            builder.ToTable("PortfolioAccounts", "portfolios");
            builder.HasKey(x => x.Id);
            builder.Property(x => x.ExternalAccountNumber).IsRequired().HasMaxLength(100);
            builder.Property(x => x.DocumentNumber).IsRequired().HasMaxLength(30);
            builder.Property(x => x.DebtorName).IsRequired().HasMaxLength(180);
            builder.Property(x => x.Phone).IsRequired().HasMaxLength(40);
            builder.Property(x => x.SecondaryPhone).HasMaxLength(40);
            builder.Property(x => x.Email).HasMaxLength(150);
            builder.Property(x => x.Address).HasMaxLength(300);
            builder.Property(x => x.ProductName).HasMaxLength(120);
            builder.Property(x => x.Notes).HasMaxLength(1000);
            builder.Property(x => x.LifecycleStatus).HasDefaultValue(CaseLifecycleStatus.New);
            builder.Property(x => x.ReturnedReason).HasMaxLength(500);
            builder.Property(x => x.RefusalReason).HasMaxLength(500);
            builder.Property(x => x.ReopenedBy).HasMaxLength(120);
            builder.Property(x => x.ReopenReason).HasMaxLength(500);
            builder.Property(x => x.ExtraDataJson).HasColumnType("nvarchar(max)");
            builder.Property(x => x.PrincipalBalance).HasPrecision(18, 2);
            builder.Property(x => x.InterestBalance).HasPrecision(18, 2);
            builder.Property(x => x.LateFeeBalance).HasPrecision(18, 2);
            builder.Property(x => x.TotalDebt).HasPrecision(18, 2);
            builder.Property(x => x.PaidAmount).HasPrecision(18, 2).HasDefaultValue(0m);
            builder.Property(x => x.NextPromiseAmount).HasPrecision(18, 2);
            builder.HasOne(x => x.Tenant).WithMany().HasForeignKey(x => x.TenantId).OnDelete(DeleteBehavior.Restrict);
            builder.HasOne(x => x.PortfolioBatch).WithMany(x => x.Accounts).HasForeignKey(x => x.PortfolioBatchId).OnDelete(DeleteBehavior.Restrict);
            builder.HasOne(x => x.Bank).WithMany(x => x.PortfolioAccounts).HasForeignKey(x => x.BankId).OnDelete(DeleteBehavior.Restrict);
            builder.HasOne(x => x.AssignedCollector).WithMany().HasForeignKey(x => x.AssignedCollectorId).OnDelete(DeleteBehavior.Restrict);
            builder.HasOne(x => x.Client).WithMany(x => x.PortfolioAccounts).HasForeignKey(x => x.ClientId).OnDelete(DeleteBehavior.Restrict);
            builder.HasOne(x => x.LastDisposition).WithMany().HasForeignKey(x => x.LastDispositionId).OnDelete(DeleteBehavior.Restrict);
            builder.HasIndex(x => new { x.TenantId, x.PortfolioBatchId, x.ExternalAccountNumber }).IsUnique().HasFilter("[IsDeleted] = 0");
            builder.HasIndex(x => new { x.TenantId, x.BankId, x.ExternalAccountNumber }).IsUnique().HasFilter("[BankId] IS NOT NULL AND [IsDeleted] = 0");
            builder.HasIndex(x => new { x.TenantId, x.AssignedCollectorId, x.Status });
            builder.HasIndex(x => new { x.TenantId, x.DocumentNumber });
            builder.HasIndex(x => new { x.TenantId, x.NextCallbackDate });
        }
    }
}
