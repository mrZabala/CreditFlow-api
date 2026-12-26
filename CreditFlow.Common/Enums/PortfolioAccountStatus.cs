namespace CreditFlow.Common.Enums
{
    public enum PortfolioAccountStatus
    {
        Pending = 1,
        Contacted = 2,
        PromiseToPay = 3,
        PaymentAgreement = 4,
        Paid = 5,
        Unreachable = 6,
        LegalEscalation = 7,
        Returned = 8,
        RefusedToPay = 9
    }
}
