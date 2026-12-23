using CreditFlow.BussinesLogic.Dtos.Clients;
using CreditFlow.Domain.Entities;
using CreditFlow.Common.Models;
namespace CreditFlow.BussinesLogic.Services.Abstract
{
    public interface IClientService
    {
        Task<ClientResponseDto> CreateAsync(CreateClientDto request, CancellationToken cancellationToken = default);
        Task<ClientResponseDto> UpdateAsync(int id, UpdateClientDto request, CancellationToken cancellationToken = default);
        Task<IReadOnlyList<ClientResponseDto>> GetAllAsync(CancellationToken cancellationToken = default);
        Task<ClientResponseDto> GetByIdAsync(int id, CancellationToken cancellationToken = default);
        Task<Client?> GetByDocumentNumberAsync(string normalizedDocumentNumber, CancellationToken cancellationToken = default);
        Task<bool> ExistsByDocumentNumberAsync(string normalizedDocumentNumber, int? excludeId = null, CancellationToken cancellationToken = default);
        Task<bool> ExistsByEmailAsync(string normalizedEmail, int? excludeId = null, CancellationToken cancellationToken = default);
        Task<bool> HasActiveLoansAsync(int clientId, CancellationToken cancellationToken = default);
        Task<PagedResponseDto<ClientResponseDto>> GetPagedAsync(PagedRequestDto request, CancellationToken cancellationToken = default);
        Task DeleteAsync(int id, CancellationToken cancellationToken = default);
    }
}
