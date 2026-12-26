using CreditFlow.Common.Enums;

namespace CreditFlow.Domain.Entities
{
    public class PortfolioBatch : BaseEntity, ITenantEntity
    {
        public int TenantId { get; set; }
        public Tenant Tenant { get; set; } = null!;
        public int? BankId { get; set; }
        public Bank? Bank { get; set; }
        public string BatchCode { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public string SourceEntity { get; set; } = string.Empty;
        public string Currency { get; set; } = "DOP";
        public PortfolioCollectionType CollectionType { get; set; }
        public string FileName { get; set; } = string.Empty;
        public string FileType { get; set; } = string.Empty;
        public int TotalRecords { get; set; }
        public int ValidRecords { get; set; }
        public int InvalidRecords { get; set; }
        public int CreatedRecords { get; set; }
        public int UpdatedRecords { get; set; }
        public int SkippedDuplicates { get; set; }
        public string? ErrorLogsJson { get; set; }
        public decimal TotalDebtAmount { get; set; }
        public PortfolioBatchStatus Status { get; set; } = PortfolioBatchStatus.PendingAssignment;
        public string ImportedBy { get; set; } = string.Empty;
        public ICollection<PortfolioAccount> Accounts { get; set; } = new List<PortfolioAccount>();
    }
}
