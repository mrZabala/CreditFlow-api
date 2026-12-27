using CreditFlow.Common.Models.Base;
using CreditFlow.Common.Services;
using CreditFlow.Common.Constants;
using CreditFlow.Common.Exceptions;
using CreditFlow.Domain.Entities;
using CreditFlow.Domain.Entities.Auth;
using Microsoft.EntityFrameworkCore;
using System.Linq.Expressions;
using System.Net;

namespace CreditFlow.DataAccess
{
    public class CreditFlowDbContext : DbContext
    {
        private readonly ICurrentUserService _currentUserService;

        public CreditFlowDbContext(DbContextOptions<CreditFlowDbContext> options, ICurrentUserService currentUserService) : base(options)
        {
            _currentUserService = currentUserService;
        }

        public CreditFlowDbContext(DbContextOptions<CreditFlowDbContext> options) : base(options) { }

        public DbSet<User> Users { get; set; }
        public DbSet<Role> Roles { get; set; }
        public DbSet<Client> Clients { get; set; }
        public DbSet<LoanProduct> LoanProducts { get; set; }
        public DbSet<Loan> Loans { get; set; }
        public DbSet<Installment> Installments { get; set; }
        public DbSet<Payment> Payments { get; set; }
        public DbSet<PaymentAllocation> PaymentAllocations { get; set; }
        public DbSet<CollectionAction> CollectionActions { get; set; }
        public DbSet<RefreshToken> RefreshTokens { get; set; }
        public DbSet<SystemSetting> SystemSettings { get; set; }
        public DbSet<NotificationLog> NotificationLogs { get; set; }
        public DbSet<Tenant> Tenants { get; set; }
        public DbSet<PortfolioBatch> PortfolioBatches { get; set; }
        public DbSet<PortfolioAccount> PortfolioAccounts { get; set; }
        public DbSet<PortfolioMappingTemplate> PortfolioMappingTemplates { get; set; }
        public DbSet<PortfolioAccountAction> PortfolioAccountActions { get; set; }
        public DbSet<CollectorTeam> CollectorTeams { get; set; }
        public DbSet<CollectorGoal> CollectorGoals { get; set; }
        public DbSet<PortfolioPaymentPlan> PortfolioPaymentPlans { get; set; }
        public DbSet<PortfolioPaymentPlanInstallment> PortfolioPaymentPlanInstallments { get; set; }
        public DbSet<PortfolioAccountPayment> PortfolioAccountPayments { get; set; }
        public DbSet<PortfolioAuditLog> PortfolioAuditLogs { get; set; }
        public DbSet<AgentSchedule> AgentSchedules { get; set; }
        public DbSet<AttendanceLog> AttendanceLogs { get; set; }
        public DbSet<AttendanceBreak> AttendanceBreaks { get; set; }
        public DbSet<Bank> Banks { get; set; }
        public DbSet<ClientPhone> ClientPhones { get; set; }
        public DbSet<CardCatalog> CardCatalogs { get; set; }
        public DbSet<CardLead> CardLeads { get; set; }
        public DbSet<DispositionCategory> DispositionCategories { get; set; }
        public DbSet<Disposition> Dispositions { get; set; }
        public DbSet<ContactTemplate> ContactTemplates { get; set; }
        public DbSet<QaEvaluation> QaEvaluations { get; set; }
        public DbSet<CommissionRule> CommissionRules { get; set; }
        public DbSet<DebtorPortalToken> DebtorPortalTokens { get; set; }
        public DbSet<PasswordResetToken> PasswordResetTokens { get; set; }
        public DbSet<CommissionSettlement> CommissionSettlements { get; set; }
        public DbSet<LegalCase> LegalCases { get; set; }
        public DbSet<ReassignmentRule> ReassignmentRules { get; set; }
        public DbSet<CrmAuditLog> CrmAuditLogs { get; set; }

