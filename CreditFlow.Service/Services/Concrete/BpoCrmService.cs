using CreditFlow.BussinesLogic.Dtos.Bpo;
using CreditFlow.BussinesLogic.Dtos.Portfolios;
using CreditFlow.BussinesLogic.Services.Abstract;
using CreditFlow.Common.Constants;
using CreditFlow.Common.Enums;
using CreditFlow.Common.Exceptions;
using CreditFlow.Common.Models;
using CreditFlow.Common.Services;
using CreditFlow.DataAccess;
using CreditFlow.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using System.Net;

namespace CreditFlow.BussinesLogic.Services.Concrete
{
    public class BpoCrmService : IBpoCrmService
    {
        private readonly CreditFlowDbContext _context;
        private readonly ICurrentUserService _currentUser;

        public BpoCrmService(CreditFlowDbContext context, ICurrentUserService currentUser)
        {
            _context = context;
            _currentUser = currentUser;
        }

        private int RequireTenant() => _currentUser.TenantId ?? throw new BusinessException("TENANT_REQUIRED", "El tenant activo es obligatorio.", HttpStatusCode.Forbidden);
        private int RequireUser() => _currentUser.UserId ?? throw new BusinessException("AUTH_REQUIRED", "Usuario autenticado requerido.", HttpStatusCode.Unauthorized);
        private bool IsCollector() => string.Equals(_currentUser.Role, AppRoles.Collector, StringComparison.OrdinalIgnoreCase);

        private void AddAudit(int tenantId, string entityType, int? entityId, int? accountId, string actionType, string? prev, string? next, string reason)
        {
            _context.PortfolioAuditLogs.Add(new PortfolioAuditLog
            {
                TenantId = tenantId,
                PortfolioAccountId = accountId,
                EntityType = entityType,
                EntityId = entityId,
                ActionType = actionType,
                PreviousValue = prev,
                NewValue = next,
                Reason = string.IsNullOrWhiteSpace(reason) ? actionType : reason,
                PerformedByUserId = _currentUser.UserId,
                PerformedBy = string.IsNullOrWhiteSpace(_currentUser.Username) ? "system" : _currentUser.Username,
                PerformedAt = DateTime.UtcNow
            });
        }

        private async Task EnsureClientAccessAsync(int tenantId, int clientId, CancellationToken ct)
        {
            if (!IsCollector()) return;
            var userId = RequireUser();
            var hasAccess = await _context.PortfolioAccounts.AsNoTracking()
                    .AnyAsync(a => a.TenantId == tenantId && !a.IsDeleted && a.ClientId == clientId && a.AssignedCollectorId == userId, ct)
                || await _context.CardLeads.AsNoTracking()
                    .AnyAsync(l => l.TenantId == tenantId && !l.IsDeleted && l.ClientId == clientId && l.AssignedAgentId == userId, ct);

            if (!hasAccess)
                throw new BusinessException("AUTH_FORBIDDEN", "No tienes permiso para acceder a este cliente porque no está asignado a tu usuario.", HttpStatusCode.Forbidden);
        }

        // ==================== BANKS ====================
        public async Task<IReadOnlyList<BankDto>> GetBanksAsync(CancellationToken ct = default)
        {
            var tenantId = RequireTenant();
            return await _context.Banks.AsNoTracking()
                .Where(b => b.TenantId == tenantId && !b.IsDeleted)
                .OrderBy(b => b.Name)
                .Select(b => new BankDto
                {
                    Id = b.Id, Code = b.Code, Name = b.Name, ContactName = b.ContactName,
                    ContactEmail = b.ContactEmail, ContactPhone = b.ContactPhone,
                    DefaultCurrency = b.DefaultCurrency, Notes = b.Notes, Active = b.Active
                })
                .ToListAsync(ct);
        }

        public async Task<BankDto> CreateBankAsync(UpsertBankRequestDto request, CancellationToken ct = default)
        {
            var tenantId = RequireTenant();
            var code = request.Code.Trim().ToUpperInvariant();
            if (await _context.Banks.AnyAsync(b => b.TenantId == tenantId && b.Code == code && !b.IsDeleted, ct))
                throw new BusinessException("BANK_DUP", "Ya existe un banco con este código.", HttpStatusCode.Conflict);

            var entity = new Bank
            {
                TenantId = tenantId, Code = code, Name = request.Name.Trim(),
                ContactName = request.ContactName?.Trim(), ContactEmail = request.ContactEmail?.Trim(),
                ContactPhone = request.ContactPhone?.Trim(), DefaultCurrency = request.DefaultCurrency.Trim().ToUpperInvariant(),
                Notes = request.Notes?.Trim(), Active = request.Active
            };
            _context.Banks.Add(entity);
            await _context.SaveChangesAsync(ct);
            return new BankDto
            {
                Id = entity.Id, Code = entity.Code, Name = entity.Name, ContactName = entity.ContactName,
                ContactEmail = entity.ContactEmail, ContactPhone = entity.ContactPhone,
                DefaultCurrency = entity.DefaultCurrency, Notes = entity.Notes, Active = entity.Active
            };
        }

        public async Task<BankDto> UpdateBankAsync(int id, UpsertBankRequestDto request, CancellationToken ct = default)
        {
            var tenantId = RequireTenant();
            var entity = await _context.Banks.FirstOrDefaultAsync(b => b.Id == id && b.TenantId == tenantId && !b.IsDeleted, ct)
                ?? throw new BusinessException("BANK_404", "Banco no encontrado.", HttpStatusCode.NotFound);
            entity.Code = request.Code.Trim().ToUpperInvariant();
            entity.Name = request.Name.Trim();
            entity.ContactName = request.ContactName?.Trim();
            entity.ContactEmail = request.ContactEmail?.Trim();
            entity.ContactPhone = request.ContactPhone?.Trim();
            entity.DefaultCurrency = request.DefaultCurrency.Trim().ToUpperInvariant();
            entity.Notes = request.Notes?.Trim();
            entity.Active = request.Active;
            await _context.SaveChangesAsync(ct);
            return new BankDto
            {
                Id = entity.Id, Code = entity.Code, Name = entity.Name, ContactName = entity.ContactName,
                ContactEmail = entity.ContactEmail, ContactPhone = entity.ContactPhone,
                DefaultCurrency = entity.DefaultCurrency, Notes = entity.Notes, Active = entity.Active
            };
        }

        public async Task DeleteBankAsync(int id, CancellationToken ct = default)
        {
            var tenantId = RequireTenant();
            var entity = await _context.Banks.FirstOrDefaultAsync(b => b.Id == id && b.TenantId == tenantId && !b.IsDeleted, ct)
                ?? throw new BusinessException("BANK_404", "Banco no encontrado.", HttpStatusCode.NotFound);
            entity.IsDeleted = true;
            await _context.SaveChangesAsync(ct);
        }

        // ==================== CARD CATALOG ====================
        public async Task<IReadOnlyList<CardCatalogDto>> GetCardCatalogAsync(int? bankId = null, CancellationToken ct = default)
        {
            var tenantId = RequireTenant();
            var q = _context.CardCatalogs.AsNoTracking().Include(c => c.Bank)
                .Where(c => c.TenantId == tenantId && !c.IsDeleted);
            if (bankId.HasValue) q = q.Where(c => c.BankId == bankId.Value);
            return await q.OrderBy(c => c.Bank.Name).ThenBy(c => c.Name)
                .Select(c => new CardCatalogDto
                {
                    Id = c.Id, BankId = c.BankId, BankName = c.Bank.Name, Code = c.Code, Name = c.Name,
                    Network = c.Network, Currency = c.Currency, MinLimit = c.MinLimit, MaxLimit = c.MaxLimit,
                    AnnualFee = c.AnnualFee, InterestRate = c.InterestRate, Requirements = c.Requirements,
                    Benefits = c.Benefits, Active = c.Active
                })
                .ToListAsync(ct);
        }

