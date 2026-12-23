using CreditFlow.BussinesLogic.Dtos.Reports;
namespace CreditFlow.BussinesLogic.Services.Abstract
{
    public interface IReportService
    {
        Task<PortfolioSummaryDto> GetPortfolioSummaryAsync(CancellationToken cancellationToken = default);
        Task<IReadOnlyList<AgingBucketDto>> GetAgingAsync(CancellationToken cancellationToken = default);
        Task<IReadOnlyList<CollectorPerformanceDto>> GetCollectorPerformanceAsync(CancellationToken cancellationToken = default);
    }
}
