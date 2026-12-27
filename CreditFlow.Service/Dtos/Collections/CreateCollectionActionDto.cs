using System;
using CreditFlow.Common.Enums;
namespace CreditFlow.BussinesLogic.Dtos.Collections
{
    public class CreateCollectionActionDto
    {
        public int LoanId { get; set; }
        public DateTime ActionDate { get; set; }
        public CollectionChannel Channel { get; set; }
        public CollectionOutcome Outcome { get; set; }
        public string Notes { get; set; }
        public DateTime? PromiseDate { get; set; }
        public decimal? PromisedAmount { get; set; }
    }
}
