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
            builder.Property(x => x.PhoneUsed).HasMaxLength(40);
            builder.Property(x => x.RecordingUrl).HasMaxLength(500);
            builder.Property(x => x.ExternalCallId).HasMaxLength(120);
            builder.Property(x => x.Notes).IsRequired().HasMaxLength(1000);
            builder.Property(x => x.PromisedAmount).HasPrecision(18, 2);
            builder.HasOne(x => x.Tenant).WithMany().HasForeignKey(x => x.TenantId).OnDelete(DeleteBehavior.Restrict);
            builder.HasOne(x => x.PortfolioAccount).WithMany(x => x.Actions).HasForeignKey(x => x.PortfolioAccountId).OnDelete(DeleteBehavior.Restrict);
            builder.HasOne(x => x.CreatedByUser).WithMany().HasForeignKey(x => x.CreatedByUserId).OnDelete(DeleteBehavior.Restrict);
            builder.HasOne(x => x.DispositionCategory).WithMany().HasForeignKey(x => x.DispositionCategoryId).OnDelete(DeleteBehavior.Restrict);
            builder.HasOne(x => x.Disposition).WithMany().HasForeignKey(x => x.DispositionId).OnDelete(DeleteBehavior.Restrict);
            builder.HasOne(x => x.CardLead).WithMany().HasForeignKey(x => x.CardLeadId).OnDelete(DeleteBehavior.Restrict);
            builder.HasIndex(x => new { x.TenantId, x.PortfolioAccountId, x.ActionDate });
            builder.HasIndex(x => new { x.TenantId, x.CallbackScheduledAt });
        }
    }
}