        public async Task<CardCatalogDto> CreateCardCatalogAsync(UpsertCardCatalogRequestDto request, CancellationToken ct = default)
        {
            var tenantId = RequireTenant();
            var bank = await _context.Banks.FirstOrDefaultAsync(b => b.Id == request.BankId && b.TenantId == tenantId && !b.IsDeleted, ct)
                ?? throw new BusinessException("BANK_404", "Banco no encontrado.", HttpStatusCode.NotFound);
            var entity = new CardCatalog
            {
                TenantId = tenantId, BankId = bank.Id, Code = request.Code.Trim().ToUpperInvariant(),
                Name = request.Name.Trim(), Network = request.Network.Trim(), Currency = request.Currency.Trim().ToUpperInvariant(),
                MinLimit = request.MinLimit, MaxLimit = request.MaxLimit, AnnualFee = request.AnnualFee,
                InterestRate = request.InterestRate, Requirements = request.Requirements?.Trim(),
                Benefits = request.Benefits?.Trim(), Active = request.Active
            };
            _context.CardCatalogs.Add(entity);
            await _context.SaveChangesAsync(ct);
            return new CardCatalogDto
            {
                Id = entity.Id, BankId = bank.Id, BankName = bank.Name, Code = entity.Code, Name = entity.Name,
                Network = entity.Network, Currency = entity.Currency, MinLimit = entity.MinLimit, MaxLimit = entity.MaxLimit,
                AnnualFee = entity.AnnualFee, InterestRate = entity.InterestRate, Requirements = entity.Requirements,
                Benefits = entity.Benefits, Active = entity.Active
            };
        }

        public async Task<CardCatalogDto> UpdateCardCatalogAsync(int id, UpsertCardCatalogRequestDto request, CancellationToken ct = default)
        {
            var tenantId = RequireTenant();
            var entity = await _context.CardCatalogs.Include(c => c.Bank)
                .FirstOrDefaultAsync(c => c.Id == id && c.TenantId == tenantId && !c.IsDeleted, ct)
                ?? throw new BusinessException("CARD_404", "Tarjeta no encontrada en el catálogo.", HttpStatusCode.NotFound);
            entity.BankId = request.BankId;
            entity.Code = request.Code.Trim().ToUpperInvariant();
            entity.Name = request.Name.Trim();
            entity.Network = request.Network.Trim();
            entity.Currency = request.Currency.Trim().ToUpperInvariant();
            entity.MinLimit = request.MinLimit;
            entity.MaxLimit = request.MaxLimit;
            entity.AnnualFee = request.AnnualFee;
            entity.InterestRate = request.InterestRate;
            entity.Requirements = request.Requirements?.Trim();
            entity.Benefits = request.Benefits?.Trim();
            entity.Active = request.Active;
            await _context.SaveChangesAsync(ct);
            var bankName = await _context.Banks.Where(b => b.Id == entity.BankId).Select(b => b.Name).FirstOrDefaultAsync(ct) ?? string.Empty;
            return new CardCatalogDto
            {
                Id = entity.Id, BankId = entity.BankId, BankName = bankName, Code = entity.Code, Name = entity.Name,
                Network = entity.Network, Currency = entity.Currency, MinLimit = entity.MinLimit, MaxLimit = entity.MaxLimit,
                AnnualFee = entity.AnnualFee, InterestRate = entity.InterestRate, Requirements = entity.Requirements,
                Benefits = entity.Benefits, Active = entity.Active
            };
        }

        public async Task DeleteCardCatalogAsync(int id, CancellationToken ct = default)
        {
            var tenantId = RequireTenant();
            var entity = await _context.CardCatalogs.FirstOrDefaultAsync(c => c.Id == id && c.TenantId == tenantId && !c.IsDeleted, ct)
                ?? throw new BusinessException("CARD_404", "Tarjeta no encontrada.", HttpStatusCode.NotFound);
            entity.IsDeleted = true;
            await _context.SaveChangesAsync(ct);
        }

        // ==================== DISPOSITIONS TREE ====================
        public async Task<IReadOnlyList<DispositionCategoryDto>> GetDispositionTreeAsync(DispositionScope? scope = null, CancellationToken ct = default)
        {
            var tenantId = RequireTenant();
            var q = _context.DispositionCategories.AsNoTracking().Include(c => c.Dispositions)
                .Where(c => c.TenantId == tenantId && !c.IsDeleted);
            if (scope.HasValue) q = q.Where(c => c.Scope == scope.Value || c.Scope == DispositionScope.Both);

            var cats = await q.OrderBy(c => c.SortOrder).ThenBy(c => c.Name).ToListAsync(ct);
            return cats.Select(c => new DispositionCategoryDto
            {
                Id = c.Id, Code = c.Code, Name = c.Name, Scope = c.Scope, SortOrder = c.SortOrder, Active = c.Active,
                Dispositions = c.Dispositions.Where(d => !d.IsDeleted).OrderBy(d => d.SortOrder).ThenBy(d => d.Name)
                    .Select(d => new DispositionDto
                    {
                        Id = d.Id, CategoryId = d.CategoryId, CategoryName = c.Name, Code = d.Code, Name = d.Name,
                        IsEffectiveContact = d.IsEffectiveContact, RequiresCallbackDate = d.RequiresCallbackDate,
                        RequiresPromiseAmountAndDate = d.RequiresPromiseAmountAndDate,
                        SuggestedAccountStatus = d.SuggestedAccountStatus, SuggestedLeadStage = d.SuggestedLeadStage,
                        SortOrder = d.SortOrder, Active = d.Active
                    }).ToList()
            }).ToList();
        }

        public async Task<DispositionCategoryDto> CreateDispositionCategoryAsync(UpsertDispositionCategoryRequestDto request, CancellationToken ct = default)
        {
            var tenantId = RequireTenant();
            var entity = new DispositionCategory
            {
                TenantId = tenantId, Code = request.Code.Trim().ToUpperInvariant(), Name = request.Name.Trim(),
                Scope = request.Scope, SortOrder = request.SortOrder, Active = request.Active
            };
            _context.DispositionCategories.Add(entity);
            await _context.SaveChangesAsync(ct);
            return new DispositionCategoryDto { Id = entity.Id, Code = entity.Code, Name = entity.Name, Scope = entity.Scope, SortOrder = entity.SortOrder, Active = entity.Active };
        }

        public async Task<DispositionDto> CreateDispositionAsync(UpsertDispositionRequestDto request, CancellationToken ct = default)
        {
            var tenantId = RequireTenant();
            var cat = await _context.DispositionCategories.FirstOrDefaultAsync(c => c.Id == request.CategoryId && c.TenantId == tenantId && !c.IsDeleted, ct)
                ?? throw new BusinessException("DISP_CAT_404", "Categoría de tipificación no encontrada.", HttpStatusCode.NotFound);
            var entity = new Disposition
            {
                TenantId = tenantId, CategoryId = cat.Id, Code = request.Code.Trim().ToUpperInvariant(), Name = request.Name.Trim(),
                IsEffectiveContact = request.IsEffectiveContact, RequiresCallbackDate = request.RequiresCallbackDate,
                RequiresPromiseAmountAndDate = request.RequiresPromiseAmountAndDate,
                SuggestedAccountStatus = request.SuggestedAccountStatus, SuggestedLeadStage = request.SuggestedLeadStage,
                SortOrder = request.SortOrder, Active = request.Active
            };
            _context.Dispositions.Add(entity);
            await _context.SaveChangesAsync(ct);
            return new DispositionDto
            {
                Id = entity.Id, CategoryId = cat.Id, CategoryName = cat.Name, Code = entity.Code, Name = entity.Name,
                IsEffectiveContact = entity.IsEffectiveContact, RequiresCallbackDate = entity.RequiresCallbackDate,
                RequiresPromiseAmountAndDate = entity.RequiresPromiseAmountAndDate,
                SuggestedAccountStatus = entity.SuggestedAccountStatus, SuggestedLeadStage = entity.SuggestedLeadStage,
                SortOrder = entity.SortOrder, Active = entity.Active
            };
        }

        public async Task DeleteDispositionAsync(int id, CancellationToken ct = default)
        {
            var tenantId = RequireTenant();
            var entity = await _context.Dispositions.FirstOrDefaultAsync(d => d.Id == id && d.TenantId == tenantId && !d.IsDeleted, ct)
                ?? throw new BusinessException("DISP_404", "Tipificación no encontrada.", HttpStatusCode.NotFound);
            entity.IsDeleted = true;
            await _context.SaveChangesAsync(ct);
        }