        public string CurrentUserName { get; set; } = "system";
        public bool AllowCrossTenantOperations { get; set; }
        public int? CurrentTenantId => _currentUserService?.TenantId;
        public bool IsSuperAdmin => string.Equals(_currentUserService?.Role, AppRoles.SuperAdmin, StringComparison.Ordinal);

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.ApplyConfigurationsFromAssembly(typeof(CreditFlowDbContext).Assembly);
            base.OnModelCreating(modelBuilder);

            modelBuilder.Entity<PasswordResetToken>(e =>
            {
                e.ToTable("PasswordResetTokens", "security");
                e.HasKey(x => x.Id);
                e.Property(x => x.TokenHash).HasMaxLength(128).IsRequired();
                e.HasIndex(x => x.TokenHash);
                e.HasOne(x => x.User).WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Cascade);
            });

            modelBuilder.Entity<CrmAuditLog>(e =>
            {
                e.ToTable("CrmAuditLogs", "audit");
                e.HasKey(x => x.Id);
                e.Property(x => x.UserName).HasMaxLength(150);
                e.Property(x => x.UserRole).HasMaxLength(60);
                e.Property(x => x.Module).HasMaxLength(60);
                e.Property(x => x.Action).HasMaxLength(80);
                e.Property(x => x.EntityType).HasMaxLength(80);
                e.Property(x => x.EntityId).HasMaxLength(80);
                e.Property(x => x.Summary).HasMaxLength(500);
                e.Property(x => x.IpAddress).HasMaxLength(64);
                e.Property(x => x.UserAgent).HasMaxLength(300);
                e.HasIndex(x => new { x.TenantId, x.CreatedAtUtc });
                e.HasIndex(x => new { x.TenantId, x.EntityType, x.EntityId });
            });

            modelBuilder.Entity<CommissionSettlement>(e =>
            {
                e.ToTable("CommissionSettlements", "bpo");
                e.HasKey(x => x.Id);
                e.Property(x => x.Currency).HasMaxLength(10);
                e.Property(x => x.TotalRecovery).HasPrecision(18, 2);
                e.Property(x => x.TotalCommission).HasPrecision(18, 2);
                e.Property(x => x.TotalCardBonus).HasPrecision(18, 2);
                e.Property(x => x.TotalPayout).HasPrecision(18, 2);
                e.HasOne(x => x.Tenant).WithMany().HasForeignKey(x => x.TenantId).OnDelete(DeleteBehavior.Restrict);
            });

            modelBuilder.Entity<LegalCase>(e =>
            {
                e.ToTable("LegalCases", "bpo");
                e.HasKey(x => x.Id);
                e.Property(x => x.CaseNumber).HasMaxLength(80).IsRequired();
                e.Property(x => x.AssignedLawyer).HasMaxLength(150).IsRequired();
                e.Property(x => x.CourtName).HasMaxLength(200);
                e.Property(x => x.Stage).HasMaxLength(40).IsRequired();
                e.Property(x => x.ClaimedAmount).HasPrecision(18, 2);
                e.Property(x => x.LegalFees).HasPrecision(18, 2);
                e.HasOne(x => x.Tenant).WithMany().HasForeignKey(x => x.TenantId).OnDelete(DeleteBehavior.Restrict);
                e.HasOne(x => x.PortfolioAccount).WithMany().HasForeignKey(x => x.PortfolioAccountId).OnDelete(DeleteBehavior.Restrict);
                e.HasOne(x => x.Client).WithMany().HasForeignKey(x => x.ClientId).OnDelete(DeleteBehavior.Restrict);
            });

            modelBuilder.Entity<ReassignmentRule>(e =>
            {
                e.ToTable("ReassignmentRules", "bpo");
                e.HasKey(x => x.Id);
                e.Property(x => x.Name).HasMaxLength(150).IsRequired();
                e.Property(x => x.ActionType).HasMaxLength(40).IsRequired();
                e.HasOne(x => x.Tenant).WithMany().HasForeignKey(x => x.TenantId).OnDelete(DeleteBehavior.Restrict);
            });

