using CreditFlow.BussinesLogic.Dtos.Collections;
namespace CreditFlow.BussinesLogic.Services.Abstract
{
    public interface ICollectionService
    {
        Task<CollectionActionResponseDto> GetByIdAsync(int id, CancellationToken cancellationToken = default);
        Task<IReadOnlyList<CollectionActionResponseDto>> GetByLoanAsync(int loanId, CancellationToken cancellationToken = default);
        Task<CollectionActionResponseDto> CreateAsync(CreateCollectionActionDto request, string currentUser, CancellationToken cancellationToken = default);
        Task<IReadOnlyList<CollectionActionResponseDto>> GetByLoanIdAsync(int loanId, CancellationToken cancellationToken = default);
        Task<IReadOnlyList<CollectionActionResponseDto>> GetOverduePromisesAsync(CancellationToken cancellationToken = default);
    }
}
