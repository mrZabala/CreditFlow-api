using CreditFlow.BussinesLogic.Dtos.Portfolios;
using CreditFlow.Common.Enums;

namespace CreditFlow.BussinesLogic.Dtos.Bpo
{
    public class BankDto
    {
        public int Id { get; set; }
        public string Code { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public string? ContactName { get; set; }
        public string? ContactEmail { get; set; }
        public string? ContactPhone { get; set; }
        public string DefaultCurrency { get; set; } = "DOP";
        public string? Notes { get; set; }
        public bool Active { get; set; }
    }

    public class UpsertBankRequestDto
    {
        public string Code { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public string? ContactName { get; set; }
        public string? ContactEmail { get; set; }
        public string? ContactPhone { get; set; }
        public string DefaultCurrency { get; set; } = "DOP";
        public string? Notes { get; set; }
        public bool Active { get; set; } = true;
    }

    public class CardCatalogDto
    {
        public int Id { get; set; }
        public int BankId { get; set; }
        public string BankName { get; set; } = string.Empty;
        public string Code { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public string Network { get; set; } = "Visa";
        public string Currency { get; set; } = "DOP";
        public decimal MinLimit { get; set; }
        public decimal MaxLimit { get; set; }
        public decimal AnnualFee { get; set; }
        public decimal InterestRate { get; set; }
        public string? Requirements { get; set; }
        public string? Benefits { get; set; }
        public bool Active { get; set; }
    }

    public class UpsertCardCatalogRequestDto
    {
        public int BankId { get; set; }
        public string Code { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public string Network { get; set; } = "Visa";
        public string Currency { get; set; } = "DOP";
        public decimal MinLimit { get; set; }
        public decimal MaxLimit { get; set; }
        public decimal AnnualFee { get; set; }
        public decimal InterestRate { get; set; }
        public string? Requirements { get; set; }
        public string? Benefits { get; set; }
        public bool Active { get; set; } = true;
    }

    public class DispositionCategoryDto
    {
        public int Id { get; set; }
        public string Code { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public DispositionScope Scope { get; set; }
        public int SortOrder { get; set; }
        public bool Active { get; set; }
        public IReadOnlyList<DispositionDto> Dispositions { get; set; } = Array.Empty<DispositionDto>();
    }

    public class UpsertDispositionCategoryRequestDto
    {
        public string Code { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public DispositionScope Scope { get; set; } = DispositionScope.Collection;
        public int SortOrder { get; set; }
        public bool Active { get; set; } = true;
    }

    public class DispositionDto
    {
        public int Id { get; set; }
        public int CategoryId { get; set; }
        public string CategoryName { get; set; } = string.Empty;
        public string Code { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public bool IsEffectiveContact { get; set; }
        public bool RequiresCallbackDate { get; set; }
        public bool RequiresPromiseAmountAndDate { get; set; }
        public PortfolioAccountStatus? SuggestedAccountStatus { get; set; }
        public CardLeadStage? SuggestedLeadStage { get; set; }
        public int SortOrder { get; set; }
        public bool Active { get; set; }
    }

    public class UpsertDispositionRequestDto
    {
        public int CategoryId { get; set; }
        public string Code { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public bool IsEffectiveContact { get; set; }
        public bool RequiresCallbackDate { get; set; }
        public bool RequiresPromiseAmountAndDate { get; set; }
        public PortfolioAccountStatus? SuggestedAccountStatus { get; set; }
        public CardLeadStage? SuggestedLeadStage { get; set; }
        public int SortOrder { get; set; }
        public bool Active { get; set; } = true;
    }

    public class ContactTemplateDto
    {
        public int Id { get; set; }
        public string Code { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public ContactTemplateChannel Channel { get; set; }
        public DispositionScope Scope { get; set; }
        public string? Subject { get; set; }
        public string Body { get; set; } = string.Empty;
        public bool Active { get; set; }
    }

    public class UpsertContactTemplateRequestDto
    {
        public string Code { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public ContactTemplateChannel Channel { get; set; } = ContactTemplateChannel.WhatsApp;
        public DispositionScope Scope { get; set; } = DispositionScope.Collection;
        public string? Subject { get; set; }
        public string Body { get; set; } = string.Empty;
        public bool Active { get; set; } = true;
    }

    public class ClientPhoneDto
    {
        public int Id { get; set; }
        public int ClientId { get; set; }
        public string PhoneNumber { get; set; } = string.Empty;
        public PhoneType Type { get; set; }
        public PhoneStatus Status { get; set; }
        public string? Relationship { get; set; }
        public bool IsPrimary { get; set; }
        public bool IsWhatsAppEnabled { get; set; }
        public bool IsVerified { get; set; }
        public int AttemptCount { get; set; }
        public int SuccessfulContacts { get; set; }
        public DateTime? LastAttemptAt { get; set; }
        public string? Notes { get; set; }
    }

