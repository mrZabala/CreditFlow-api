using System;
using CreditFlow.Common.Enums;
namespace CreditFlow.BussinesLogic.Dtos.Installments
{
    public class InstallmentResponseDto 
    { 
        public int Id { get; set; } 
        public int InstallmentNumber { get; set; } 
        public DateTime DueDate { get; set; } 
        public decimal PrincipalAmount { get; set; }
        public decimal InterestAmount { get; set; }
        public decimal LateFeeAmount { get; set; }
        public decimal TotalDue { get; set; } 
        public decimal AmountPaid { get; set; } 
        public InstallmentStatus Status { get; set; } 
        public DateTime? PaidDate { get; set; }
    }
}
