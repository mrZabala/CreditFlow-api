using CreditFlow.Common.Enums;

namespace CreditFlow.BussinesLogic.Dtos.Portfolios
{
    public class PortfolioPreviewResponseDto
    {
        public string FileName { get; set; } = string.Empty;
        public string FileType { get; set; } = string.Empty;
        public int TotalRowsDetected { get; set; }
        public int ValidRows { get; set; }
        public int DuplicateRows { get; set; }
        public int InvalidRows { get; set; }
        public decimal TotalDebtAmount { get; set; }
        public IReadOnlyList<string> DetectedColumns { get; set; } = Array.Empty<string>();
        public PortfolioColumnMappingDto SuggestedMapping { get; set; } = new();
        public IReadOnlyList<PortfolioSampleRowDto> SampleRows { get; set; } = Array.Empty<PortfolioSampleRowDto>();
        public IReadOnlyList<string> Warnings { get; set; } = Array.Empty<string>();
    }

    public class PortfolioColumnMappingDto
    {
        public string? DocumentNumber { get; set; }
        public string? DebtorName { get; set; }
        public string? ExternalAccountNumber { get; set; }
        public string? Phone { get; set; }
        public string? SecondaryPhone { get; set; }
        public string? Email { get; set; }
        public string? Address { get; set; }
        public string? ProductName { get; set; }
        public string? PrincipalBalance { get; set; }
        public string? InterestBalance { get; set; }
        public string? LateFeeBalance { get; set; }
        public string? TotalDebt { get; set; }
        public string? DaysPastDue { get; set; }
    }

    public class PortfolioSampleRowDto
    {
        public int RowNumber { get; set; }
        public string DocumentNumber { get; set; } = string.Empty;
        public string DebtorName { get; set; } = string.Empty;
        public string ExternalAccountNumber { get; set; } = string.Empty;
        public string Phone { get; set; } = string.Empty;
        public decimal TotalDebt { get; set; }
        public int DaysPastDue { get; set; }
        public string ProductName { get; set; } = string.Empty;
        public Dictionary<string, string> ExtraData { get; set; } = new();
        public bool IsValid { get; set; }
        public string? ValidationError { get; set; }
    }

