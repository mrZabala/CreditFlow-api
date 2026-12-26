using CreditFlow.Common.Enums;

namespace CreditFlow.BussinesLogic.Dtos.Bpo
{
    public class PowerDialerNextDto
    {
        public bool HasNext { get; set; }
        public int? ClientId { get; set; }
        public int? AccountId { get; set; }
        public string? DebtorName { get; set; }
        public string? ExternalAccountNumber { get; set; }
        public string? Reason { get; set; }
        public int RemainingInQueue { get; set; }
    }

    public class ComplianceCheckDto
    {
        public int ClientId { get; set; }
        public bool IsWithinLegalHours { get; set; }
        public int LegalStartHour { get; set; }
        public int LegalEndHour { get; set; }
        public int ContactsToday { get; set; }
        public int MaxDailyContacts { get; set; }
        public bool LimitReached { get; set; }
        public string? WarningMessage { get; set; }
    }

    public class BatchReconciliationResultDto
    {
        public int TotalRows { get; set; }
        public int ReconciledExistingCount { get; set; }
        public int CreatedReconciledCount { get; set; }
        public int UnmatchedCount { get; set; }
        public decimal TotalReconciledAmount { get; set; }
        public IReadOnlyList<string> UnmatchedDetails { get; set; } = Array.Empty<string>();
    }

    public class QaEvaluationDto
    {
        public int Id { get; set; }
        public int PortfolioAccountActionId { get; set; }
        public int AgentUserId { get; set; }
        public string AgentName { get; set; } = string.Empty;
        public string EvaluatorName { get; set; } = string.Empty;
        public int GreetingScore { get; set; }
        public int VerificationScore { get; set; }
        public int ObjectionHandlingScore { get; set; }
        public int DispositionAccuracyScore { get; set; }
        public decimal TotalScore { get; set; }
        public bool Passed { get; set; }
        public string? Feedback { get; set; }
        public DateTime EvaluatedAt { get; set; }
    }

    public class CreateQaEvaluationRequestDto
    {
        public int PortfolioAccountActionId { get; set; }
        public int GreetingScore { get; set; }
        public int VerificationScore { get; set; }
        public int ObjectionHandlingScore { get; set; }
        public int DispositionAccuracyScore { get; set; }
        public string? Feedback { get; set; }
    }

    public class QaActionCandidateDto
    {
        public int ActionId { get; set; }
        public DateTime ActionDate { get; set; }
        public int AgentUserId { get; set; }
        public string AgentName { get; set; } = string.Empty;
        public string DebtorName { get; set; } = string.Empty;
        public string ExternalAccountNumber { get; set; } = string.Empty;
        public CollectionChannel Channel { get; set; }
        public string? PhoneUsed { get; set; }
        public int? CallDurationSeconds { get; set; }
        public string? RecordingUrl { get; set; }
        public string Notes { get; set; } = string.Empty;
        public bool AlreadyEvaluated { get; set; }
    }

    public class CommissionRuleDto
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public int MinDaysPastDue { get; set; }
        public int MaxDaysPastDue { get; set; }
        public decimal RecoveryCommissionPercentage { get; set; }
        public decimal CardActivationBonus { get; set; }
        public string Currency { get; set; } = "DOP";
        public bool Active { get; set; }
    }

    public class UpsertCommissionRuleRequestDto
    {
        public string Name { get; set; } = string.Empty;
        public int MinDaysPastDue { get; set; }
        public int MaxDaysPastDue { get; set; }
        public decimal RecoveryCommissionPercentage { get; set; }
        public decimal CardActivationBonus { get; set; }
        public string Currency { get; set; } = "DOP";
    }

    public class AgentCommissionSummaryDto
    {
        public int AgentId { get; set; }
        public string AgentName { get; set; } = string.Empty;
        public decimal ReconciledRecoveryAmount { get; set; }
        public decimal RecoveryCommissionAmount { get; set; }
        public int ValidatedCardsActivated { get; set; }
        public decimal CardBonusAmount { get; set; }
        public decimal TotalPayout { get; set; }
        public string Currency { get; set; } = "DOP";
    }

    public class TelephonyWebhookRequestDto
    {
        public int? ActionId { get; set; }
        public string? ExternalAccountNumber { get; set; }
        public string? PhoneUsed { get; set; }
        public int DurationSeconds { get; set; }
        public string? RecordingUrl { get; set; }
        public string? ExternalCallId { get; set; }
    }

    public class PortalLinkResponseDto
    {
        public string Token { get; set; } = string.Empty;
        public string RelativeUrl { get; set; } = string.Empty;
        public DateTime ExpiresAt { get; set; }
    }

    public class PublicDebtorPortalDto
    {
        public string MaskedDebtorName { get; set; } = string.Empty;
        public string BankName { get; set; } = string.Empty;
        public string MaskedAccountNumber { get; set; } = string.Empty;
        public string ProductName { get; set; } = string.Empty;
        public string Currency { get; set; } = "DOP";
        public decimal RemainingBalance { get; set; }
        public decimal SuggestedDiscountAmount { get; set; }
        public decimal SinglePaymentOfferAmount { get; set; }
        public int DaysPastDue { get; set; }
        public DateTime ExpiresAt { get; set; }
    }

    public class PublicPortalSubmitPaymentDto
    {
        public decimal Amount { get; set; }
        public PaymentMethod PaymentMethod { get; set; } = PaymentMethod.Transfer;
        public string ReferenceNumber { get; set; } = string.Empty;
        public string? EvidenceFileName { get; set; }
        public string? EvidenceContentType { get; set; }
        public string? EvidenceDataBase64 { get; set; }
        public string? Notes { get; set; }
    }
}
