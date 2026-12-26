using CreditFlow.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CreditFlow.DataAccess.Configurations.EntityConfigurations
{
    public class QaEvaluationConfiguration : IEntityTypeConfiguration<QaEvaluation>
    {
        public void Configure(EntityTypeBuilder<QaEvaluation> builder)
        {
            builder.ToTable("QaEvaluations", "collections");
            builder.HasKey(x => x.Id);
            builder.Property(x => x.TotalScore).HasPrecision(5, 2);
            builder.Property(x => x.Feedback).HasMaxLength(1500);
            builder.HasOne(x => x.Tenant).WithMany().HasForeignKey(x => x.TenantId).OnDelete(DeleteBehavior.Restrict);
            builder.HasOne(x => x.PortfolioAccountAction).WithMany().HasForeignKey(x => x.PortfolioAccountActionId).OnDelete(DeleteBehavior.Restrict);
            builder.HasOne(x => x.AgentUser).WithMany().HasForeignKey(x => x.AgentUserId).OnDelete(DeleteBehavior.Restrict);
            builder.HasOne(x => x.EvaluatorUser).WithMany().HasForeignKey(x => x.EvaluatorUserId).OnDelete(DeleteBehavior.Restrict);
            builder.HasIndex(x => new { x.TenantId, x.AgentUserId, x.EvaluatedAt });
        }
    }

    public class CommissionRuleConfiguration : IEntityTypeConfiguration<CommissionRule>
    {
        public void Configure(EntityTypeBuilder<CommissionRule> builder)
        {
            builder.ToTable("CommissionRules", "collections");
            builder.HasKey(x => x.Id);
            builder.Property(x => x.Name).IsRequired().HasMaxLength(120);
            builder.Property(x => x.Currency).IsRequired().HasMaxLength(5).HasDefaultValue("DOP");
            builder.Property(x => x.RecoveryCommissionPercentage).HasPrecision(5, 2);
            builder.Property(x => x.CardActivationBonus).HasPrecision(18, 2);
            builder.HasOne(x => x.Tenant).WithMany().HasForeignKey(x => x.TenantId).OnDelete(DeleteBehavior.Restrict);
            builder.HasIndex(x => new { x.TenantId, x.MinDaysPastDue, x.MaxDaysPastDue });
        }
    }

    public class DebtorPortalTokenConfiguration : IEntityTypeConfiguration<DebtorPortalToken>
    {
        public void Configure(EntityTypeBuilder<DebtorPortalToken> builder)
        {
            builder.ToTable("DebtorPortalTokens", "collections");
            builder.HasKey(x => x.Id);
            builder.Property(x => x.Token).IsRequired().HasMaxLength(120);
            builder.HasOne(x => x.Tenant).WithMany().HasForeignKey(x => x.TenantId).OnDelete(DeleteBehavior.Restrict);
            builder.HasOne(x => x.PortfolioAccount).WithMany().HasForeignKey(x => x.PortfolioAccountId).OnDelete(DeleteBehavior.Restrict);
            builder.HasOne(x => x.Client).WithMany().HasForeignKey(x => x.ClientId).OnDelete(DeleteBehavior.Restrict);
            builder.HasOne(x => x.CreatedByUser).WithMany().HasForeignKey(x => x.CreatedByUserId).OnDelete(DeleteBehavior.Restrict);
            builder.HasIndex(x => x.Token).IsUnique().HasFilter("[IsDeleted] = 0");
            builder.HasIndex(x => new { x.TenantId, x.PortfolioAccountId });
        }
    }
}
