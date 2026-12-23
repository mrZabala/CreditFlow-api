using System;
namespace CreditFlow.BussinesLogic.Dtos.Loans
{
    public class CreateLoanDto 
    { 
        public int ClientId { get; set; } 
        public int LoanProductId { get; set; } 
        public decimal PrincipalAmount { get; set; } 
        public int TermMonths { get; set; } 
        public decimal? InterestRate { get; set; }
        public DateTime StartDate { get; set; }
        public DateTime FirstPaymentDate { get; set; } 
    }
}
