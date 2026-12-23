namespace CreditFlow.Domain.Entities
{
    public class PaymentAllocation : BaseEntity, ITenantEntity
    {
        public int TenantId { get; set; }
        public Tenant Tenant { get; set; } = null!;
        public int PaymentId { get; set; }
        public Payment Payment { get; set; } = null!;
        public int InstallmentId { get; set; }
        public Installment Installment { get; set; } = null!;
        public decimal AppliedToLateFee { get; set; }
        public decimal AppliedToInterest { get; set; }
        public decimal AppliedToPrincipal { get; set; }
    }
}