    public class AddClientPhoneRequestDto
    {
        public string PhoneNumber { get; set; } = string.Empty;
        public PhoneType Type { get; set; } = PhoneType.Mobile;
        public PhoneStatus Status { get; set; } = PhoneStatus.ActiveValidated;
        public string? Relationship { get; set; }
        public bool IsPrimary { get; set; }
        public bool IsWhatsAppEnabled { get; set; }
        public string? Notes { get; set; }
    }

    public class UpdateClientPhoneStatusRequestDto
    {
        public PhoneStatus Status { get; set; }
        public string? Relationship { get; set; }
        public string? Notes { get; set; }
        public bool RecordAttempt { get; set; } = true;
        public bool? IsPrimary { get; set; }
        public bool? IsWhatsAppEnabled { get; set; }
    }

    public class Client360ListItemDto
    {
        public int Id { get; set; }
        public string DocumentNumber { get; set; } = string.Empty;
        public string FullName { get; set; } = string.Empty;
        public string Phone { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public RiskLevel RiskLevel { get; set; }
        public bool HasPreapprovedCard { get; set; }
        public string? PreapprovedCardName { get; set; }
        public decimal? PreapprovedLimit { get; set; }
        public int ActiveAccountsCount { get; set; }
        public decimal TotalRemainingDebt { get; set; }
        public int MaxDaysPastDue { get; set; }
        public int ActiveCardLeadsCount { get; set; }
    }

    public class Client360Dto
    {
        public int Id { get; set; }
        public string DocumentNumber { get; set; } = string.Empty;
        public string? ExternalBankClientId { get; set; }
        public string FullName { get; set; } = string.Empty;
        public string? PhotoUrl { get; set; }
        public string Phone { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string Address { get; set; } = string.Empty;
        public decimal MonthlyIncome { get; set; }
        public decimal CreditLimit { get; set; }
        public RiskLevel RiskLevel { get; set; }
        public bool HasPreapprovedCard { get; set; }
        public int? PreapprovedCardCatalogId { get; set; }
        public string? PreapprovedCardName { get; set; }
        public decimal? PreapprovedLimit { get; set; }
        public decimal TotalDebt { get; set; }
        public decimal TotalReconciledPaid { get; set; }
        public decimal TotalReportedPending { get; set; }
        public int TotalInteractions { get; set; }
        public int EffectiveContactsCount { get; set; }
        public int PreviousPromisesCount { get; set; }
        public int BrokenPromisesCount { get; set; }
        public IReadOnlyList<ClientPhoneDto> Phones { get; set; } = Array.Empty<ClientPhoneDto>();
        public IReadOnlyList<PortfolioAccountDto> Accounts { get; set; } = Array.Empty<PortfolioAccountDto>();
        public IReadOnlyList<CardLeadDto> CardLeads { get; set; } = Array.Empty<CardLeadDto>();
    }

    public class ClientInteractionGridItemDto
    {
        public int Id { get; set; }
        public int PortfolioAccountId { get; set; }
        public string ExternalAccountNumber { get; set; } = string.Empty;
        public string? BankName { get; set; }
        public DateTime ActionDate { get; set; }
        public CollectionChannel Channel { get; set; }
        public CollectionOutcome Outcome { get; set; }
        public PortfolioAccountStatus ResultingStatus { get; set; }
        public string? PhoneUsed { get; set; }
        public PhoneStatus? PhoneStatusAtAction { get; set; }
        public int? CallDurationSeconds { get; set; }
        public string? RecordingUrl { get; set; }
        public int? DispositionCategoryId { get; set; }
        public string? DispositionCategoryName { get; set; }
        public int? DispositionId { get; set; }
        public string? DispositionName { get; set; }
        public DateTime? CallbackScheduledAt { get; set; }
        public DateTime? PromiseDate { get; set; }
        public decimal? PromisedAmount { get; set; }
        public string Notes { get; set; } = string.Empty;
        public int CreatedByUserId { get; set; }
        public string AgentName { get; set; } = string.Empty;
    }

