using CreditFlow.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CreditFlow.DataAccess.Configurations.EntityConfigurations
{
    public class CollectionActionConfiguration : IEntityTypeConfiguration<CollectionAction>
    {
        public void Configure(EntityTypeBuilder<CollectionAction> builder)
        {
            builder.ToTable("CollectionActions", "billing");
            builder.HasKey(x => x.Id);
            builder.HasOne(x => x.Tenant).WithMany().HasForeignKey(x => x.TenantId).OnDelete(DeleteBehavior.Restrict);
            builder.Property(x => x.Notes).HasMaxLength(1000);
            builder.Property(x => x.PromisedAmount).HasPrecision(18, 2);
            builder.HasOne(x => x.Loan).WithMany().HasForeignKey(x => x.LoanId).OnDelete(DeleteBehavior.Restrict);
        }
    }
}
