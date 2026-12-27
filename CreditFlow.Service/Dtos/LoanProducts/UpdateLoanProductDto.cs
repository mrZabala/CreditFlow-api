namespace CreditFlow.BussinesLogic.Dtos.LoanProducts
{
    public class UpdateLoanProductDto : CreateLoanProductDto
    {
        public bool Active { get; set; } = true;
    }
}
