using CreditFlow.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CreditFlow.DataAccess.Configurations.EntityConfigurations
{
    public class PortfolioMappingTemplateConfiguration : IEntityTypeConfiguration<PortfolioMappingTemplate>
    {
        public void Configure(EntityTypeBuilder<PortfolioMappingTemplate> builder)
        {
            builder.ToTable("PortfolioMappingTemplates", "portfolios");
            builder.HasKey(x => x.Id);
            builder.Property(x => x.Name).IsRequired().HasMaxLength(120);
            builder.Property(x => x.SourceEntity).IsRequired().HasMaxLength(150);
            builder.Property(x => x.Currency).IsRequired().HasMaxLength(5).HasDefaultValue("DOP");
            builder.Property(x => x.ColumnMappingJson).IsRequired().HasColumnType("nvarchar(max)");
            builder.HasOne(x => x.Tenant).WithMany().HasForeignKey(x => x.TenantId).OnDelete(DeleteBehavior.Restrict);
            builder.HasIndex(x => new { x.TenantId, x.Name }).IsUnique().HasFilter("[IsDeleted] = 0");
        }
    }
}
