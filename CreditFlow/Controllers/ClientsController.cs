using CreditFlow.BussinesLogic.Dtos.Bpo;
using CreditFlow.BussinesLogic.Dtos.Clients;
using CreditFlow.BussinesLogic.Services.Abstract;
using CreditFlow.Common.Constants;
using CreditFlow.Common.Enums;
using CreditFlow.Common.Models;
using CreditFlow.DataAccess;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace CreditFlow.Controllers
{
    [ApiController]
    [Route("api/clients")]
    [Authorize]
    public class ClientsController : ControllerBase
    {
        private readonly IClientService _clientService;
        private readonly IBpoCrmService _bpoService;
        private readonly CreditFlowDbContext _context;
        public ClientsController(IClientService clientService, IBpoCrmService bpoService, CreditFlowDbContext context)
        {
            _clientService = clientService;
            _bpoService = bpoService;
            _context = context;
        }

        [HttpGet, Authorize(Policy = SecurityPolicies.CanManageCredits)]
        public Task<IReadOnlyList<ClientResponseDto>> GetAll(CancellationToken cancellationToken)
            => _clientService.GetAllAsync(cancellationToken);

        [HttpGet("paged"), Authorize(Policy = SecurityPolicies.CanManageCredits)]
        public Task<PagedResponseDto<ClientResponseDto>> GetPaged([FromQuery] PagedRequestDto request, CancellationToken cancellationToken)
            => _clientService.GetPagedAsync(request, cancellationToken);

        [HttpGet("360"), Authorize(Policy = SecurityPolicies.CanWorkAssignedPortfolio)]
        public Task<PagedResponseDto<Client360ListItemDto>> Get360Paged(
            [FromQuery] int pageNumber = 1,
            [FromQuery] int pageSize = 20,
            [FromQuery] string? search = null,
            [FromQuery] bool? onlyPreapproved = null,
            CancellationToken cancellationToken = default)
            => _bpoService.GetClients360PagedAsync(pageNumber, pageSize, search, onlyPreapproved, cancellationToken);

        [HttpGet("{id:int}/360"), Authorize(Policy = SecurityPolicies.CanWorkAssignedPortfolio)]
        public Task<Client360Dto> Get360(int id, CancellationToken cancellationToken)
            => _bpoService.GetClient360Async(id, cancellationToken);

        [HttpGet("{id:int}/unified"), Authorize(Policy = SecurityPolicies.CanWorkAssignedPortfolio)]
        public async Task<IActionResult> GetUnifiedByDocument(int id, CancellationToken cancellationToken)
        {
            var tenantClaim = User.FindFirst("tenant_id")?.Value ?? User.FindFirst("TenantId")?.Value;
            if (!int.TryParse(tenantClaim, out var tenantId) || tenantId <= 0)
                return Forbid();

            var userClaim = User.FindFirst("UserId")?.Value ?? User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            int.TryParse(userClaim, out var currentUserId);

            var client = await _context.Clients.AsNoTracking()
                .FirstOrDefaultAsync(c => c.Id == id && c.TenantId == tenantId && !c.IsDeleted, cancellationToken);
            if (client == null)
                return NotFound(new { message = "Cliente no encontrado." });

            var normalizedDoc = client.DocumentNumber.Trim();
            var accounts = await _context.PortfolioAccounts.AsNoTracking()
                .Include(a => a.PortfolioBatch)
                .Include(a => a.AssignedCollector)
                .Where(a => a.TenantId == tenantId && !a.IsDeleted && a.DocumentNumber == normalizedDoc)
                .OrderByDescending(a => a.DaysPastDue)
                .ThenByDescending(a => a.TotalDebt)
                .Select(a => new
                {
                    a.Id,
                    a.ClientId,
                    a.ExternalAccountNumber,
                    PortfolioName = a.PortfolioBatch.Name,
                    SourceEntity = a.PortfolioBatch.SourceEntity,
                    Currency = a.PortfolioBatch.Currency,
                    a.ProductName,
                    a.TotalDebt,
                    a.PaidAmount,
                    RemainingBalance = a.TotalDebt > a.PaidAmount ? a.TotalDebt - a.PaidAmount : 0m,
                    a.DaysPastDue,
                    a.Status,
                    AssignedCollectorName = a.AssignedCollector != null ? a.AssignedCollector.FullName : null
                })
                .ToListAsync(cancellationToken);

            var accountIds = accounts.Select(a => a.Id).ToArray();
            var startOfDayUtc = DateTime.UtcNow.Date;
            var contactedTodayByOthers = accountIds.Length == 0
                ? []
                : await _context.PortfolioAccountActions.AsNoTracking()
                    .Include(x => x.CreatedByUser)
                    .Include(x => x.PortfolioAccount)
                    .Where(x => x.TenantId == tenantId
                        && !x.IsDeleted
                        && accountIds.Contains(x.PortfolioAccountId)
                        && x.ActionDate >= startOfDayUtc
                        && x.CreatedByUserId != currentUserId)
                    .OrderByDescending(x => x.ActionDate)
                    .Take(10)
                    .Select(x => new
                    {
                        AgentName = x.CreatedByUser != null ? x.CreatedByUser.FullName : "Otro agente",
                        x.Channel,
                        x.ActionDate,
                        AccountNumber = x.PortfolioAccount.ExternalAccountNumber
                    })
                    .ToListAsync(cancellationToken);

            return Ok(new
            {
                documentNumber = normalizedDoc,
                totalAccounts = accounts.Count,
                totalDebt = accounts.Sum(a => a.TotalDebt),
                totalPaid = accounts.Sum(a => a.PaidAmount),
                totalRemainingBalance = accounts.Sum(a => a.RemainingBalance),
                accounts,
                contactedTodayByOthers
            });
        }

        [HttpGet("{id:int}/phones"), Authorize(Policy = SecurityPolicies.CanWorkAssignedPortfolio)]
        public Task<IReadOnlyList<ClientPhoneDto>> GetPhones(int id, CancellationToken cancellationToken)
            => _bpoService.GetClientPhonesAsync(id, cancellationToken);

        [HttpPost("{id:int}/phones"), Authorize(Policy = SecurityPolicies.CanWorkAssignedPortfolio)]
        public Task<ClientPhoneDto> AddPhone(int id, AddClientPhoneRequestDto request, CancellationToken cancellationToken)
            => _bpoService.AddClientPhoneAsync(id, request, cancellationToken);

        [HttpPatch("{id:int}/phones/{phoneId:int}/status"), Authorize(Policy = SecurityPolicies.CanWorkAssignedPortfolio)]
        public Task<ClientPhoneDto> UpdatePhoneStatus(int id, int phoneId, UpdateClientPhoneStatusRequestDto request, CancellationToken cancellationToken)
            => _bpoService.UpdateClientPhoneStatusAsync(id, phoneId, request, cancellationToken);

        [HttpGet("{id:int}/interactions"), Authorize(Policy = SecurityPolicies.CanWorkAssignedPortfolio)]
        public Task<PagedResponseDto<ClientInteractionGridItemDto>> GetInteractions(
            int id,
            [FromQuery] int pageNumber = 1,
            [FromQuery] int pageSize = 20,
            [FromQuery] CollectionChannel? channel = null,
            [FromQuery] int? dispositionId = null,
            [FromQuery] string? search = null,
            [FromQuery] string? sortBy = "date",
            [FromQuery] bool sortDesc = true,
            CancellationToken cancellationToken = default)
            => _bpoService.GetClientInteractionsAsync(id, pageNumber, pageSize, channel, dispositionId, search, sortBy, sortDesc, cancellationToken);

        [HttpPost("{id:int}/cross-sell"), Authorize(Policy = SecurityPolicies.CanManageCardSales)]
        public Task<CardLeadDto> CreateCrossSell(int id, [FromQuery] int? cardCatalogId = null, [FromQuery] int? assignedAgentId = null, [FromQuery] string? notes = null, CancellationToken cancellationToken = default)
            => _bpoService.CreateCrossSellLeadAsync(id, cardCatalogId, assignedAgentId, notes, cancellationToken);

        [HttpGet("{id:int}"), Authorize(Policy = SecurityPolicies.CanManageCredits)]
        public Task<ClientResponseDto> GetById(int id, CancellationToken cancellationToken)
            => _clientService.GetByIdAsync(id, cancellationToken);

        [HttpGet("by-document/{documentNumber}"), Authorize(Policy = SecurityPolicies.CanManageCredits)]
        public async Task<ClientResponseDto> GetByDocument(string documentNumber, CancellationToken cancellationToken)
        {
            var client = await _clientService.GetByDocumentNumberAsync(documentNumber, cancellationToken);
            if (client == null) throw new CreditFlow.Common.Exceptions.BusinessException("CLIENT_002", "No se encontró el cliente.", System.Net.HttpStatusCode.NotFound);
            return new ClientResponseDto
            {
                Id = client.Id,
                DocumentNumber = client.DocumentNumber,
                FullName = client.FullName,
                Phone = client.Phone,
                Email = client.Email,
                Address = client.Address,
                MonthlyIncome = client.MonthlyIncome,
                CreditLimit = client.CreditLimit,
                RiskLevel = client.RiskLevel,
                Active = client.Active
            };
        }

        [HttpPost]
        [Authorize(Policy = SecurityPolicies.CanManageCredits)]
        public Task<ClientResponseDto> Create(CreateClientDto request, CancellationToken cancellationToken)
            => _clientService.CreateAsync(request, cancellationToken);

        [HttpPut("{id:int}")]
        [Authorize(Policy = SecurityPolicies.CanManageCredits)]
        public Task<ClientResponseDto> Update(int id, UpdateClientDto request, CancellationToken cancellationToken)
            => _clientService.UpdateAsync(id, request, cancellationToken);

        [HttpDelete("{id:int}")]
        [Authorize(Policy = SecurityPolicies.AdminOnly)]
        public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
        {
            await _clientService.DeleteAsync(id, cancellationToken);
            return NoContent();
        }
    }
}