        // ==================== CONTACT TEMPLATES ====================
        public async Task<IReadOnlyList<ContactTemplateDto>> GetContactTemplatesAsync(ContactTemplateChannel? channel = null, CancellationToken ct = default)
        {
            var tenantId = RequireTenant();
            var q = _context.ContactTemplates.AsNoTracking().Where(t => t.TenantId == tenantId && !t.IsDeleted);
            if (channel.HasValue) q = q.Where(t => t.Channel == channel.Value);
            return await q.OrderBy(t => t.Channel).ThenBy(t => t.Name)
                .Select(t => new ContactTemplateDto
                {
                    Id = t.Id, Code = t.Code, Name = t.Name, Channel = t.Channel,
                    Scope = t.Scope, Subject = t.Subject, Body = t.Body, Active = t.Active
                }).ToListAsync(ct);
        }

        public async Task<ContactTemplateDto> CreateContactTemplateAsync(UpsertContactTemplateRequestDto request, CancellationToken ct = default)
        {
            var tenantId = RequireTenant();
            var entity = new ContactTemplate
            {
                TenantId = tenantId, Code = request.Code.Trim().ToUpperInvariant(), Name = request.Name.Trim(),
                Channel = request.Channel, Scope = request.Scope, Subject = request.Subject?.Trim(),
                Body = request.Body.Trim(), Active = request.Active
            };
            _context.ContactTemplates.Add(entity);
            await _context.SaveChangesAsync(ct);
            return new ContactTemplateDto
            {
                Id = entity.Id, Code = entity.Code, Name = entity.Name, Channel = entity.Channel,
                Scope = entity.Scope, Subject = entity.Subject, Body = entity.Body, Active = entity.Active
            };
        }

        public async Task<ContactTemplateDto> UpdateContactTemplateAsync(int id, UpsertContactTemplateRequestDto request, CancellationToken ct = default)
        {
            var tenantId = RequireTenant();
            var entity = await _context.ContactTemplates.FirstOrDefaultAsync(t => t.Id == id && t.TenantId == tenantId && !t.IsDeleted, ct)
                ?? throw new BusinessException("TPL_404", "Plantilla no encontrada.", HttpStatusCode.NotFound);
            entity.Code = request.Code.Trim().ToUpperInvariant();
            entity.Name = request.Name.Trim();
            entity.Channel = request.Channel;
            entity.Scope = request.Scope;
            entity.Subject = request.Subject?.Trim();
            entity.Body = request.Body.Trim();
            entity.Active = request.Active;
            await _context.SaveChangesAsync(ct);
            return new ContactTemplateDto
            {
                Id = entity.Id, Code = entity.Code, Name = entity.Name, Channel = entity.Channel,
                Scope = entity.Scope, Subject = entity.Subject, Body = entity.Body, Active = entity.Active
            };
        }

        public async Task DeleteContactTemplateAsync(int id, CancellationToken ct = default)
        {
            var tenantId = RequireTenant();
            var entity = await _context.ContactTemplates.FirstOrDefaultAsync(t => t.Id == id && t.TenantId == tenantId && !t.IsDeleted, ct)
                ?? throw new BusinessException("TPL_404", "Plantilla no encontrada.", HttpStatusCode.NotFound);
            entity.IsDeleted = true;
            await _context.SaveChangesAsync(ct);
        }

        // ==================== CLIENT 360°, PHONES & INTERACTIONS DATAGRID ====================
        public async Task<PagedResponseDto<Client360ListItemDto>> GetClients360PagedAsync(int pageNumber, int pageSize, string? search, bool? onlyPreapproved, CancellationToken ct = default)
        {
            var tenantId = RequireTenant();
            var q = _context.Clients.AsNoTracking().Where(c => c.TenantId == tenantId && !c.IsDeleted);

            if (IsCollector())
            {
                var userId = RequireUser();
                q = q.Where(c =>
                    c.PortfolioAccounts.Any(a => !a.IsDeleted && a.AssignedCollectorId == userId) ||
                    c.CardLeads.Any(l => !l.IsDeleted && l.AssignedAgentId == userId));
            }

            if (onlyPreapproved == true)
                q = q.Where(c => c.HasPreapprovedCard);

            if (!string.IsNullOrWhiteSpace(search))
            {
                var term = search.Trim();
                q = q.Where(c =>
                    c.FullName.Contains(term) ||
                    c.DocumentNumber.Contains(term) ||
                    c.Phone.Contains(term) ||
                    c.Email.Contains(term) ||
                    c.Phones.Any(p => !p.IsDeleted && p.PhoneNumber.Contains(term)));
            }

            var total = await q.CountAsync(ct);
            var items = await q.OrderBy(c => c.FullName)
                .Skip((Math.Max(1, pageNumber) - 1) * Math.Clamp(pageSize, 1, 100))
                .Take(Math.Clamp(pageSize, 1, 100))
                .Select(c => new Client360ListItemDto
                {
                    Id = c.Id,
                    DocumentNumber = c.DocumentNumber,
                    FullName = c.FullName,
                    Phone = c.Phone,
                    Email = c.Email,
                    RiskLevel = c.RiskLevel,
                    HasPreapprovedCard = c.HasPreapprovedCard,
                    PreapprovedCardName = c.PreapprovedCardName ?? (c.PreapprovedCardCatalog != null ? c.PreapprovedCardCatalog.Name : null),
                    PreapprovedLimit = c.PreapprovedLimit,
                    ActiveAccountsCount = c.PortfolioAccounts.Count(a => !a.IsDeleted && a.Status != PortfolioAccountStatus.Paid),
                    TotalRemainingDebt = c.PortfolioAccounts.Where(a => !a.IsDeleted && a.TotalDebt > a.PaidAmount).Sum(a => a.TotalDebt - a.PaidAmount),
                    MaxDaysPastDue = c.PortfolioAccounts.Where(a => !a.IsDeleted).Select(a => (int?)a.DaysPastDue).Max() ?? 0,
                    ActiveCardLeadsCount = c.CardLeads.Count(l => !l.IsDeleted && l.Stage != CardLeadStage.Rejected && l.Stage != CardLeadStage.DeliveredActivated)
                })
                .ToListAsync(ct);

            return new PagedResponseDto<Client360ListItemDto>
            {
                Items = items,
                PageNumber = pageNumber,
                PageSize = pageSize,
                TotalCount = total
            };
        }

