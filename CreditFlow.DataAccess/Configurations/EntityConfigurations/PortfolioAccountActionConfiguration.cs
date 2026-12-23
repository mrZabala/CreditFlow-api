using CreditFlow.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CreditFlow.DataAccess.Configurations.EntityConfigurations
{
    public class PortfolioAccountActionConfiguration : IEntityTypeConfiguration<PortfolioAccountAction>
    {
        public void Configure(EntityTypeBuilder<PortfolioAccountAction> builder)
        {
            builder.ToTable("PortfolioAccountActions", "collections");
            builder.HasKey(x => x.Id);
            builder.Property(x => x.Notes).IsRequired().HasMaxLength(1000);
            builder.Property(x => x.PromisedAmount).HasPrecision(18, 2);
            builder.HasOne(x => x.Tenant).WithMany().HasForeignKey(x => x.TenantId).OnDelete(DeleteBehavior.Restrict);
            builder.HasOne(x => x.PortfolioAccount).WithMany(x => x.Actions).HasForeignKey(x => x.PortfolioAccountId).OnDelete(DeleteBehavior.Restrict);
            builder.HasOne(x => x.CreatedByUser).WithMany().HasForeignKey(x => x.CreatedByUserId).OnDelete(DeleteBehavior.Restrict);
            builder.HasIndex(x => new { x.TenantId, x.PortfolioAccountId, x.ActionDate });
        }
    }
}
