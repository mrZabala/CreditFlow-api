using System;
using System.Collections.Generic;
namespace CreditFlow.BussinesLogic.Dtos.Loans
{
    public class LoanSimulationResponseDto
    {
        public decimal MonthlyPayment { get; set; }
        public decimal TotalInterest { get; set; }
        public decimal TotalToPay { get; set; }
        public List<LoanSimulationInstallmentDto> Installments { get; set; } = new();
    }

    public class LoanSimulationInstallmentDto
    {
        public int InstallmentNumber { get; set; }
        public DateTime DueDate { get; set; }
        public decimal PrincipalAmount { get; set; }
        public decimal InterestAmount { get; set; }
        public decimal TotalDue { get; set; }
    }
}