        public async Task<Client360Dto> GetClient360Async(int clientId, CancellationToken ct = default)
        {
            var tenantId = RequireTenant();
            await EnsureClientAccessAsync(tenantId, clientId, ct);

            var client = await _context.Clients.AsNoTracking()
                .Include(c => c.PreapprovedCardCatalog)
                .FirstOrDefaultAsync(c => c.Id == clientId && c.TenantId == tenantId && !c.IsDeleted, ct)
                ?? throw new BusinessException("CLIENT_404", "Cliente no encontrado.", HttpStatusCode.NotFound);

            var phones = await GetClientPhonesAsync(clientId, ct);

            var accQuery = _context.PortfolioAccounts.AsNoTracking()
                .Include(a => a.PortfolioBatch)
                .Include(a => a.AssignedCollector)
                .Where(a => a.TenantId == tenantId && !a.IsDeleted && a.ClientId == clientId);

            if (IsCollector())
            {
                var userId = RequireUser();
                accQuery = accQuery.Where(a => a.AssignedCollectorId == userId);
            }

            var accounts = await accQuery.OrderByDescending(a => a.DaysPastDue).Select(a => new PortfolioAccountDto
            {
                Id = a.Id, PortfolioBatchId = a.PortfolioBatchId, BankId = a.BankId, ClientId = a.ClientId,
                BatchCode = a.PortfolioBatch.BatchCode, BatchName = a.PortfolioBatch.Name,
                SourceEntity = a.PortfolioBatch.SourceEntity, Currency = a.PortfolioBatch.Currency,
                CollectionType = a.PortfolioBatch.CollectionType, ExternalAccountNumber = a.ExternalAccountNumber,
                DocumentNumber = a.DocumentNumber, DebtorName = a.DebtorName, Phone = a.Phone,
                SecondaryPhone = a.SecondaryPhone, Email = a.Email, Address = a.Address,
                ProductName = a.ProductName, PrincipalBalance = a.PrincipalBalance,
                InterestBalance = a.InterestBalance, LateFeeBalance = a.LateFeeBalance,
                TotalDebt = a.TotalDebt, PaidAmount = a.PaidAmount,
                RemainingBalance = a.TotalDebt - a.PaidAmount > 0 ? a.TotalDebt - a.PaidAmount : 0,
                DaysPastDue = a.DaysPastDue, Status = a.Status, LifecycleStatus = a.LifecycleStatus,
                ReturnedAt = a.ReturnedAt, ReturnedReason = a.ReturnedReason,
                RefusalReason = a.RefusalReason, EscalatedAt = a.EscalatedAt,
                AssignedCollectorId = a.AssignedCollectorId,
                AssignedCollectorName = a.AssignedCollector != null ? a.AssignedCollector.FullName : null,
                AssignedAt = a.AssignedAt, LastActionDate = a.LastActionDate,
                NextCallbackDate = a.NextCallbackDate, NextPromiseDate = a.NextPromiseDate,
                NextPromiseAmount = a.NextPromiseAmount, Notes = a.Notes
            }).ToListAsync(ct);

            var leadQuery = _context.CardLeads.AsNoTracking()
                .Include(l => l.Bank).Include(l => l.CardCatalog).Include(l => l.AssignedAgent).Include(l => l.ValidatedByUser)
                .Where(l => l.TenantId == tenantId && !l.IsDeleted && l.ClientId == clientId);

            if (IsCollector())
            {
                var userId = RequireUser();
                leadQuery = leadQuery.Where(l => l.AssignedAgentId == userId);
            }

            var leads = (await leadQuery.OrderByDescending(l => l.CreationDate).ToListAsync(ct))
                .Select(l => MapLead(l, client)).ToList();

            var accountIds = accounts.Select(a => a.Id).ToList();
            var reconciledPaid = accountIds.Count == 0 ? 0m : await _context.PortfolioAccountPayments.AsNoTracking()
                .Where(p => p.TenantId == tenantId && !p.IsDeleted && !p.IsReversed && accountIds.Contains(p.PortfolioAccountId) && p.ReconciliationStatus == PaymentReconciliationStatus.Reconciled)
                .SumAsync(p => (decimal?)p.Amount, ct) ?? 0m;
            var reportedPending = accountIds.Count == 0 ? 0m : await _context.PortfolioAccountPayments.AsNoTracking()
                .Where(p => p.TenantId == tenantId && !p.IsDeleted && !p.IsReversed && accountIds.Contains(p.PortfolioAccountId) && p.ReconciliationStatus == PaymentReconciliationStatus.Reported)
                .SumAsync(p => (decimal?)p.Amount, ct) ?? 0m;

            var allClientActions = await _context.PortfolioAccountActions.AsNoTracking()
                .Include(a => a.Disposition)
                .Where(a => a.TenantId == tenantId && !a.IsDeleted && a.PortfolioAccount.ClientId == clientId)
                .Select(a => new { a.Outcome, a.PromiseDate, IsEffective = a.Disposition != null ? a.Disposition.IsEffectiveContact : a.Outcome != CollectionOutcome.NoContact })
                .ToListAsync(ct);

            var today = DateTime.UtcNow.Date;
            var totalInteractions = allClientActions.Count;
            var effectiveContacts = allClientActions.Count(a => a.IsEffective);
            var previousPromises = allClientActions.Count(a => a.Outcome == CollectionOutcome.PromiseToPay);
            var brokenPromises = allClientActions.Count(a => a.Outcome == CollectionOutcome.PromiseToPay && a.PromiseDate.HasValue && a.PromiseDate.Value.Date < today)
                - (reconciledPaid > 0 ? 1 : 0);
            if (brokenPromises < 0) brokenPromises = 0;

            return new Client360Dto
            {
                Id = client.Id, DocumentNumber = client.DocumentNumber, ExternalBankClientId = client.ExternalBankClientId,
                FullName = client.FullName, PhotoUrl = client.PhotoUrl, Phone = client.Phone, Email = client.Email, Address = client.Address,
                MonthlyIncome = client.MonthlyIncome, CreditLimit = client.CreditLimit, RiskLevel = client.RiskLevel,
                HasPreapprovedCard = client.HasPreapprovedCard, PreapprovedCardCatalogId = client.PreapprovedCardCatalogId,
                PreapprovedCardName = client.PreapprovedCardName ?? client.PreapprovedCardCatalog?.Name,
                PreapprovedLimit = client.PreapprovedLimit,
                TotalDebt = accounts.Sum(a => a.TotalDebt),
                TotalReconciledPaid = reconciledPaid,
                TotalReportedPending = reportedPending,
                TotalInteractions = totalInteractions,
                EffectiveContactsCount = effectiveContacts,
                PreviousPromisesCount = previousPromises,
                BrokenPromisesCount = brokenPromises,
                Phones = phones,
                Accounts = accounts,
                CardLeads = leads
            };
        }

        public async Task<IReadOnlyList<ClientPhoneDto>> GetClientPhonesAsync(int clientId, CancellationToken ct = default)
        {
            var tenantId = RequireTenant();
            await EnsureClientAccessAsync(tenantId, clientId, ct);

            // Order by effectiveness & priority: ActiveValidated first, then NoAnswer, then WrongNumber, then OutOfServiceBlocked
            return await _context.ClientPhones.AsNoTracking()
                .Where(p => p.TenantId == tenantId && p.ClientId == clientId && !p.IsDeleted)
                .OrderBy(p => p.Status)
                .ThenByDescending(p => p.IsPrimary)
                .ThenByDescending(p => p.SuccessfulContacts)
                .ThenBy(p => p.AttemptCount)
                .Select(p => new ClientPhoneDto
                {
                    Id = p.Id, ClientId = p.ClientId, PhoneNumber = p.PhoneNumber, Type = p.Type,
                    Status = p.Status, Relationship = p.Relationship, IsPrimary = p.IsPrimary,
                    IsWhatsAppEnabled = p.IsWhatsAppEnabled, IsVerified = p.IsVerified,
                    AttemptCount = p.AttemptCount, SuccessfulContacts = p.SuccessfulContacts,
                    LastAttemptAt = p.LastAttemptAt, Notes = p.Notes
                })
                .ToListAsync(ct);
        }

        public async Task<ClientPhoneDto> AddClientPhoneAsync(int clientId, AddClientPhoneRequestDto request, CancellationToken ct = default)
        {
            var tenantId = RequireTenant();
            await EnsureClientAccessAsync(tenantId, clientId, ct);

            if (string.IsNullOrWhiteSpace(request.PhoneNumber))
                throw new BusinessException("PHONE_001", "El número de teléfono es obligatorio.", HttpStatusCode.BadRequest);

            var client = await _context.Clients.FirstOrDefaultAsync(c => c.Id == clientId && c.TenantId == tenantId && !c.IsDeleted, ct)
                ?? throw new BusinessException("CLIENT_404", "Cliente no encontrado.", HttpStatusCode.NotFound);

            if (request.IsPrimary)
            {
                var existingPrimary = await _context.ClientPhones.Where(p => p.TenantId == tenantId && p.ClientId == clientId && p.IsPrimary && !p.IsDeleted).ToListAsync(ct);
                foreach (var p in existingPrimary) p.IsPrimary = false;
                client.Phone = request.PhoneNumber.Trim();
            }

            var phone = new ClientPhone
            {
                TenantId = tenantId, ClientId = clientId, PhoneNumber = request.PhoneNumber.Trim(),
                Type = request.Type, Status = request.Status, Relationship = request.Relationship?.Trim(),
                IsPrimary = request.IsPrimary, IsWhatsAppEnabled = request.IsWhatsAppEnabled,
                IsVerified = request.Status == PhoneStatus.ActiveValidated, Notes = request.Notes?.Trim(), Active = true
            };
            _context.ClientPhones.Add(phone);
            AddAudit(tenantId, "ClientPhone", null, null, "ClientPhoneAdded", null, $"{phone.PhoneNumber} ({phone.Status})", request.Notes ?? "Nuevo teléfono agregado en Ficha 360°.");
            await _context.SaveChangesAsync(ct);

            return new ClientPhoneDto
            {
                Id = phone.Id, ClientId = phone.ClientId, PhoneNumber = phone.PhoneNumber, Type = phone.Type,
                Status = phone.Status, Relationship = phone.Relationship, IsPrimary = phone.IsPrimary,
                IsWhatsAppEnabled = phone.IsWhatsAppEnabled, IsVerified = phone.IsVerified,
                AttemptCount = phone.AttemptCount, SuccessfulContacts = phone.SuccessfulContacts,
                LastAttemptAt = phone.LastAttemptAt, Notes = phone.Notes
            };
        }

