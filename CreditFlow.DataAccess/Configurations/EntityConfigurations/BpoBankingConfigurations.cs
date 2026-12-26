using CreditFlow.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CreditFlow.DataAccess.Configurations.EntityConfigurations
{
    public class BankConfiguration : IEntityTypeConfiguration<Bank>
    {
        public void Configure(EntityTypeBuilder<Bank> builder)
        {
            builder.ToTable("Banks", "portfolios");
            builder.HasKey(x => x.Id);
            builder.Property(x => x.Code).IsRequired().HasMaxLength(30);
            builder.Property(x => x.Name).IsRequired().HasMaxLength(150);
            builder.Property(x => x.ContactName).HasMaxLength(120);
            builder.Property(x => x.ContactEmail).HasMaxLength(150);
            builder.Property(x => x.ContactPhone).HasMaxLength(40);
            builder.Property(x => x.DefaultCurrency).IsRequired().HasMaxLength(5).HasDefaultValue("DOP");
            builder.Property(x => x.Notes).HasMaxLength(1000);
            builder.HasOne(x => x.Tenant).WithMany().HasForeignKey(x => x.TenantId).OnDelete(DeleteBehavior.Restrict);
            builder.HasIndex(x => new { x.TenantId, x.Code }).IsUnique().HasFilter("[IsDeleted] = 0");
            builder.HasIndex(x => new { x.TenantId, x.Name });
        }
    }

    public class ClientPhoneConfiguration : IEntityTypeConfiguration<ClientPhone>
    {
        public void Configure(EntityTypeBuilder<ClientPhone> builder)
        {
            builder.ToTable("ClientPhones", "crm");
            builder.HasKey(x => x.Id);
            builder.Property(x => x.PhoneNumber).IsRequired().HasMaxLength(40);
            builder.Property(x => x.Status).HasDefaultValue(CreditFlow.Common.Enums.PhoneStatus.ActiveValidated);
            builder.Property(x => x.Relationship).HasMaxLength(80);
            builder.Property(x => x.Notes).HasMaxLength(300);
            builder.HasOne(x => x.Tenant).WithMany().HasForeignKey(x => x.TenantId).OnDelete(DeleteBehavior.Restrict);
            builder.HasOne(x => x.Client).WithMany(x => x.Phones).HasForeignKey(x => x.ClientId).OnDelete(DeleteBehavior.Restrict);
            builder.HasIndex(x => new { x.TenantId, x.ClientId, x.Status, x.IsPrimary });
            builder.HasIndex(x => new { x.TenantId, x.PhoneNumber });
        }
    }

    public class CardCatalogConfiguration : IEntityTypeConfiguration<CardCatalog>
    {
        public void Configure(EntityTypeBuilder<CardCatalog> builder)
        {
            builder.ToTable("CardCatalogs", "cards");
            builder.HasKey(x => x.Id);
            builder.Property(x => x.Code).IsRequired().HasMaxLength(40);
            builder.Property(x => x.Name).IsRequired().HasMaxLength(150);
            builder.Property(x => x.Network).IsRequired().HasMaxLength(40);
            builder.Property(x => x.Currency).IsRequired().HasMaxLength(5).HasDefaultValue("DOP");
            builder.Property(x => x.MinLimit).HasPrecision(18, 2);
            builder.Property(x => x.MaxLimit).HasPrecision(18, 2);
            builder.Property(x => x.AnnualFee).HasPrecision(18, 2);
            builder.Property(x => x.InterestRate).HasPrecision(6, 2);
            builder.Property(x => x.Requirements).HasMaxLength(1500);
            builder.Property(x => x.Benefits).HasMaxLength(1500);
            builder.HasOne(x => x.Tenant).WithMany().HasForeignKey(x => x.TenantId).OnDelete(DeleteBehavior.Restrict);
            builder.HasOne(x => x.Bank).WithMany(x => x.CardCatalogs).HasForeignKey(x => x.BankId).OnDelete(DeleteBehavior.Restrict);
            builder.HasIndex(x => new { x.TenantId, x.Code }).IsUnique().HasFilter("[IsDeleted] = 0");
            builder.HasIndex(x => new { x.TenantId, x.BankId });
        }
    }

    public class CardLeadConfiguration : IEntityTypeConfiguration<CardLead>
    {
        public void Configure(EntityTypeBuilder<CardLead> builder)
        {
            builder.ToTable("CardLeads", "cards");
            builder.HasKey(x => x.Id);
            builder.Property(x => x.PreapprovedLimit).HasPrecision(18, 2);
            builder.Property(x => x.ApprovedLimit).HasPrecision(18, 2);
            builder.Property(x => x.Source).IsRequired().HasMaxLength(60);
            builder.Property(x => x.RejectionReason).HasMaxLength(500);
            builder.Property(x => x.Notes).HasMaxLength(1500);
            builder.HasOne(x => x.Tenant).WithMany().HasForeignKey(x => x.TenantId).OnDelete(DeleteBehavior.Restrict);
            builder.HasOne(x => x.Client).WithMany(x => x.CardLeads).HasForeignKey(x => x.ClientId).OnDelete(DeleteBehavior.Restrict);
            builder.HasOne(x => x.Bank).WithMany().HasForeignKey(x => x.BankId).OnDelete(DeleteBehavior.Restrict);
            builder.HasOne(x => x.CardCatalog).WithMany(x => x.CardLeads).HasForeignKey(x => x.CardCatalogId).OnDelete(DeleteBehavior.Restrict);
            builder.HasOne(x => x.PortfolioBatch).WithMany().HasForeignKey(x => x.PortfolioBatchId).OnDelete(DeleteBehavior.Restrict);
            builder.HasOne(x => x.AssignedAgent).WithMany().HasForeignKey(x => x.AssignedAgentId).OnDelete(DeleteBehavior.Restrict);
            builder.HasOne(x => x.ValidatedByUser).WithMany().HasForeignKey(x => x.ValidatedByUserId).OnDelete(DeleteBehavior.Restrict);
            builder.HasIndex(x => new { x.TenantId, x.AssignedAgentId, x.Stage });
            builder.HasIndex(x => new { x.TenantId, x.ClientId, x.Stage });
            builder.HasIndex(x => new { x.TenantId, x.NextCallbackAt });
        }
    }

    public class DispositionCategoryConfiguration : IEntityTypeConfiguration<DispositionCategory>
    {
        public void Configure(EntityTypeBuilder<DispositionCategory> builder)
        {
            builder.ToTable("DispositionCategories", "collections");
            builder.HasKey(x => x.Id);
            builder.Property(x => x.Code).IsRequired().HasMaxLength(40);
            builder.Property(x => x.Name).IsRequired().HasMaxLength(120);
            builder.HasOne(x => x.Tenant).WithMany().HasForeignKey(x => x.TenantId).OnDelete(DeleteBehavior.Restrict);
            builder.HasIndex(x => new { x.TenantId, x.Code }).IsUnique().HasFilter("[IsDeleted] = 0");
            builder.HasIndex(x => new { x.TenantId, x.Scope, x.SortOrder });
        }
    }

    public class DispositionConfiguration : IEntityTypeConfiguration<Disposition>
    {
        public void Configure(EntityTypeBuilder<Disposition> builder)
        {
            builder.ToTable("Dispositions", "collections");
            builder.HasKey(x => x.Id);
            builder.Property(x => x.Code).IsRequired().HasMaxLength(50);
            builder.Property(x => x.Name).IsRequired().HasMaxLength(150);
            builder.HasOne(x => x.Tenant).WithMany().HasForeignKey(x => x.TenantId).OnDelete(DeleteBehavior.Restrict);
            builder.HasOne(x => x.Category).WithMany(x => x.Dispositions).HasForeignKey(x => x.CategoryId).OnDelete(DeleteBehavior.Restrict);
            builder.HasIndex(x => new { x.TenantId, x.Code }).IsUnique().HasFilter("[IsDeleted] = 0");
            builder.HasIndex(x => new { x.TenantId, x.CategoryId, x.SortOrder });
        }
    }

    public class ContactTemplateConfiguration : IEntityTypeConfiguration<ContactTemplate>
    {
        public void Configure(EntityTypeBuilder<ContactTemplate> builder)
        {
            builder.ToTable("ContactTemplates", "crm");
            builder.HasKey(x => x.Id);
            builder.Property(x => x.Code).IsRequired().HasMaxLength(40);
            builder.Property(x => x.Name).IsRequired().HasMaxLength(120);
            builder.Property(x => x.Subject).HasMaxLength(200);
            builder.Property(x => x.Body).IsRequired().HasMaxLength(4000);
            builder.HasOne(x => x.Tenant).WithMany().HasForeignKey(x => x.TenantId).OnDelete(DeleteBehavior.Restrict);
            builder.HasIndex(x => new { x.TenantId, x.Code }).IsUnique().HasFilter("[IsDeleted] = 0");
            builder.HasIndex(x => new { x.TenantId, x.Channel, x.Scope });
        }
    }
}
