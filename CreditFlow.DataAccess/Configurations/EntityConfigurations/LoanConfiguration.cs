using CreditFlow.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CreditFlow.DataAccess.Configurations.EntityConfigurations
{
    public class LoanConfiguration : IEntityTypeConfiguration<Loan>
    {
        public void Configure(EntityTypeBuilder<Loan> builder)
        {
            builder.ToTable("Loans", "lending");
            builder.HasKey(x => x.Id);
            builder.Property(x => x.LoanNumber).IsRequired().HasMaxLength(30);
            builder.HasOne(x => x.Tenant).WithMany().HasForeignKey(x => x.TenantId).OnDelete(DeleteBehavior.Restrict);
            builder.HasIndex(x => new { x.TenantId, x.LoanNumber }).IsUnique().HasFilter("[IsDeleted] = 0");
            builder.Property(x => x.PrincipalAmount).HasPrecision(18, 2);
            builder.Property(x => x.InterestRate).HasPrecision(18, 2);
            builder.Property(x => x.LateFeeRate).HasPrecision(18, 2);
            builder.Property(x => x.TotalAmount).HasPrecision(18, 2);
            builder.Property(x => x.RemainingBalance).HasPrecision(18, 2);
            builder.Property(x => x.RowVersion).IsRowVersion();
            builder.HasIndex(x => new { x.ClientId, x.Status });
            builder.HasIndex(x => x.AssignedCollectorId);
            builder.HasOne(x => x.ParentLoan).WithMany().HasForeignKey(x => x.ParentLoanId).OnDelete(DeleteBehavior.Restrict);
            builder.HasOne(x => x.AssignedCollector).WithMany().HasForeignKey(x => x.AssignedCollectorId).OnDelete(DeleteBehavior.Restrict);
            builder.HasOne(x => x.Client).WithMany().HasForeignKey(x => x.ClientId).OnDelete(DeleteBehavior.Restrict);
            builder.HasOne(x => x.LoanProduct).WithMany().HasForeignKey(x => x.LoanProductId).OnDelete(DeleteBehavior.Restrict);
        }
    }
}