        public async Task<ClientPhoneDto> UpdateClientPhoneStatusAsync(int clientId, int phoneId, UpdateClientPhoneStatusRequestDto request, CancellationToken ct = default)
        {
            var tenantId = RequireTenant();
            await EnsureClientAccessAsync(tenantId, clientId, ct);

            var phone = await _context.ClientPhones
                .FirstOrDefaultAsync(p => p.Id == phoneId && p.ClientId == clientId && p.TenantId == tenantId && !p.IsDeleted, ct)
                ?? throw new BusinessException("PHONE_404", "Teléfono no encontrado.", HttpStatusCode.NotFound);

            var prevStatus = phone.Status.ToString();
            phone.Status = request.Status;
            phone.IsVerified = request.Status == PhoneStatus.ActiveValidated;
            if (request.Relationship != null) phone.Relationship = request.Relationship.Trim();
            if (request.Notes != null) phone.Notes = request.Notes.Trim();
            if (request.IsWhatsAppEnabled.HasValue) phone.IsWhatsAppEnabled = request.IsWhatsAppEnabled.Value;
            if (request.IsPrimary == true)
            {
                var others = await _context.ClientPhones.Where(p => p.TenantId == tenantId && p.ClientId == clientId && p.Id != phoneId && p.IsPrimary).ToListAsync(ct);
                foreach (var o in others) o.IsPrimary = false;
                phone.IsPrimary = true;
            }
            if (request.RecordAttempt)
            {
                phone.AttemptCount++;
                phone.LastAttemptAt = DateTime.UtcNow;
                if (request.Status == PhoneStatus.ActiveValidated)
                    phone.SuccessfulContacts++;
            }

            AddAudit(tenantId, "ClientPhone", phone.Id, null, "ClientPhoneStatusUpdated",
                $"{phone.PhoneNumber}: {prevStatus}", $"{phone.PhoneNumber}: {phone.Status}",
                request.Notes ?? $"Estado de teléfono actualizado a {phone.Status}");

            await _context.SaveChangesAsync(ct);
            return new ClientPhoneDto
            {
                Id = phone.Id, ClientId = phone.ClientId, PhoneNumber = phone.PhoneNumber, Type = phone.Type,
                Status = phone.Status, Relationship = phone.Relationship, IsPrimary = phone.IsPrimary,
                IsWhatsAppEnabled = phone.IsWhatsAppEnabled, IsVerified = phone.IsVerified,
                AttemptCount = phone.AttemptCount, SuccessfulContacts = phone.SuccessfulContacts,
                LastAttemptAt = phone.LastAttemptAt, Notes = phone.Notes
            };
        }

        public async Task<PagedResponseDto<ClientInteractionGridItemDto>> GetClientInteractionsAsync(
            int clientId, int pageNumber, int pageSize, CollectionChannel? channel, int? dispositionId, string? search, string? sortBy, bool sortDesc, CancellationToken ct = default)
        {
            var tenantId = RequireTenant();
            await EnsureClientAccessAsync(tenantId, clientId, ct);

            // Once EnsureClientAccessAsync confirms the agent owns the client, show full debtor history across prior agents/campaigns
            var q = _context.PortfolioAccountActions.AsNoTracking()
                .Include(a => a.PortfolioAccount).ThenInclude(acc => acc.Bank)
                .Include(a => a.DispositionCategory)
                .Include(a => a.Disposition)
                .Include(a => a.CreatedByUser)
                .Where(a => a.TenantId == tenantId && !a.IsDeleted && a.PortfolioAccount.ClientId == clientId);

            if (channel.HasValue) q = q.Where(a => a.Channel == channel.Value);
            if (dispositionId.HasValue) q = q.Where(a => a.DispositionId == dispositionId.Value);
            if (!string.IsNullOrWhiteSpace(search))
            {
                var term = search.Trim();
                q = q.Where(a => a.Notes.Contains(term) || (a.PhoneUsed != null && a.PhoneUsed.Contains(term)) || a.PortfolioAccount.ExternalAccountNumber.Contains(term));
            }

            q = (sortBy?.Trim().ToLowerInvariant(), sortDesc) switch
            {
                ("channel", false) => q.OrderBy(a => a.Channel),
                ("channel", true) => q.OrderByDescending(a => a.Channel),
                ("amount", false) => q.OrderBy(a => a.PromisedAmount),
                ("amount", true) => q.OrderByDescending(a => a.PromisedAmount),
                ("callback", false) => q.OrderBy(a => a.CallbackScheduledAt),
                ("callback", true) => q.OrderByDescending(a => a.CallbackScheduledAt),
                ("date", false) => q.OrderBy(a => a.ActionDate),
                _ => q.OrderByDescending(a => a.ActionDate)
            };

            var total = await q.CountAsync(ct);
            var safePage = Math.Max(1, pageNumber);
            var safeSize = Math.Clamp(pageSize, 1, 100);
            var items = await q.Skip((safePage - 1) * safeSize).Take(safeSize)
                .Select(a => new ClientInteractionGridItemDto
                {
                    Id = a.Id,
                    PortfolioAccountId = a.PortfolioAccountId,
                    ExternalAccountNumber = a.PortfolioAccount.ExternalAccountNumber,
                    BankName = a.PortfolioAccount.Bank != null ? a.PortfolioAccount.Bank.Name : a.PortfolioAccount.PortfolioBatch.SourceEntity,
                    ActionDate = a.ActionDate,
                    Channel = a.Channel,
                    Outcome = a.Outcome,
                    ResultingStatus = a.ResultingStatus,
                    PhoneUsed = a.PhoneUsed,
                    PhoneStatusAtAction = a.PhoneStatusAtAction,
                    CallDurationSeconds = a.CallDurationSeconds,
                    RecordingUrl = a.RecordingUrl,
                    DispositionCategoryId = a.DispositionCategoryId,
                    DispositionCategoryName = a.DispositionCategory != null ? a.DispositionCategory.Name : null,
                    DispositionId = a.DispositionId,
                    DispositionName = a.Disposition != null ? a.Disposition.Name : null,
                    CallbackScheduledAt = a.CallbackScheduledAt,
                    PromiseDate = a.PromiseDate,
                    PromisedAmount = a.PromisedAmount,
                    Notes = a.Notes,
                    CreatedByUserId = a.CreatedByUserId,
                    AgentName = a.CreatedByUser.FullName
                }).ToListAsync(ct);

            return new PagedResponseDto<ClientInteractionGridItemDto>
            {
                Items = items, PageNumber = safePage, PageSize = safeSize, TotalCount = total
            };
        }

        public async Task<CardLeadDto> CreateCrossSellLeadAsync(int clientId, int? cardCatalogId, int? assignedAgentId, string? notes, CancellationToken ct = default)
        {
            var tenantId = RequireTenant();
            await EnsureClientAccessAsync(tenantId, clientId, ct);

            var client = await _context.Clients.FirstOrDefaultAsync(c => c.Id == clientId && c.TenantId == tenantId && !c.IsDeleted, ct)
                ?? throw new BusinessException("CLIENT_404", "Cliente no encontrado.", HttpStatusCode.NotFound);

            var targetCatalogId = cardCatalogId ?? client.PreapprovedCardCatalogId;
            int? bankId = null;
            if (targetCatalogId.HasValue)
                bankId = await _context.CardCatalogs.Where(c => c.Id == targetCatalogId.Value && c.TenantId == tenantId).Select(c => (int?)c.BankId).FirstOrDefaultAsync(ct);

            var agentId = IsCollector() ? RequireUser() : (assignedAgentId ?? RequireUser());
            var lead = new CardLead
            {
                TenantId = tenantId,
                ClientId = client.Id,
                BankId = bankId,
                CardCatalogId = targetCatalogId,
                AssignedAgentId = agentId,
                AssignedAt = DateTime.UtcNow,
                Stage = CardLeadStage.Lead,
                PreapprovedLimit = client.PreapprovedLimit,
                Source = "CrossSell360",
                Notes = notes?.Trim() ?? $"Oportunidad generada desde Ficha 360° ({client.PreapprovedCardName ?? "Preaprobada"}).",
                Active = true
            };
            _context.CardLeads.Add(lead);
            AddAudit(tenantId, "CardLead", null, null, "CrossSellLeadCreated", null, $"Cliente {client.FullName} -> Pipeline Tarjetas", lead.Notes);
            await _context.SaveChangesAsync(ct);
            return await GetCardLeadDtoAsync(lead.Id, ct);
        }

