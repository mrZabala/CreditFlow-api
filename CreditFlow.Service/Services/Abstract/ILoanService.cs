using CreditFlow.BussinesLogic.Dtos.Loans;
using CreditFlow.Common.Enums;
using CreditFlow.Common.Models;
namespace CreditFlow.BussinesLogic.Services.Abstract
{
    public interface ILoanService
    {
        Task<LoanDetailResponseDto> GetByIdAsync(int id, CancellationToken cancellationToken = default);
        Task<IReadOnlyList<LoanResponseDto>> GetAllAsync(CancellationToken cancellationToken = default);
        Task<IReadOnlyList<LoanResponseDto>> GetByClientIdAsync(int clientId, CancellationToken cancellationToken = default);
        Task<LoanDetailResponseDto> CreateAsync(CreateLoanDto request, string currentUser, CancellationToken cancellationToken = default);
        Task<LoanSimulationResponseDto> SimulateAsync(SimulateLoanDto request, CancellationToken cancellationToken = default);
        Task<PagedResponseDto<LoanResponseDto>> GetPagedAsync(PagedRequestDto request, LoanStatus? status = null, int? clientId = null, CancellationToken cancellationToken = default);
        Task<decimal> GetAnalystMaxApprovalAmountAsync(CancellationToken cancellationToken = default);
    }
}
