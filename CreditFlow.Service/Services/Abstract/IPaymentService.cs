using CreditFlow.BussinesLogic.Dtos.Payments;
using CreditFlow.Common.Models;
namespace CreditFlow.BussinesLogic.Services.Abstract
{
    public interface IPaymentService
    {
        Task<PaymentResponseDto> RegisterPaymentAsync(CreatePaymentDto request, string currentUser, CancellationToken cancellationToken = default);
        Task<PaymentResponseDto> GetByIdAsync(int id, CancellationToken cancellationToken = default);
        Task<IReadOnlyList<PaymentResponseDto>> GetByLoanIdAsync(int loanId, CancellationToken cancellationToken = default);
        Task<PaymentResponseDto> ReverseAsync(int id, string reason, string currentUser, CancellationToken cancellationToken = default);
        Task<PagedResponseDto<PaymentResponseDto>> GetPagedAsync(PagedRequestDto request, CancellationToken cancellationToken = default);
    }
}