        // ==================== CARD SALES PIPELINE ====================
        public async Task<IReadOnlyList<CardLeadDto>> GetCardLeadsAsync(CardLeadStage? stage = null, int? bankId = null, int? assignedAgentId = null, string? search = null, CancellationToken ct = default)
        {
            var tenantId = RequireTenant();
            var q = _context.CardLeads.AsNoTracking()
                .Include(l => l.Client).Include(l => l.Bank).Include(l => l.CardCatalog)
                .Include(l => l.AssignedAgent).Include(l => l.ValidatedByUser)
                .Where(l => l.TenantId == tenantId && !l.IsDeleted);

            if (IsCollector())
            {
                var userId = RequireUser();
                q = q.Where(l => l.AssignedAgentId == userId);
            }
            else if (assignedAgentId.HasValue)
            {
                q = q.Where(l => l.AssignedAgentId == assignedAgentId.Value);
            }

            if (stage.HasValue) q = q.Where(l => l.Stage == stage.Value);
            if (bankId.HasValue) q = q.Where(l => l.BankId == bankId.Value);
            if (!string.IsNullOrWhiteSpace(search))
            {
                var term = search.Trim();
                q = q.Where(l => l.Client.FullName.Contains(term) || l.Client.DocumentNumber.Contains(term) || l.Client.Phone.Contains(term));
            }

            var leads = await q.OrderByDescending(l => l.CreationDate).Take(300).ToListAsync(ct);
            return leads.Select(l => MapLead(l, l.Client)).ToList();
        }

        public async Task<CardLeadDto> CreateCardLeadAsync(CreateCardLeadRequestDto request, CancellationToken ct = default)
        {
            var tenantId = RequireTenant();
            var client = await _context.Clients.FirstOrDefaultAsync(c => c.Id == request.ClientId && c.TenantId == tenantId && !c.IsDeleted, ct)
                ?? throw new BusinessException("CLIENT_404", "Cliente no encontrado.", HttpStatusCode.NotFound);

            var agentId = IsCollector() ? RequireUser() : request.AssignedAgentId;
            var lead = new CardLead
            {
                TenantId = tenantId, ClientId = client.Id, BankId = request.BankId, CardCatalogId = request.CardCatalogId,
                AssignedAgentId = agentId, AssignedAt = agentId.HasValue ? DateTime.UtcNow : null,
                Stage = CardLeadStage.Lead, PreapprovedLimit = request.PreapprovedLimit ?? client.PreapprovedLimit,
                Source = string.IsNullOrWhiteSpace(request.Source) ? "Manual" : request.Source.Trim(),
                Notes = request.Notes?.Trim(), Active = true
            };
            _context.CardLeads.Add(lead);
            AddAudit(tenantId, "CardLead", null, null, "CardLeadCreated", null, $"Cliente {client.FullName}", lead.Notes ?? "Nuevo lead de tarjeta");
            await _context.SaveChangesAsync(ct);
            return await GetCardLeadDtoAsync(lead.Id, ct);
        }

        public async Task<CardLeadDto> MoveCardLeadStageAsync(int leadId, MoveCardLeadStageRequestDto request, CancellationToken ct = default)
        {
            var tenantId = RequireTenant();
            var lead = await _context.CardLeads.FirstOrDefaultAsync(l => l.Id == leadId && l.TenantId == tenantId && !l.IsDeleted, ct)
                ?? throw new BusinessException("LEAD_404", "Oportunidad de tarjeta no encontrada.", HttpStatusCode.NotFound);

            if (IsCollector() && lead.AssignedAgentId != RequireUser())
                throw new BusinessException("AUTH_FORBIDDEN", "Esta oportunidad de tarjeta no está asignada a tu usuario.", HttpStatusCode.Forbidden);

            if (request.Stage == CardLeadStage.Rejected && string.IsNullOrWhiteSpace(request.RejectionReason))
                throw new BusinessException("LEAD_REJ_001", "El motivo de rechazo es obligatorio.", HttpStatusCode.BadRequest);

            var prev = lead.Stage.ToString();
            lead.Stage = request.Stage;
            lead.LastInteractionAt = DateTime.UtcNow;
            if (request.ApprovedLimit.HasValue) lead.ApprovedLimit = request.ApprovedLimit.Value;
            if (request.NextCallbackAt.HasValue) lead.NextCallbackAt = request.NextCallbackAt.Value;
            if (request.Notes != null) lead.Notes = request.Notes.Trim();
            if (request.Stage == CardLeadStage.Rejected)
            {
                lead.RejectionReason = request.RejectionReason?.Trim();
                lead.ClosedAt = DateTime.UtcNow;
            }
            else if (request.Stage == CardLeadStage.DeliveredActivated)
            {
                lead.ClosedAt = DateTime.UtcNow;
            }

            AddAudit(tenantId, "CardLead", lead.Id, null, "CardLeadStageMoved", prev, lead.Stage.ToString(), request.Notes ?? request.RejectionReason ?? $"Cambio de etapa a {lead.Stage}");
            await _context.SaveChangesAsync(ct);
            return await GetCardLeadDtoAsync(lead.Id, ct);
        }

        public async Task<CardLeadDto> AssignCardLeadAsync(int leadId, int agentId, CancellationToken ct = default)
        {
            var tenantId = RequireTenant();
            var lead = await _context.CardLeads.FirstOrDefaultAsync(l => l.Id == leadId && l.TenantId == tenantId && !l.IsDeleted, ct)
                ?? throw new BusinessException("LEAD_404", "Oportunidad no encontrada.", HttpStatusCode.NotFound);

            var prev = lead.AssignedAgentId?.ToString() ?? "Sin asignar";
            lead.AssignedAgentId = agentId;
            lead.AssignedAt = DateTime.UtcNow;
            AddAudit(tenantId, "CardLead", lead.Id, null, "CardLeadAssigned", prev, agentId.ToString(), "Asignación de lead de tarjeta");
            await _context.SaveChangesAsync(ct);
            return await GetCardLeadDtoAsync(lead.Id, ct);
        }

        public async Task<int> BulkAssignCardLeadsAsync(BulkAssignCardLeadsRequestDto request, CancellationToken ct = default)
        {
            if (request.LeadIds.Count == 0 || request.AgentIds.Count == 0)
                throw new BusinessException("LEAD_ASSIGN_001", "Debe seleccionar al menos un lead y un agente.", HttpStatusCode.BadRequest);

            var tenantId = RequireTenant();
            var leads = await _context.CardLeads
                .Where(l => l.TenantId == tenantId && !l.IsDeleted && request.LeadIds.Contains(l.Id))
                .ToListAsync(ct);

            for (var i = 0; i < leads.Count; i++)
            {
                var agentId = request.AgentIds[i % request.AgentIds.Count];
                leads[i].AssignedAgentId = agentId;
                leads[i].AssignedAt = DateTime.UtcNow;
            }
            AddAudit(tenantId, "CardLead", null, null, "CardLeadsBulkAssigned", null, $"{leads.Count} leads distribuidos", "Distribución masiva equitativa de leads");
            await _context.SaveChangesAsync(ct);
            return leads.Count;
        }

        public async Task<CardLeadDto> ValidateCardLeadAsync(int leadId, CancellationToken ct = default)
        {
            var tenantId = RequireTenant();
            var userId = RequireUser();
            var lead = await _context.CardLeads.FirstOrDefaultAsync(l => l.Id == leadId && l.TenantId == tenantId && !l.IsDeleted, ct)
                ?? throw new BusinessException("LEAD_404", "Oportunidad no encontrada.", HttpStatusCode.NotFound);

            lead.IsValidatedBySupervisor = true;
            lead.ValidatedByUserId = userId;
            lead.ValidatedAt = DateTime.UtcNow;
            AddAudit(tenantId, "CardLead", lead.Id, null, "CardLeadValidated", "Pending", "Validated", $"Venta de tarjeta validada por {_currentUser.Username}");
            await _context.SaveChangesAsync(ct);
            return await GetCardLeadDtoAsync(lead.Id, ct);
        }

