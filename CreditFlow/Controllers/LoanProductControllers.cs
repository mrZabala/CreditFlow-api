using CreditFlow.BussinesLogic.Dtos.LoanProducts;
using CreditFlow.BussinesLogic.Services.Abstract;
using CreditFlow.Common.Constants;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace CreditFlow.Controllers
{
    [ApiController]
    [Route("api/loan-products")]
    [Authorize]
    public class LoanProductsController : ControllerBase
    {
        private readonly ILoanProductService _loanProductService;

        public LoanProductsController(ILoanProductService loanProductService)
        {
            _loanProductService = loanProductService;
        }

        [HttpGet]
        public async Task<IActionResult> GetAll([FromQuery] bool onlyActive = true, CancellationToken cancellationToken = default)
        {
            var products = await _loanProductService.GetAllAsync(onlyActive, cancellationToken);
            return Ok(products);
        }

        [HttpGet("{id:int}")]
        public async Task<IActionResult> GetById(int id, CancellationToken cancellationToken = default)
        {
            var product = await _loanProductService.GetByIdAsync(id, cancellationToken);
            return Ok(product);
        }

        [HttpPost]
        [Authorize(Policy = SecurityPolicies.AdminOnly)]
        public async Task<IActionResult> Create([FromBody] CreateLoanProductDto dto, CancellationToken cancellationToken = default)
        {
            var created = await _loanProductService.CreateAsync(dto, GetCurrentUsername(), cancellationToken);
            return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
        }

        [HttpPut("{id:int}")]
        [Authorize(Policy = SecurityPolicies.AdminOnly)]
        public async Task<IActionResult> Update(int id, [FromBody] UpdateLoanProductDto dto, CancellationToken cancellationToken = default)
        {
            var updated = await _loanProductService.UpdateAsync(id, dto, GetCurrentUsername(), cancellationToken);
            return Ok(updated);
        }

        [HttpDelete("{id:int}")]
        [Authorize(Policy = SecurityPolicies.AdminOnly)]
        public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken = default)
        {
            await _loanProductService.DeleteAsync(id, GetCurrentUsername(), cancellationToken);
            return NoContent();
        }

        private string GetCurrentUsername()
        {
            return User.FindFirstValue(ClaimTypes.Name)
                ?? User.FindFirstValue(ClaimTypes.Email)
                ?? "SYSTEM";
        }
    }
}
