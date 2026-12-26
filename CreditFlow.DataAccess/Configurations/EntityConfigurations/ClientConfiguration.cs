using CreditFlow.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CreditFlow.DataAccess.Configurations.EntityConfigurations
{
    public class ClientConfiguration : IEntityTypeConfiguration<Client>
    {
        public void Configure(EntityTypeBuilder<Client> builder)
        {
            builder.ToTable("Clients", "crm");
            builder.HasKey(x => x.Id);
            builder.Property(x => x.DocumentNumber).IsRequired().HasMaxLength(30);
            builder.Property(x => x.PhotoUrl).HasMaxLength(500);
            builder.Property(x => x.Email).IsRequired().HasMaxLength(150);
            builder.HasOne(x => x.Tenant).WithMany().HasForeignKey(x => x.TenantId).OnDelete(DeleteBehavior.Restrict);
            builder.HasIndex(x => new { x.TenantId, x.DocumentNumber }).IsUnique().HasFilter("[IsDeleted] = 0");
            builder.HasIndex(x => new { x.TenantId, x.Email }).IsUnique().HasFilter("[IsDeleted] = 0");
            builder.Property(x => x.MonthlyIncome).HasPrecision(18, 2);
            builder.Property(x => x.CreditLimit).HasPrecision(18, 2);
            builder.Property(x => x.ExternalBankClientId).HasMaxLength(80);
            builder.Property(x => x.PreapprovedCardName).HasMaxLength(150);
            builder.Property(x => x.PreapprovedLimit).HasPrecision(18, 2);
            builder.HasOne(x => x.PreapprovedCardCatalog).WithMany().HasForeignKey(x => x.PreapprovedCardCatalogId).OnDelete(DeleteBehavior.Restrict);
            builder.HasIndex(x => new { x.TenantId, x.ExternalBankClientId }).IsUnique().HasFilter("[ExternalBankClientId] IS NOT NULL AND [IsDeleted] = 0");
            builder.HasIndex(x => new { x.TenantId, x.HasPreapprovedCard });
        }
    }
}