    public class PortfolioMappingTemplateDto { public int Id { get; set; } public string Name { get; set; } = string.Empty; public string SourceEntity { get; set; } = string.Empty; public string Currency { get; set; } = "DOP"; public PortfolioColumnMappingDto ColumnMapping { get; set; } = new(); }
    public class PortfolioBatchDto { public int Id { get; set; } public string BatchCode { get; set; } = string.Empty; public string Name { get; set; } = string.Empty; public string SourceEntity { get; set; } = string.Empty; public string Currency { get; set; } = "DOP"; public PortfolioCollectionType CollectionType { get; set; } public string FileName { get; set; } = string.Empty; public string FileType { get; set; } = string.Empty; public int TotalRecords { get; set; } public int ValidRecords { get; set; } public int InvalidRecords { get; set; } public int AssignedRecords { get; set; } public int UnassignedRecords { get; set; } public decimal TotalDebtAmount { get; set; } public decimal RecoveredAmount { get; set; } public PortfolioBatchStatus Status { get; set; } public string ImportedBy { get; set; } = string.Empty; public DateTime CreationDate { get; set; } public IReadOnlyList<CollectorDistributionDto>? CollectorDistribution { get; set; } }
    public class PortfolioAccountDto { public int Id { get; set; } public int PortfolioBatchId { get; set; } public string BatchCode { get; set; } = string.Empty; public string BatchName { get; set; } = string.Empty; public string SourceEntity { get; set; } = string.Empty; public string Currency { get; set; } = "DOP"; public PortfolioCollectionType CollectionType { get; set; } public string ExternalAccountNumber { get; set; } = string.Empty; public string DocumentNumber { get; set; } = string.Empty; public string DebtorName { get; set; } = string.Empty; public string Phone { get; set; } = string.Empty; public string? SecondaryPhone { get; set; } public string? Email { get; set; } public string? Address { get; set; } public string? ProductName { get; set; } public decimal PrincipalBalance { get; set; } public decimal InterestBalance { get; set; } public decimal LateFeeBalance { get; set; } public decimal TotalDebt { get; set; } public decimal PaidAmount { get; set; } public decimal RemainingBalance { get; set; } public int DaysPastDue { get; set; } public PortfolioAccountStatus Status { get; set; } public CaseLifecycleStatus LifecycleStatus { get; set; } = CaseLifecycleStatus.New; public DateTime? ReturnedAt { get; set; } public string? ReturnedReason { get; set; } public DateTime? ReopenedAt { get; set; } public string? ReopenedBy { get; set; } public string? ReopenReason { get; set; } public int? AssignedCollectorId { get; set; } public string? AssignedCollectorName { get; set; } public DateTime? AssignedAt { get; set; } public DateTime? LastActionDate { get; set; } public DateTime? NextPromiseDate { get; set; } public decimal? NextPromiseAmount { get; set; } public bool HasActivePaymentPlan { get; set; } public DateTime? NextPlanDueDate { get; set; } public decimal? NextPlanInstallmentAmount { get; set; } public string? Notes { get; set; } public Dictionary<string, string> ExtraData { get; set; } = new(); }
    public class PortfolioAccountActionDto { public int Id { get; set; } public int PortfolioAccountId { get; set; } public DateTime ActionDate { get; set; } public CollectionChannel Channel { get; set; } public CollectionOutcome Outcome { get; set; } public PortfolioAccountStatus ResultingStatus { get; set; } public string Notes { get; set; } = string.Empty; public DateTime? PromiseDate { get; set; } public decimal? PromisedAmount { get; set; } public string CreatedBy { get; set; } = string.Empty; }
    public class AssignPortfolioRequestDto { public IReadOnlyList<int> CollectorIds { get; set; } = Array.Empty<int>(); public SplitStrategy Strategy { get; set; } = SplitStrategy.EqualCount; public bool OnlyUnassigned { get; set; } = true; public int? MaxAccountsToAssign { get; set; } public IReadOnlyList<int>? AccountIds { get; set; } }
    public class ReassignAccountRequestDto { public int CollectorId { get; set; } }
    public class BulkReassignAccountsRequestDto { public IReadOnlyList<int> AccountIds { get; set; } = Array.Empty<int>(); public int CollectorId { get; set; } }
    public class AssignPortfolioResponseDto { public int BatchId { get; set; } public int AssignedTotal { get; set; } public IReadOnlyList<CollectorDistributionDto> Distribution { get; set; } = Array.Empty<CollectorDistributionDto>(); }
    public class CollectorDistributionDto { public int CollectorId { get; set; } public string CollectorName { get; set; } = string.Empty; public string CollectorUsername { get; set; } = string.Empty; public int AssignedAccounts { get; set; } public int ContactedAccounts { get; set; } public int PaidAccounts { get; set; } public decimal AssignedDebt { get; set; } public decimal RecoveredAmount { get; set; } }
    public class LogAccountActionRequestDto { public CollectionChannel Channel { get; set; } public CollectionOutcome Outcome { get; set; } public PortfolioAccountStatus NewStatus { get; set; } public string Notes { get; set; } = string.Empty; public DateTime? PromiseDate { get; set; } public decimal? PromisedAmount { get; set; } }
    public class CreatePaymentPlanRequestDto { public decimal AgreedTotalAmount { get; set; } public decimal DownPaymentAmount { get; set; } public int InstallmentsCount { get; set; } public PaymentPlanFrequency Frequency { get; set; } = PaymentPlanFrequency.Monthly; public DateTime FirstDueDate { get; set; } public string? Notes { get; set; } }
    public class PortfolioPaymentPlanInstallmentDto { public int Id { get; set; } public int InstallmentNumber { get; set; } public DateTime DueDate { get; set; } public decimal ScheduledAmount { get; set; } public decimal PaidAmount { get; set; } public decimal RemainingAmount { get; set; } public DateTime? PaidDate { get; set; } public InstallmentStatus Status { get; set; } }
    public class PortfolioPaymentPlanDto { public int Id { get; set; } public int PortfolioAccountId { get; set; } public string DebtorName { get; set; } = string.Empty; public string ExternalAccountNumber { get; set; } = string.Empty; public string Currency { get; set; } = "DOP"; public decimal AgreedTotalAmount { get; set; } public decimal DownPaymentAmount { get; set; } public decimal DiscountAmount { get; set; } public decimal DiscountPercentage { get; set; } public int InstallmentsCount { get; set; } public PaymentPlanFrequency Frequency { get; set; } public DateTime FirstDueDate { get; set; } public PaymentPlanStatus Status { get; set; } public string? ApprovedBy { get; set; } public DateTime? ApprovedAt { get; set; } public string? RejectionReason { get; set; } public string? Notes { get; set; } public DateTime CreationDate { get; set; } public string CreatedBy { get; set; } = string.Empty; public IReadOnlyList<PortfolioPaymentPlanInstallmentDto> Installments { get; set; } = Array.Empty<PortfolioPaymentPlanInstallmentDto>(); }
    public class RegisterAccountPaymentRequestDto { public decimal Amount { get; set; } public PaymentMethod PaymentMethod { get; set; } = PaymentMethod.Cash; public DateTime? PaymentDate { get; set; } public string? ReferenceNumber { get; set; } public string? IdempotencyKey { get; set; } public string? EvidenceFileName { get; set; } public string? EvidenceContentType { get; set; } public string? EvidenceDataBase64 { get; set; } public string? Notes { get; set; } }
    public class PortfolioAccountPaymentDto { public int Id { get; set; } public int PortfolioAccountId { get; set; } public int? PaymentPlanId { get; set; } public string ReceiptNumber { get; set; } = string.Empty; public DateTime PaymentDate { get; set; } public decimal Amount { get; set; } public PaymentMethod PaymentMethod { get; set; } public string? ReferenceNumber { get; set; } public string? EvidenceFileName { get; set; } public string? EvidenceContentType { get; set; } public string? EvidenceDataBase64 { get; set; } public string? Notes { get; set; } public bool IsReversed { get; set; } public string? ReversalReason { get; set; } public DateTime? ReversedAt { get; set; } public string CreatedBy { get; set; } = string.Empty; }
    public class TransitionCaseStatusRequestDto { public CaseLifecycleStatus NewStatus { get; set; } public string? Reason { get; set; } }
    public class ReopenCaseRequestDto { public CaseLifecycleStatus TargetStatus { get; set; } = CaseLifecycleStatus.InProgress; public string Reason { get; set; } = string.Empty; }
    public class RejectPaymentPlanRequestDto { public string Reason { get; set; } = string.Empty; }
    public class PortfolioAuditLogDto { public int Id { get; set; } public int? PortfolioAccountId { get; set; } public string? DebtorName { get; set; } public string ActionType { get; set; } = string.Empty; public string? PreviousValue { get; set; } public string? NewValue { get; set; } public string Reason { get; set; } = string.Empty; public string PerformedBy { get; set; } = string.Empty; public DateTime PerformedAt { get; set; } }
    public class StaleCaseAlertDto { public int PortfolioAccountId { get; set; } public string DebtorName { get; set; } = string.Empty; public string ExternalAccountNumber { get; set; } = string.Empty; public string? AssignedCollectorName { get; set; } public decimal RemainingBalance { get; set; } public string Currency { get; set; } = "DOP"; public DateTime? LastActionDate { get; set; } public int DaysWithoutContact { get; set; } public CaseLifecycleStatus LifecycleStatus { get; set; } }
    public class UpcomingPlanInstallmentAlertDto { public int InstallmentId { get; set; } public int PaymentPlanId { get; set; } public int PortfolioAccountId { get; set; } public string DebtorName { get; set; } = string.Empty; public string ExternalAccountNumber { get; set; } = string.Empty; public string Currency { get; set; } = "DOP"; public int InstallmentNumber { get; set; } public DateTime DueDate { get; set; } public decimal ScheduledAmount { get; set; } public decimal RemainingAmount { get; set; } public bool IsOverdue { get; set; } }
    public class MyPortfolioSummaryDto { public int TotalAssigned { get; set; } public int NewCount { get; set; } public int InProgressCount { get; set; } public int ManagedCount { get; set; } public int CompletedCount { get; set; } public int WrittenOffCount { get; set; } public int ReturnedCount { get; set; } public int PendingCount { get; set; } public int ContactedCount { get; set; } public int PromiseToPayCount { get; set; } public int InPaymentProcessCount { get; set; } public int PaidCount { get; set; } public int OverduePromisesCount { get; set; } public int PromisesTodayCount { get; set; } public int UncontactedCount { get; set; } public decimal EffectivenessRate { get; set; } public decimal CollectorMaxDiscountPercentage { get; set; } = 15m; public decimal TotalAssignedDebt { get; set; } public decimal RecoveredAmount { get; set; } public int ActionsToday { get; set; } public int AttendedClientsCount { get; set; } public int TargetClientsCount { get; set; } public decimal CollectionGoalAmount { get; set; } public decimal GoalCompletionPercentage { get; set; } public DateTime? GoalDueDate { get; set; } public int DaysRemaining { get; set; } public string Currency { get; set; } = "DOP"; public string? TeamName { get; set; } public string? SupervisorName { get; set; } public IReadOnlyList<UpcomingPlanInstallmentAlertDto> UpcomingPlanInstallments { get; set; } = Array.Empty<UpcomingPlanInstallmentAlertDto>(); }
    public class MyPortfolioQueueDto { public MyPortfolioSummaryDto Summary { get; set; } = new(); public CreditFlow.Common.Models.PagedResponseDto<PortfolioAccountDto> Accounts { get; set; } = new(); }
}