            foreach (var entityType in modelBuilder.Model.GetEntityTypes()
                .Where(x => typeof(ITenantEntity).IsAssignableFrom(x.ClrType)))
            {
                var parameter = Expression.Parameter(entityType.ClrType, "entity");
                var tenantId = Expression.Property(parameter, nameof(ITenantEntity.TenantId));
                var isDeleted = Expression.Property(parameter, nameof(BaseEntity.IsDeleted));
                var context = Expression.Constant(this);
                var currentTenantId = Expression.Property(context, nameof(CurrentTenantId));
                var hasTenant = Expression.Property(currentTenantId, nameof(Nullable<int>.HasValue));
                var currentTenantValue = Expression.Property(currentTenantId, nameof(Nullable<int>.Value));
                var tenantMatches = Expression.Equal(tenantId, currentTenantValue);
                var isSuperAdmin = Expression.Property(context, nameof(IsSuperAdmin));
                var tenantScope = Expression.OrElse(isSuperAdmin, Expression.AndAlso(hasTenant, tenantMatches));
                var filter = Expression.Lambda(
                    Expression.AndAlso(Expression.Not(isDeleted), tenantScope),
                    parameter);
                entityType.SetQueryFilter(filter);
            }
        }

        public override int SaveChanges()
        {
            ApplyTenantRules();
            ApplyAuditFields();
            return base.SaveChanges();
        }

        public override Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
        {
            ApplyTenantRules();
            ApplyAuditFields();
            return base.SaveChangesAsync(cancellationToken);
        }

        private void ApplyTenantRules()
        {
            if (AllowCrossTenantOperations)
                return;

            var tenantId = CurrentTenantId;
            var isSuperAdmin = IsSuperAdmin;

            foreach (var entry in ChangeTracker.Entries<ITenantEntity>())
            {
                if (entry.State == EntityState.Added)
                {
                    if (entry.Entity.TenantId == 0)
                    {
                        if (!tenantId.HasValue || isSuperAdmin)
                            throw new BusinessException("TENANT_CONTEXT_REQUIRED", "El tenant activo es obligatorio para crear este recurso.", HttpStatusCode.Forbidden);
                        entry.Entity.TenantId = tenantId.Value;
                    }
                    else if (!isSuperAdmin && (!tenantId.HasValue || entry.Entity.TenantId != tenantId.Value))
                    {
                        throw new BusinessException("TENANT_ACCESS_DENIED", "No puedes crear recursos para otra empresa.", HttpStatusCode.Forbidden);
                    }
                }

                if (entry.State is EntityState.Modified or EntityState.Deleted)
                {
                    if (!isSuperAdmin && (!tenantId.HasValue || entry.Entity.TenantId != tenantId.Value))
                        throw new BusinessException("TENANT_ACCESS_DENIED", "No puedes modificar recursos de otra empresa.", HttpStatusCode.Forbidden);
                }
            }
        }

        private void ApplyAuditFields()
        {
            var now = DateTime.UtcNow;
            foreach (var entry in ChangeTracker.Entries<IAuditableEntity>())
            {
                if (entry.State == EntityState.Added)
                {
                    entry.Entity.CreationDate = entry.Entity.CreationDate == default ? now : entry.Entity.CreationDate;
                    entry.Entity.CreateBy = string.IsNullOrWhiteSpace(entry.Entity.CreateBy) ? CurrentAuditUser : entry.Entity.CreateBy;
                    entry.Entity.ModifiedBy = string.IsNullOrWhiteSpace(entry.Entity.ModifiedBy) ? CurrentAuditUser : entry.Entity.ModifiedBy;
                }
                else if (entry.State == EntityState.Modified)
                {
                    entry.Entity.ModificationDate = now;
                    entry.Entity.ModifiedBy = CurrentAuditUser;
                    entry.Property(x => x.CreationDate).IsModified = false;
                    entry.Property(x => x.CreateBy).IsModified = false;
                }
            }
        }

        private string CurrentAuditUser =>
            string.IsNullOrWhiteSpace(_currentUserService?.Username) ? CurrentUserName : _currentUserService.Username;
    }
}
