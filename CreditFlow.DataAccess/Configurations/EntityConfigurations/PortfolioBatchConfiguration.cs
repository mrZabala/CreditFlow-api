using CreditFlow.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CreditFlow.DataAccess.Configurations.EntityConfigurations
{
    public class PortfolioBatchConfiguration : IEntityTypeConfiguration<PortfolioBatch>
    {
        public void Configure(EntityTypeBuilder<PortfolioBatch> builder)
        {
            builder.ToTable("PortfolioBatches", "portfolios");
            builder.HasKey(x => x.Id);
            builder.Property(x => x.BatchCode).IsRequired().HasMaxLength(30);
            builder.Property(x => x.Name).IsRequired().HasMaxLength(150);
            builder.Property(x => x.SourceEntity).IsRequired().HasMaxLength(150);
            builder.Property(x => x.Currency).IsRequired().HasMaxLength(5).HasDefaultValue("DOP");
            builder.Property(x => x.FileName).IsRequired().HasMaxLength(260);
            builder.Property(x => x.FileType).IsRequired().HasMaxLength(15);
            builder.Property(x => x.TotalDebtAmount).HasPrecision(18, 2);
            builder.Property(x => x.ImportedBy).IsRequired().HasMaxLength(100);
            builder.Property(x => x.ErrorLogsJson).HasColumnType("nvarchar(max)");
            builder.HasOne(x => x.Tenant).WithMany().HasForeignKey(x => x.TenantId).OnDelete(DeleteBehavior.Restrict);
            builder.HasOne(x => x.Bank).WithMany(x => x.PortfolioBatches).HasForeignKey(x => x.BankId).OnDelete(DeleteBehavior.Restrict);
            builder.HasIndex(x => new { x.TenantId, x.BatchCode }).IsUnique().HasFilter("[IsDeleted] = 0");
            builder.HasIndex(x => new { x.TenantId, x.BankId });
        }
    }
}
