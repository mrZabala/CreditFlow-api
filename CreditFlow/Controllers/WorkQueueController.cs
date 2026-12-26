using CreditFlow.BussinesLogic.Dtos.Bpo;
using CreditFlow.BussinesLogic.Services.Abstract;
using CreditFlow.Common.Constants;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CreditFlow.Controllers
{
    [ApiController]
    [Route("api/work-queue")]
    [Authorize(Policy = SecurityPolicies.CanWorkAssignedPortfolio)]
    public class WorkQueueController : ControllerBase
    {
        private readonly IBpoCrmService _bpo;
        public WorkQueueController(IBpoCrmService bpo) => _bpo = bpo;

        [HttpGet("my-day")]
        public Task<MyDayQueueDto> MyDay(CancellationToken ct)
            => _bpo.GetMyDayQueueAsync(ct);
    }
}
