using CreditFlow.BussinesLogic.Dtos.Bpo;
using CreditFlow.BussinesLogic.Dtos.Reports;
using CreditFlow.BussinesLogic.Services.Abstract;
using CreditFlow.Common.Constants;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CreditFlow.Controllers
{
    [ApiController]
    [Route("api/reports")]
    [Authorize]
    public class ReportsController : ControllerBase
    {
        private readonly IReportService _reportService;
        private readonly IBpoCrmService _bpoService;

        public ReportsController(IReportService reportService, IBpoCrmService bpoService)
        {
            _reportService = reportService;
            _bpoService = bpoService;
        }

        [HttpGet("bpo-kpis")]
        [Authorize(Policy = SecurityPolicies.CanViewReports)]
        public Task<BpoKpiReportDto> BpoKpis([FromQuery] DateTime? from = null, [FromQuery] DateTime? to = null, CancellationToken cancellationToken = default)
            => _bpoService.GetBpoKpiReportAsync(from, to, cancellationToken);

        [HttpGet("portfolio-summary")]
        [Authorize(Policy = SecurityPolicies.CanManageCredits)]
        public Task<PortfolioSummaryDto> PortfolioSummary(CancellationToken cancellationToken)
            => _reportService.GetPortfolioSummaryAsync(cancellationToken);

        [HttpGet("aging")]
        [Authorize(Policy = SecurityPolicies.CanManageCredits)]
        public Task<IReadOnlyList<AgingBucketDto>> Aging(CancellationToken cancellationToken)
            => _reportService.GetAgingAsync(cancellationToken);

        [HttpGet("collector-performance")]
        [Authorize(Policy = SecurityPolicies.CanViewReports)]
        public Task<IReadOnlyList<CollectorPerformanceDto>> CollectorPerformance(CancellationToken cancellationToken)
            => _reportService.GetCollectorPerformanceAsync(cancellationToken);
    }
}