    public class CardLeadDto
    {
        public int Id { get; set; }
        public int ClientId { get; set; }
        public string ClientName { get; set; } = string.Empty;
        public string ClientDocumentNumber { get; set; } = string.Empty;
        public string ClientPhone { get; set; } = string.Empty;
        public int? BankId { get; set; }
        public string? BankName { get; set; }
        public int? CardCatalogId { get; set; }
        public string? CardCatalogName { get; set; }
        public int? AssignedAgentId { get; set; }
        public string? AssignedAgentName { get; set; }
        public CardLeadStage Stage { get; set; }
        public decimal? PreapprovedLimit { get; set; }
        public decimal? ApprovedLimit { get; set; }
        public string Source { get; set; } = string.Empty;
        public DateTime? NextCallbackAt { get; set; }
        public DateTime? LastInteractionAt { get; set; }
        public DateTime? ClosedAt { get; set; }
        public string? RejectionReason { get; set; }
        public string? Notes { get; set; }
        public bool IsValidatedBySupervisor { get; set; }
        public string? ValidatedByName { get; set; }
        public DateTime? ValidatedAt { get; set; }
        public DateTime CreationDate { get; set; }
    }

    public class CreateCardLeadRequestDto
    {
        public int ClientId { get; set; }
        public int? BankId { get; set; }
        public int? CardCatalogId { get; set; }
        public int? AssignedAgentId { get; set; }
        public decimal? PreapprovedLimit { get; set; }
        public string Source { get; set; } = "CrossSell";
        public string? Notes { get; set; }
    }

    public class MoveCardLeadStageRequestDto
    {
        public CardLeadStage Stage { get; set; }
        public decimal? ApprovedLimit { get; set; }
        public DateTime? NextCallbackAt { get; set; }
        public string? RejectionReason { get; set; }
        public string? Notes { get; set; }
    }

    public class AssignCardLeadRequestDto
    {
        public int AgentId { get; set; }
    }

    public class BulkAssignCardLeadsRequestDto
    {
        public IReadOnlyList<int> LeadIds { get; set; } = Array.Empty<int>();
        public IReadOnlyList<int> AgentIds { get; set; } = Array.Empty<int>();
    }

    public class MyDayQueueDto
    {
        public DateTime GeneratedAt { get; set; } = DateTime.UtcNow;
        public decimal ReconciledRecoveryThisMonth { get; set; }
        public decimal ReportedPendingThisMonth { get; set; }
        public int CardsActivatedThisMonth { get; set; }
        public int ActionsToday { get; set; }
        public IReadOnlyList<PortfolioAccountDto> CallbacksToday { get; set; } = Array.Empty<PortfolioAccountDto>();
        public IReadOnlyList<PortfolioAccountDto> PromisesDueOrOverdue { get; set; } = Array.Empty<PortfolioAccountDto>();
        public IReadOnlyList<PortfolioAccountDto> CriticalDelinquencyAccounts { get; set; } = Array.Empty<PortfolioAccountDto>();
        public IReadOnlyList<CardLeadDto> PriorityCardLeads { get; set; } = Array.Empty<CardLeadDto>();
    }

    public class DelinquencyBucketKpiDto
    {
        public string Bucket { get; set; } = string.Empty;
        public int AccountsCount { get; set; }
        public decimal TotalDebt { get; set; }
        public decimal ReconciledRecovered { get; set; }
        public decimal RecoveryRate { get; set; }
    }

    public class AgentRankingKpiDto
    {
        public int AgentId { get; set; }
        public string AgentName { get; set; } = string.Empty;
        public AgentSpecialty Specialty { get; set; }
        public int TotalActions { get; set; }
        public int EffectiveContacts { get; set; }
        public decimal ContactRate { get; set; }
        public decimal ReconciledRecovered { get; set; }
        public decimal ReportedPending { get; set; }
        public int CardsActivated { get; set; }
        public decimal CardConversionRate { get; set; }
    }

    public class BpoKpiReportDto
    {
        public decimal TotalReconciledRecovery { get; set; }
        public decimal TotalReportedPending { get; set; }
        public decimal ContactRate { get; set; }
        public decimal PromiseFulfillmentRate { get; set; }
        public int TotalCardLeads { get; set; }
        public int CardsActivated { get; set; }
        public decimal CardConversionRate { get; set; }
        public IReadOnlyList<DelinquencyBucketKpiDto> RecoveryByBucket { get; set; } = Array.Empty<DelinquencyBucketKpiDto>();
        public IReadOnlyList<AgentRankingKpiDto> AgentRanking { get; set; } = Array.Empty<AgentRankingKpiDto>();
    }

    public class UpdateLiveStatusRequestDto
    {
        public AgentLiveStatus LiveStatus { get; set; }
    }

    public class LiveAgentStatusItemDto
    {
        public int UserId { get; set; }
        public string FullName { get; set; } = string.Empty;
        public string Username { get; set; } = string.Empty;
        public string Role { get; set; } = string.Empty;
        public AgentSpecialty Specialty { get; set; }
        public string? TeamName { get; set; }
        public AgentLiveStatus LiveStatus { get; set; }
        public DateTime? LiveStatusUpdatedAt { get; set; }
    }
}
