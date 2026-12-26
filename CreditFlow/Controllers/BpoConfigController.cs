using CreditFlow.BussinesLogic.Dtos.Bpo;
using CreditFlow.BussinesLogic.Services.Abstract;
using CreditFlow.Common.Constants;
using CreditFlow.Common.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CreditFlow.Controllers
{
    [ApiController]
    [Authorize]
    public class BpoConfigController : ControllerBase
    {
        private readonly IBpoCrmService _bpo;
        public BpoConfigController(IBpoCrmService bpo) => _bpo = bpo;

        // Banks
        [HttpGet("api/banks")]
        public Task<IReadOnlyList<BankDto>> GetBanks(CancellationToken ct) => _bpo.GetBanksAsync(ct);

        [HttpPost("api/banks"), Authorize(Policy = SecurityPolicies.AdminOnly)]
        public Task<BankDto> CreateBank(UpsertBankRequestDto request, CancellationToken ct) => _bpo.CreateBankAsync(request, ct);

        [HttpPut("api/banks/{id:int}"), Authorize(Policy = SecurityPolicies.AdminOnly)]
        public Task<BankDto> UpdateBank(int id, UpsertBankRequestDto request, CancellationToken ct) => _bpo.UpdateBankAsync(id, request, ct);

        [HttpDelete("api/banks/{id:int}"), Authorize(Policy = SecurityPolicies.AdminOnly)]
        public async Task<IActionResult> DeleteBank(int id, CancellationToken ct) { await _bpo.DeleteBankAsync(id, ct); return NoContent(); }

        // Card Catalog
        [HttpGet("api/card-catalog")]
        public Task<IReadOnlyList<CardCatalogDto>> GetCardCatalog([FromQuery] int? bankId = null, CancellationToken ct = default) => _bpo.GetCardCatalogAsync(bankId, ct);

        [HttpPost("api/card-catalog"), Authorize(Policy = SecurityPolicies.AdminOnly)]
        public Task<CardCatalogDto> CreateCardCatalog(UpsertCardCatalogRequestDto request, CancellationToken ct) => _bpo.CreateCardCatalogAsync(request, ct);

        [HttpPut("api/card-catalog/{id:int}"), Authorize(Policy = SecurityPolicies.AdminOnly)]
        public Task<CardCatalogDto> UpdateCardCatalog(int id, UpsertCardCatalogRequestDto request, CancellationToken ct) => _bpo.UpdateCardCatalogAsync(id, request, ct);

        [HttpDelete("api/card-catalog/{id:int}"), Authorize(Policy = SecurityPolicies.AdminOnly)]
        public async Task<IActionResult> DeleteCardCatalog(int id, CancellationToken ct) { await _bpo.DeleteCardCatalogAsync(id, ct); return NoContent(); }

        // Dispositions Tree
        [HttpGet("api/dispositions")]
        public Task<IReadOnlyList<DispositionCategoryDto>> GetDispositions([FromQuery] DispositionScope? scope = null, CancellationToken ct = default) => _bpo.GetDispositionTreeAsync(scope, ct);

        [HttpPost("api/dispositions/categories"), Authorize(Policy = SecurityPolicies.AdminOnly)]
        public Task<DispositionCategoryDto> CreateDispositionCategory(UpsertDispositionCategoryRequestDto request, CancellationToken ct) => _bpo.CreateDispositionCategoryAsync(request, ct);

        [HttpPost("api/dispositions"), Authorize(Policy = SecurityPolicies.AdminOnly)]
        public Task<DispositionDto> CreateDisposition(UpsertDispositionRequestDto request, CancellationToken ct) => _bpo.CreateDispositionAsync(request, ct);

        [HttpDelete("api/dispositions/{id:int}"), Authorize(Policy = SecurityPolicies.AdminOnly)]
        public async Task<IActionResult> DeleteDisposition(int id, CancellationToken ct) { await _bpo.DeleteDispositionAsync(id, ct); return NoContent(); }

        // Contact Templates
        [HttpGet("api/contact-templates")]
        public Task<IReadOnlyList<ContactTemplateDto>> GetContactTemplates([FromQuery] ContactTemplateChannel? channel = null, CancellationToken ct = default) => _bpo.GetContactTemplatesAsync(channel, ct);

        [HttpPost("api/contact-templates"), Authorize(Policy = SecurityPolicies.CanApproveOperations)]
        public Task<ContactTemplateDto> CreateContactTemplate(UpsertContactTemplateRequestDto request, CancellationToken ct) => _bpo.CreateContactTemplateAsync(request, ct);

        [HttpPut("api/contact-templates/{id:int}"), Authorize(Policy = SecurityPolicies.CanApproveOperations)]
        public Task<ContactTemplateDto> UpdateContactTemplate(int id, UpsertContactTemplateRequestDto request, CancellationToken ct) => _bpo.UpdateContactTemplateAsync(id, request, ct);

        [HttpDelete("api/contact-templates/{id:int}"), Authorize(Policy = SecurityPolicies.AdminOnly)]
        public async Task<IActionResult> DeleteContactTemplate(int id, CancellationToken ct) { await _bpo.DeleteContactTemplateAsync(id, ct); return NoContent(); }
    }
}
