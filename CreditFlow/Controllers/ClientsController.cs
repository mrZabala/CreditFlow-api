using CreditFlow.BussinesLogic.Dtos.Clients;
using CreditFlow.BussinesLogic.Services.Abstract;
using CreditFlow.Common.Constants;
using CreditFlow.Common.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CreditFlow.Controllers
{
    [ApiController]
    [Route("api/clients")]
    [Authorize(Policy = SecurityPolicies.CanManageCredits)]
    public class ClientsController : ControllerBase
    {
        private readonly IClientService _clientService;
        public ClientsController(IClientService clientService) => _clientService = clientService;

        [HttpGet]
        public Task<IReadOnlyList<ClientResponseDto>> GetAll(CancellationToken cancellationToken)
            => _clientService.GetAllAsync(cancellationToken);

        [HttpGet("paged")]
        public Task<PagedResponseDto<ClientResponseDto>> GetPaged([FromQuery] PagedRequestDto request, CancellationToken cancellationToken)
            => _clientService.GetPagedAsync(request, cancellationToken);

        [HttpGet("{id:int}")]
        public Task<ClientResponseDto> GetById(int id, CancellationToken cancellationToken)
            => _clientService.GetByIdAsync(id, cancellationToken);

        [HttpGet("by-document/{documentNumber}")]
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