        // ==================== MI DÍA / WORK QUEUE ====================
        public async Task<MyDayQueueDto> GetMyDayQueueAsync(CancellationToken ct = default)
        {
            var tenantId = RequireTenant();
            var userId = RequireUser();
            var today = DateTime.UtcNow.Date;
            var endOfToday = today.AddDays(1);
            var monthStart = new DateTime(today.Year, today.Month, 1, 0, 0, 0, DateTimeKind.Utc);

            var accBase = _context.PortfolioAccounts.AsNoTracking()
                .Include(a => a.PortfolioBatch).Include(a => a.AssignedCollector)
                .Where(a => a.TenantId == tenantId && !a.IsDeleted &&
                            a.Status != PortfolioAccountStatus.Paid &&
                            a.Status != PortfolioAccountStatus.Returned &&
                            a.LifecycleStatus != CaseLifecycleStatus.Returned);

            if (IsCollector())
                accBase = accBase.Where(a => a.AssignedCollectorId == userId);

            var callbacks = await accBase
                .Where(a => a.NextCallbackDate != null && a.NextCallbackDate < endOfToday)
                .OrderBy(a => a.NextCallbackDate).Take(25)
                .Select(MapAccountLite()).ToListAsync(ct);

            var promises = await accBase
                .Where(a => a.NextPromiseDate != null && a.NextPromiseDate < endOfToday)
                .OrderBy(a => a.NextPromiseDate).Take(25)
                .Select(MapAccountLite()).ToListAsync(ct);

            var critical = await accBase
                .Where(a => a.DaysPastDue >= 60)
                .OrderByDescending(a => a.DaysPastDue).ThenByDescending(a => a.TotalDebt).Take(25)
                .Select(MapAccountLite()).ToListAsync(ct);

            var leadQuery = _context.CardLeads.AsNoTracking()
                .Include(l => l.Client).Include(l => l.Bank).Include(l => l.CardCatalog).Include(l => l.AssignedAgent)
                .Where(l => l.TenantId == tenantId && !l.IsDeleted &&
                            (l.Stage == CardLeadStage.Lead || (l.NextCallbackAt != null && l.NextCallbackAt < endOfToday)));

            if (IsCollector())
                leadQuery = leadQuery.Where(l => l.AssignedAgentId == userId);

            var leads = (await leadQuery.OrderBy(l => l.NextCallbackAt ?? l.CreationDate).Take(25).ToListAsync(ct))
                .Select(l => MapLead(l, l.Client)).ToList();

            var payQuery = _context.PortfolioAccountPayments.AsNoTracking()
                .Where(p => p.TenantId == tenantId && !p.IsDeleted && !p.IsReversed && p.PaymentDate >= monthStart);
            if (IsCollector())
                payQuery = payQuery.Where(p => p.PortfolioAccount.AssignedCollectorId == userId);

            var reconciled = await payQuery.Where(p => p.ReconciliationStatus == PaymentReconciliationStatus.Reconciled).SumAsync(p => (decimal?)p.Amount, ct) ?? 0m;
            var reported = await payQuery.Where(p => p.ReconciliationStatus == PaymentReconciliationStatus.Reported).SumAsync(p => (decimal?)p.Amount, ct) ?? 0m;

            var cardsQuery = _context.CardLeads.AsNoTracking()
                .Where(l => l.TenantId == tenantId && !l.IsDeleted && l.Stage == CardLeadStage.DeliveredActivated && l.ClosedAt >= monthStart);
            if (IsCollector()) cardsQuery = cardsQuery.Where(l => l.AssignedAgentId == userId);
            var cardsActivated = await cardsQuery.CountAsync(ct);

            var actionsToday = await _context.PortfolioAccountActions.AsNoTracking()
                .CountAsync(a => a.TenantId == tenantId && !a.IsDeleted && a.ActionDate >= today && (!IsCollector() || a.CreatedByUserId == userId), ct);

            return new MyDayQueueDto
            {
                GeneratedAt = DateTime.UtcNow,
                ReconciledRecoveryThisMonth = reconciled,
                ReportedPendingThisMonth = reported,
                CardsActivatedThisMonth = cardsActivated,
                ActionsToday = actionsToday,
                CallbacksToday = callbacks,
                PromisesDueOrOverdue = promises,
                CriticalDelinquencyAccounts = critical,
                PriorityCardLeads = leads
            };
        }

        // ==================== WFM LIVE STATUS ====================
        public async Task<LiveAgentStatusItemDto> UpdateMyLiveStatusAsync(AgentLiveStatus status, CancellationToken ct = default)
        {
            var tenantId = RequireTenant();
            var userId = RequireUser();
            var user = await _context.Users.Include(u => u.Role).Include(u => u.Team)
                .FirstOrDefaultAsync(u => u.Id == userId && u.TenantId == tenantId && !u.IsDeleted, ct)
                ?? throw new BusinessException("USER_404", "Usuario no encontrado.", HttpStatusCode.NotFound);

            user.LiveStatus = status;
            user.LiveStatusUpdatedAt = DateTime.UtcNow;

            var today = DateTime.UtcNow.Date;
            var log = await _context.AttendanceLogs
                .FirstOrDefaultAsync(l => l.TenantId == tenantId && l.UserId == userId && l.WorkDate == today && !l.IsDeleted, ct);
            if (log != null)
            {
                log.LiveStatus = status;
                log.LastStatusChangeAt = DateTime.UtcNow;
            }

            await _context.SaveChangesAsync(ct);
            return new LiveAgentStatusItemDto
            {
                UserId = user.Id, FullName = user.FullName, Username = user.Username,
                Role = user.Role.Name, Specialty = user.AgentSpecialty, TeamName = user.Team?.Name,
                LiveStatus = user.LiveStatus, LiveStatusUpdatedAt = user.LiveStatusUpdatedAt
            };
        }

        public async Task<IReadOnlyList<LiveAgentStatusItemDto>> GetLiveTeamStatusBoardAsync(CancellationToken ct = default)
        {
            var tenantId = RequireTenant();
            return await _context.Users.AsNoTracking()
                .Include(u => u.Role).Include(u => u.Team)
                .Where(u => u.TenantId == tenantId && !u.IsDeleted && u.Active)
                .OrderByDescending(u => u.LiveStatus).ThenBy(u => u.FullName)
                .Select(u => new LiveAgentStatusItemDto
                {
                    UserId = u.Id, FullName = u.FullName, Username = u.Username,
                    Role = u.Role.Name, Specialty = u.AgentSpecialty,
                    TeamName = u.Team != null ? u.Team.Name : null,
                    LiveStatus = u.LiveStatus, LiveStatusUpdatedAt = u.LiveStatusUpdatedAt
                }).ToListAsync(ct);
        }

