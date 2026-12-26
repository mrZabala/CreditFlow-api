using CreditFlow.BussinesLogic.Dtos.Bpo;
using CreditFlow.Common.Enums;
using CreditFlow.Common.Models;

namespace CreditFlow.BussinesLogic.Services.Abstract
{
    public interface IBpoCrmService
    {
        // Banks
        Task<IReadOnlyList<BankDto>> GetBanksAsync(CancellationToken ct = default);
        Task<BankDto> CreateBankAsync(UpsertBankRequestDto request, CancellationToken ct = default);
        Task<BankDto> UpdateBankAsync(int id, UpsertBankRequestDto request, CancellationToken ct = default);
        Task DeleteBankAsync(int id, CancellationToken ct = default);

        // Card Catalog
        Task<IReadOnlyList<CardCatalogDto>> GetCardCatalogAsync(int? bankId = null, CancellationToken ct = default);
        Task<CardCatalogDto> CreateCardCatalogAsync(UpsertCardCatalogRequestDto request, CancellationToken ct = default);
        Task<CardCatalogDto> UpdateCardCatalogAsync(int id, UpsertCardCatalogRequestDto request, CancellationToken ct = default);
        Task DeleteCardCatalogAsync(int id, CancellationToken ct = default);

        // Dispositions Tree
        Task<IReadOnlyList<DispositionCategoryDto>> GetDispositionTreeAsync(DispositionScope? scope = null, CancellationToken ct = default);
        Task<DispositionCategoryDto> CreateDispositionCategoryAsync(UpsertDispositionCategoryRequestDto request, CancellationToken ct = default);
        Task<DispositionDto> CreateDispositionAsync(UpsertDispositionRequestDto request, CancellationToken ct = default);
        Task DeleteDispositionAsync(int id, CancellationToken ct = default);

        // Contact Templates
        Task<IReadOnlyList<ContactTemplateDto>> GetContactTemplatesAsync(ContactTemplateChannel? channel = null, CancellationToken ct = default);
        Task<ContactTemplateDto> CreateContactTemplateAsync(UpsertContactTemplateRequestDto request, CancellationToken ct = default);
        Task<ContactTemplateDto> UpdateContactTemplateAsync(int id, UpsertContactTemplateRequestDto request, CancellationToken ct = default);
        Task DeleteContactTemplateAsync(int id, CancellationToken ct = default);

        // Client 360° (with strict Agent isolation), Phones & Interactions DataGrid
        Task<PagedResponseDto<Client360ListItemDto>> GetClients360PagedAsync(int pageNumber, int pageSize, string? search, bool? onlyPreapproved, CancellationToken ct = default);
        Task<Client360Dto> GetClient360Async(int clientId, CancellationToken ct = default);
        Task<IReadOnlyList<ClientPhoneDto>> GetClientPhonesAsync(int clientId, CancellationToken ct = default);
        Task<ClientPhoneDto> AddClientPhoneAsync(int clientId, AddClientPhoneRequestDto request, CancellationToken ct = default);
        Task<ClientPhoneDto> UpdateClientPhoneStatusAsync(int clientId, int phoneId, UpdateClientPhoneStatusRequestDto request, CancellationToken ct = default);
        Task<PagedResponseDto<ClientInteractionGridItemDto>> GetClientInteractionsAsync(
            int clientId, int pageNumber, int pageSize, CollectionChannel? channel, int? dispositionId, string? search, string? sortBy, bool sortDesc, CancellationToken ct = default);
        Task<CardLeadDto> CreateCrossSellLeadAsync(int clientId, int? cardCatalogId, int? assignedAgentId, string? notes, CancellationToken ct = default);

        // Card Sales Pipeline
        Task<IReadOnlyList<CardLeadDto>> GetCardLeadsAsync(CardLeadStage? stage = null, int? bankId = null, int? assignedAgentId = null, string? search = null, CancellationToken ct = default);
        Task<CardLeadDto> CreateCardLeadAsync(CreateCardLeadRequestDto request, CancellationToken ct = default);
        Task<CardLeadDto> MoveCardLeadStageAsync(int leadId, MoveCardLeadStageRequestDto request, CancellationToken ct = default);
        Task<CardLeadDto> AssignCardLeadAsync(int leadId, int agentId, CancellationToken ct = default);
        Task<int> BulkAssignCardLeadsAsync(BulkAssignCardLeadsRequestDto request, CancellationToken ct = default);
        Task<CardLeadDto> ValidateCardLeadAsync(int leadId, CancellationToken ct = default);

        // Mi Día / Work Queue
        Task<MyDayQueueDto> GetMyDayQueueAsync(CancellationToken ct = default);

        // WFM Live Status
        Task<LiveAgentStatusItemDto> UpdateMyLiveStatusAsync(AgentLiveStatus status, CancellationToken ct = default);
        Task<IReadOnlyList<LiveAgentStatusItemDto>> GetLiveTeamStatusBoardAsync(CancellationToken ct = default);

        // BPO KPIs Report
        Task<BpoKpiReportDto> GetBpoKpiReportAsync(DateTime? from = null, DateTime? to = null, CancellationToken ct = default);
    }
}
