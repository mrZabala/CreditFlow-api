using System;
using System.Collections.Generic;
using CreditFlow.Common.Enums;
namespace CreditFlow.BussinesLogic.Dtos.Payments
{
    public class PaymentResponseDto : CreatePaymentDto 
    { 
        public int Id { get; set; } 
        public int LoanId { get; set; }
        public string ReceiptNumber { get; set; }
        public DateTime PaymentDate { get; set; }
        public decimal TotalPaid { get; set; }
        public PaymentMethod PaymentMethod { get; set; }
        public string ReferenceNumber { get; set; }
        public string Notes { get; set; }
        public string IdempotencyKey { get; set; }
        public bool IsReversed { get; set; }
        public DateTime? ReversedDate { get; set; }
        public string ReversalReason { get; set; }
        public List<PaymentAllocationResponseDto> Allocations { get; set; } = new();
    }
}
