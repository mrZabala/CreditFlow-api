using CreditFlow.BussinesLogic.Dtos.Installments;

namespace CreditFlow.BussinesLogic.Dtos.Payments
{
    public class PaymentAllocationResponseDto
    {
        public int Id { get; set; }
        public int InstallmentId { get; set; }
        public decimal AppliedToLateFee { get; set; }
        public decimal AppliedToInterest { get; set; }
        public decimal AppliedToPrincipal { get; set; }
        public InstallmentResponseDto Installment { get; set; }
    }
}
