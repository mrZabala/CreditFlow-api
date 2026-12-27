using CreditFlow.BussinesLogic.Dtos.LoanProducts;

namespace CreditFlow.BussinesLogic.Services.Abstract
{
    public interface ILoanProductService
    {
        Task<IEnumerable<LoanProductResponseDto>> GetAllAsync(bool onlyActive = true, CancellationToken cancellationToken = default);
        Task<LoanProductResponseDto> GetByIdAsync(int id, CancellationToken cancellationToken = default);
        Task<LoanProductResponseDto> CreateAsync(CreateLoanProductDto dto, string currentUser, CancellationToken cancellationToken = default);
        Task<LoanProductResponseDto> UpdateAsync(int id, UpdateLoanProductDto dto, string currentUser, CancellationToken cancellationToken = default);
        Task DeleteAsync(int id, string currentUser, CancellationToken cancellationToken = default);
    }
}
