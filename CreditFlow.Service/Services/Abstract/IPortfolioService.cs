using CreditFlow.BussinesLogic.Dtos.Portfolios;
using CreditFlow.Common.Models;
using Microsoft.AspNetCore.Http;

namespace CreditFlow.BussinesLogic.Services.Abstract
{
    public interface IPortfolioService
    {
        Task<PortfolioPreviewResponseDto> PreviewAsync(IFormFile file, CancellationToken cancellationToken = default);
        Task<PortfolioBatchDto> ImportAsync(IFormFile file, string name, string sourceEntity, string currency, CreditFlow.Common.Enums.PortfolioCollectionType collectionType, string? columnMappingJson, int? bankId = null, CancellationToken cancellationToken = default);
        Task<PagedResponseDto<PortfolioBatchDto>> GetPagedAsync(int pageNumber, int pageSize, string? search, CancellationToken cancellationToken = default);
        Task<PortfolioBatchDto> GetAsync(int id, CancellationToken cancellationToken = default);
        Task<AssignPortfolioResponseDto> AssignAsync(int id, AssignPortfolioRequestDto request, CancellationToken cancellationToken = default);
        Task<PagedResponseDto<PortfolioAccountDto>> GetAccountsAsync(int id, int pageNumber, int pageSize, string? search, CancellationToken cancellationToken = default);
        Task<PagedResponseDto<PortfolioAccountDto>> GetMyAssignmentsAsync(int pageNumber, int pageSize, string? search, CreditFlow.Common.Enums.PortfolioAccountStatus? status = null, string? quickFilter = null, CancellationToken cancellationToken = default);
        Task<MyPortfolioSummaryDto> GetMySummaryAsync(CancellationToken cancellationToken = default);
        Task<MyPortfolioQueueDto> GetMyQueueAsync(int pageNumber, int pageSize, string? search, CreditFlow.Common.Enums.PortfolioAccountStatus? status = null, string? quickFilter = null, CancellationToken cancellationToken = default);
        Task<PortfolioAccountActionDto> AddActionAsync(int accountId, LogAccountActionRequestDto request, CancellationToken cancellationToken = default);
        Task<IReadOnlyList<PortfolioAccountActionDto>> GetActionsAsync(int accountId, CancellationToken cancellationToken = default);
        Task<PortfolioAccountDto> ReassignAccountAsync(int accountId, int collectorId, CancellationToken cancellationToken = default);
        Task<int> BulkReassignAccountsAsync(BulkReassignAccountsRequestDto request, CancellationToken cancellationToken = default);
        Task<PortfolioPaymentPlanDto?> GetPaymentPlanAsync(int accountId, CancellationToken cancellationToken = default);
        Task<PortfolioPaymentPlanDto> CreatePaymentPlanAsync(int accountId, CreatePaymentPlanRequestDto request, CancellationToken cancellationToken = default);
        Task<IReadOnlyList<PortfolioAccountPaymentDto>> GetAccountPaymentsAsync(int accountId, CancellationToken cancellationToken = default);
        Task<PortfolioAccountPaymentDto> RegisterAccountPaymentAsync(int accountId, RegisterAccountPaymentRequestDto request, CancellationToken cancellationToken = default);
        Task<IReadOnlyList<PortfolioAccountPaymentDto>> GetReportedPaymentsAsync(CreditFlow.Common.Enums.PaymentReconciliationStatus? status = null, CancellationToken cancellationToken = default);
        Task<PortfolioAccountPaymentDto> ReconcilePaymentAsync(int paymentId, CancellationToken cancellationToken = default);
        Task<PortfolioAccountPaymentDto> RejectReportedPaymentAsync(int paymentId, string reason, CancellationToken cancellationToken = default);
        Task<PortfolioAccountPaymentDto> ReverseAccountPaymentAsync(int paymentId, string reason, CancellationToken cancellationToken = default);
        Task<IReadOnlyList<PortfolioAccountDto>> GetEscalationsAsync(CancellationToken cancellationToken = default);
        Task<PortfolioAccountDto> TransitionLifecycleStatusAsync(int accountId, TransitionCaseStatusRequestDto request, CancellationToken cancellationToken = default);
        Task<PortfolioAccountDto> ReopenCaseAsync(int accountId, ReopenCaseRequestDto request, CancellationToken cancellationToken = default);
        Task<IReadOnlyList<PortfolioPaymentPlanDto>> GetPendingApprovalsAsync(CancellationToken cancellationToken = default);
        Task<PortfolioPaymentPlanDto> ApprovePaymentPlanAsync(int planId, CancellationToken cancellationToken = default);
        Task<PortfolioPaymentPlanDto> RejectPaymentPlanAsync(int planId, string reason, CancellationToken cancellationToken = default);
        Task<IReadOnlyList<PortfolioAuditLogDto>> GetAuditLogsAsync(int take = 50, CancellationToken cancellationToken = default);
        Task<IReadOnlyList<StaleCaseAlertDto>> GetStaleCasesAsync(CancellationToken cancellationToken = default);
        Task ArchiveAsync(int id, CancellationToken cancellationToken = default);
        Task<IReadOnlyList<PortfolioMappingTemplateDto>> GetTemplatesAsync(CancellationToken cancellationToken = default);
        Task DeleteTemplateAsync(int id, CancellationToken cancellationToken = default);
    }
}