        // ==================== BPO KPI REPORT ====================
        public async Task<BpoKpiReportDto> GetBpoKpiReportAsync(DateTime? from = null, DateTime? to = null, CancellationToken ct = default)
        {
            var tenantId = RequireTenant();
            var start = from ?? DateTime.UtcNow.Date.AddDays(-30);
            var end = to ?? DateTime.UtcNow.Date.AddDays(1);

            var accounts = await _context.PortfolioAccounts.AsNoTracking()
                .Where(a => a.TenantId == tenantId && !a.IsDeleted && (!IsCollector() || a.AssignedCollectorId == RequireUser()))
                .Select(a => new { a.Id, a.DaysPastDue, a.TotalDebt, a.AssignedCollectorId })
                .ToListAsync(ct);

            var payments = await _context.PortfolioAccountPayments.AsNoTracking()
                .Where(p => p.TenantId == tenantId && !p.IsDeleted && !p.IsReversed && p.PaymentDate >= start && p.PaymentDate < end && (!IsCollector() || p.PortfolioAccount.AssignedCollectorId == RequireUser()))
                .Select(p => new { p.PortfolioAccountId, p.Amount, p.ReconciliationStatus, p.PortfolioAccount.AssignedCollectorId })
                .ToListAsync(ct);

            var actions = await _context.PortfolioAccountActions.AsNoTracking()
                .Include(a => a.Disposition)
                .Where(a => a.TenantId == tenantId && !a.IsDeleted && a.ActionDate >= start && a.ActionDate < end && (!IsCollector() || a.CreatedByUserId == RequireUser()))
                .Select(a => new { a.CreatedByUserId, a.Outcome, IsEffective = a.Disposition != null ? a.Disposition.IsEffectiveContact : a.Outcome != CollectionOutcome.NoContact })
                .ToListAsync(ct);

            var leads = await _context.CardLeads.AsNoTracking()
                .Where(l => l.TenantId == tenantId && !l.IsDeleted && (!IsCollector() || l.AssignedAgentId == RequireUser()))
                .Select(l => new { l.AssignedAgentId, l.Stage })
                .ToListAsync(ct);

            var reconciledByAccount = payments.Where(p => p.ReconciliationStatus == PaymentReconciliationStatus.Reconciled)
                .GroupBy(p => p.PortfolioAccountId).ToDictionary(g => g.Key, g => g.Sum(x => x.Amount));

            string BucketFor(int dpd) => dpd <= 30 ? "0-30 días" : dpd <= 60 ? "31-60 días" : dpd <= 90 ? "61-90 días" : "90+ días";
            var buckets = new[] { "0-30 días", "31-60 días", "61-90 días", "90+ días" }.Select(b =>
            {
                var group = accounts.Where(a => BucketFor(a.DaysPastDue) == b).ToList();
                var debt = group.Sum(a => a.TotalDebt);
                var rec = group.Sum(a => reconciledByAccount.TryGetValue(a.Id, out var r) ? r : 0m);
                return new DelinquencyBucketKpiDto
                {
                    Bucket = b, AccountsCount = group.Count, TotalDebt = debt, ReconciledRecovered = rec,
                    RecoveryRate = debt > 0 ? Math.Round((rec / debt) * 100m, 2) : 0m
                };
            }).ToList();

            var totalRec = payments.Where(p => p.ReconciliationStatus == PaymentReconciliationStatus.Reconciled).Sum(p => p.Amount);
            var totalRep = payments.Where(p => p.ReconciliationStatus == PaymentReconciliationStatus.Reported).Sum(p => p.Amount);
            var contactRate = actions.Count > 0 ? Math.Round((decimal)actions.Count(a => a.IsEffective) / actions.Count * 100m, 2) : 0m;
            var promisesCount = actions.Count(a => a.Outcome == CollectionOutcome.PromiseToPay);
            var paidPromisesCount = payments.Count(p => p.ReconciliationStatus == PaymentReconciliationStatus.Reconciled);
            var promiseRate = promisesCount > 0 ? Math.Min(100m, Math.Round((decimal)paidPromisesCount / promisesCount * 100m, 2)) : 0m;
            var cardsActivated = leads.Count(l => l.Stage == CardLeadStage.DeliveredActivated);
            var cardConv = leads.Count > 0 ? Math.Round((decimal)cardsActivated / leads.Count * 100m, 2) : 0m;

            var agents = await _context.Users.AsNoTracking()
                .Where(u => u.TenantId == tenantId && !u.IsDeleted && u.Active && u.Role.Name == AppRoles.Collector && (!IsCollector() || u.Id == RequireUser()))
                .Select(u => new { u.Id, u.FullName, u.AgentSpecialty })
                .ToListAsync(ct);

            var ranking = agents.Select(ag =>
            {
                var agActions = actions.Where(a => a.CreatedByUserId == ag.Id).ToList();
                var agRec = payments.Where(p => p.AssignedCollectorId == ag.Id && p.ReconciliationStatus == PaymentReconciliationStatus.Reconciled).Sum(p => p.Amount);
                var agRep = payments.Where(p => p.AssignedCollectorId == ag.Id && p.ReconciliationStatus == PaymentReconciliationStatus.Reported).Sum(p => p.Amount);
                var agLeads = leads.Where(l => l.AssignedAgentId == ag.Id).ToList();
                var agCards = agLeads.Count(l => l.Stage == CardLeadStage.DeliveredActivated);
                return new AgentRankingKpiDto
                {
                    AgentId = ag.Id, AgentName = ag.FullName, Specialty = ag.AgentSpecialty,
                    TotalActions = agActions.Count, EffectiveContacts = agActions.Count(a => a.IsEffective),
                    ContactRate = agActions.Count > 0 ? Math.Round((decimal)agActions.Count(a => a.IsEffective) / agActions.Count * 100m, 2) : 0m,
                    ReconciledRecovered = agRec, ReportedPending = agRep, CardsActivated = agCards,
                    CardConversionRate = agLeads.Count > 0 ? Math.Round((decimal)agCards / agLeads.Count * 100m, 2) : 0m
                };
            }).OrderByDescending(r => r.ReconciledRecovered).ThenByDescending(r => r.CardsActivated).ToList();

            return new BpoKpiReportDto
            {
                TotalReconciledRecovery = totalRec,
                TotalReportedPending = totalRep,
                ContactRate = contactRate,
                PromiseFulfillmentRate = promiseRate,
                TotalCardLeads = leads.Count,
                CardsActivated = cardsActivated,
                CardConversionRate = cardConv,
                RecoveryByBucket = buckets,
                AgentRanking = ranking
            };
        }

        // ==================== HELPERS ====================
        private async Task<CardLeadDto> GetCardLeadDtoAsync(int leadId, CancellationToken ct)
        {
            var lead = await _context.CardLeads.AsNoTracking()
                .Include(l => l.Client).Include(l => l.Bank).Include(l => l.CardCatalog)
                .Include(l => l.AssignedAgent).Include(l => l.ValidatedByUser)
                .FirstAsync(l => l.Id == leadId, ct);
            return MapLead(lead, lead.Client);
        }

        private static CardLeadDto MapLead(CardLead l, Client client) => new()
        {
            Id = l.Id, ClientId = l.ClientId, ClientName = client.FullName,
            ClientDocumentNumber = client.DocumentNumber, ClientPhone = client.Phone,
            BankId = l.BankId, BankName = l.Bank?.Name,
            CardCatalogId = l.CardCatalogId, CardCatalogName = l.CardCatalog?.Name,
            AssignedAgentId = l.AssignedAgentId, AssignedAgentName = l.AssignedAgent?.FullName,
            Stage = l.Stage, PreapprovedLimit = l.PreapprovedLimit, ApprovedLimit = l.ApprovedLimit,
            Source = l.Source, NextCallbackAt = l.NextCallbackAt, LastInteractionAt = l.LastInteractionAt,
            ClosedAt = l.ClosedAt, RejectionReason = l.RejectionReason, Notes = l.Notes,
            IsValidatedBySupervisor = l.IsValidatedBySupervisor,
            ValidatedByName = l.ValidatedByUser?.FullName, ValidatedAt = l.ValidatedAt,
            CreationDate = l.CreationDate
        };

        private static System.Linq.Expressions.Expression<Func<PortfolioAccount, PortfolioAccountDto>> MapAccountLite() => a => new PortfolioAccountDto
        {
            Id = a.Id, PortfolioBatchId = a.PortfolioBatchId, BankId = a.BankId, ClientId = a.ClientId,
            BatchCode = a.PortfolioBatch.BatchCode, BatchName = a.PortfolioBatch.Name,
            SourceEntity = a.PortfolioBatch.SourceEntity, Currency = a.PortfolioBatch.Currency,
            CollectionType = a.PortfolioBatch.CollectionType, ExternalAccountNumber = a.ExternalAccountNumber,
            DocumentNumber = a.DocumentNumber, DebtorName = a.DebtorName, Phone = a.Phone,
            ProductName = a.ProductName, TotalDebt = a.TotalDebt, PaidAmount = a.PaidAmount,
            RemainingBalance = a.TotalDebt - a.PaidAmount > 0 ? a.TotalDebt - a.PaidAmount : 0,
            DaysPastDue = a.DaysPastDue, Status = a.Status, LifecycleStatus = a.LifecycleStatus,
            RefusalReason = a.RefusalReason, EscalatedAt = a.EscalatedAt,
            AssignedCollectorId = a.AssignedCollectorId,
            AssignedCollectorName = a.AssignedCollector != null ? a.AssignedCollector.FullName : null,
            LastActionDate = a.LastActionDate, NextCallbackDate = a.NextCallbackDate,
            NextPromiseDate = a.NextPromiseDate, NextPromiseAmount = a.NextPromiseAmount
        };
    }
}
