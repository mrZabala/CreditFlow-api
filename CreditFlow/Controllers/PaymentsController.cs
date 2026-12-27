using CreditFlow.BussinesLogic.Dtos.Payments;
using CreditFlow.BussinesLogic.Services.Abstract;
using CreditFlow.Common.Constants;
using CreditFlow.Common.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace CreditFlow.Controllers
{
    [ApiController]
    [Route("api/payments")]
    [Authorize(Policy = SecurityPolicies.CanRegisterPayments)]
    public class PaymentsController : ControllerBase
    {
        private readonly IPaymentService _paymentService;

        public PaymentsController(IPaymentService paymentService) => _paymentService = paymentService;

        [HttpGet("{id:int}")]
        public Task<PaymentResponseDto> GetById(int id, CancellationToken cancellationToken)
            => _paymentService.GetByIdAsync(id, cancellationToken);

        [HttpGet("loan/{loanId:int}")]
        public Task<IReadOnlyList<PaymentResponseDto>> GetByLoan(int loanId, CancellationToken cancellationToken)
            => _paymentService.GetByLoanIdAsync(loanId, cancellationToken);

        [HttpGet("paged")]
        public Task<PagedResponseDto<PaymentResponseDto>> GetPaged([FromQuery] PagedRequestDto request, CancellationToken cancellationToken)
            => _paymentService.GetPagedAsync(request, cancellationToken);

        [HttpPost]
        [Authorize(Policy = SecurityPolicies.CanRegisterPayments)]
        public Task<PaymentResponseDto> Create(CreatePaymentDto request, CancellationToken cancellationToken)
            => _paymentService.RegisterPaymentAsync(request, CurrentUser(), cancellationToken);

        [HttpPost("{id:int}/reverse")]
        [Authorize(Policy = SecurityPolicies.AdminOnly)]
        public Task<PaymentResponseDto> Reverse(int id, [FromQuery] string reason, CancellationToken cancellationToken)
            => _paymentService.ReverseAsync(id, reason, CurrentUser(), cancellationToken);

        private string CurrentUser() => User.FindFirstValue(ClaimTypes.Name) ?? User.Identity?.Name ?? "SYSTEM";
    }
}
