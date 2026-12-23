using CreditFlow.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CreditFlow.DataAccess.Configurations.EntityConfigurations
{
    public class CollectorGoalConfiguration : IEntityTypeConfiguration<CollectorGoal>
    {
        public void Configure(EntityTypeBuilder<CollectorGoal> builder)
        {
            builder.ToTable("CollectorGoals", "collections");
            builder.HasKey(x => x.Id);
            builder.Property(x => x.Currency).IsRequired().HasMaxLength(5).HasDefaultValue("DOP");
            builder.Property(x => x.CollectionGoalAmount).HasPrecision(18, 2);
            builder.HasOne(x => x.Tenant).WithMany().HasForeignKey(x => x.TenantId).OnDelete(DeleteBehavior.Restrict);
            builder.HasOne(x => x.User).WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Restrict);
            builder.HasOne(x => x.Team).WithMany(x => x.Goals).HasForeignKey(x => x.TeamId).OnDelete(DeleteBehavior.Restrict);
            builder.HasIndex(x => new { x.TenantId, x.UserId, x.IsCurrent });
        }
    }
}
