using CreditFlow.BussinesLogic.Dtos.Bpo;
using Microsoft.AspNetCore.Http;

namespace CreditFlow.BussinesLogic.Services.Abstract
{
    public interface IEnterpriseBpoService
    {
        Task<PowerDialerNextDto> GetNextPowerDialerCaseAsync(int? currentClientId = null, CancellationToken ct = default);
        Task<ComplianceCheckDto> CheckClientComplianceAsync(int clientId, CancellationToken ct = default);
        Task<BatchReconciliationResultDto> ReconcileBankFileAsync(IFormFile file, CancellationToken ct = default);
        Task<(byte[] Content, string FileName)> ExportBankReturnCsvAsync(int? bankId = null, int? batchId = null, CancellationToken ct = default);
        Task<IReadOnlyList<QaActionCandidateDto>> GetQaCandidatesAsync(int take = 40, CancellationToken ct = default);
        Task<IReadOnlyList<QaEvaluationDto>> GetQaEvaluationsAsync(int? agentUserId = null, CancellationToken ct = default);
        Task<QaEvaluationDto> CreateQaEvaluationAsync(CreateQaEvaluationRequestDto request, CancellationToken ct = default);
        Task<IReadOnlyList<CommissionRuleDto>> GetCommissionRulesAsync(CancellationToken ct = default);
        Task<CommissionRuleDto> CreateCommissionRuleAsync(UpsertCommissionRuleRequestDto request, CancellationToken ct = default);
        Task DeleteCommissionRuleAsync(int id, CancellationToken ct = default);
        Task<IReadOnlyList<AgentCommissionSummaryDto>> CalculateCommissionsAsync(DateTime? from = null, DateTime? to = null, CancellationToken ct = default);
        Task<bool> ProcessTelephonyWebhookAsync(TelephonyWebhookRequestDto request, CancellationToken ct = default);
        Task<PortalLinkResponseDto> GenerateDebtorPortalLinkAsync(int accountId, CancellationToken ct = default);
        Task<PublicDebtorPortalDto> GetPublicPortalAsync(string token, CancellationToken ct = default);
        Task<string> SubmitPublicPortalPaymentAsync(string token, PublicPortalSubmitPaymentDto request, CancellationToken ct = default);
    }
}
