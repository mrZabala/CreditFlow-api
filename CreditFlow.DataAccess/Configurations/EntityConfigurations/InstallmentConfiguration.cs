using CreditFlow.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CreditFlow.DataAccess.Configurations.EntityConfigurations
{
    public class InstallmentConfiguration : IEntityTypeConfiguration<Installment>
    {
        public void Configure(EntityTypeBuilder<Installment> builder)
        {
            builder.ToTable("Installments", "lending");
            builder.HasKey(x => x.Id);
            builder.HasOne(x => x.Tenant).WithMany().HasForeignKey(x => x.TenantId).OnDelete(DeleteBehavior.Restrict);
            builder.Property(x => x.PrincipalAmount).HasPrecision(18, 2);
            builder.Property(x => x.InterestAmount).HasPrecision(18, 2);
            builder.Property(x => x.LateFeeAmount).HasPrecision(18, 2);
            builder.Property(x => x.TotalDue).HasPrecision(18, 2);
            builder.Property(x => x.AmountPaid).HasPrecision(18, 2);
            builder.Property(x => x.RowVersion).IsRowVersion();
            builder.HasIndex(x => new { x.LoanId, x.Status, x.DueDate });
            builder.HasOne(x => x.Loan).WithMany(x => x.Installments).HasForeignKey(x => x.LoanId).OnDelete(DeleteBehavior.Cascade);
        }
    }
}
