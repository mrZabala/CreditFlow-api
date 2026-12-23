using System.Collections.Generic;
using CreditFlow.BussinesLogic.Dtos.Installments;

namespace CreditFlow.BussinesLogic.Dtos.Loans
{
    public class LoanDetailResponseDto : LoanResponseDto
    {
        public string ClientName { get; set; }
        public string LoanProductName { get; set; }
        public decimal InterestRate { get; set; }
        public decimal LateFeeRate { get; set; }
        public int TermMonths { get; set; }
        public DateTime FirstPaymentDate { get; set; }
    }
}
