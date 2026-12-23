using System;
namespace CreditFlow.BussinesLogic.Dtos.Loans
{
    public class SimulateLoanDto
    {
        public int LoanProductId { get; set; }
        public decimal PrincipalAmount { get; set; }
        public int TermMonths { get; set; }
        public decimal? CustomInterestRate { get; set; }
        public DateTime StartDate { get; set; }
    }
}
