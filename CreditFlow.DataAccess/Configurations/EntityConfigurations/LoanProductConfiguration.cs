using CreditFlow.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CreditFlow.DataAccess.Configurations.EntityConfigurations
{
    public class LoanProductConfiguration : IEntityTypeConfiguration<LoanProduct>
    {
        public void Configure(EntityTypeBuilder<LoanProduct> builder)
        {
            builder.ToTable("LoanProducts");
            builder.HasKey(x => x.Id);
            builder.Property(x => x.Name).IsRequired().HasMaxLength(150);
            builder.Property(x => x.DefaultInterestRate).HasPrecision(18, 2);
            builder.Property(x => x.LateFeeRate).HasPrecision(18, 2);
            builder.HasOne(x => x.Tenant).WithMany().HasForeignKey(x => x.TenantId).OnDelete(DeleteBehavior.Restrict);
            builder.HasIndex(x => new { x.TenantId, x.Name }).IsUnique().HasFilter("[IsDeleted] = 0");
        }
    }
}
