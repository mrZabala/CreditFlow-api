namespace CreditFlow.Common.Constants
{
    public static class ErrorCodes
    {

        public const string InvalidCredentials = "AUTH_001";
        public const string UserInactiveOrBlocked = "AUTH_002";
        public const string EmailOrUsernameAlreadyRegistered = "AUTH_003";
        public const string RoleNotFound = "AUTH_004";

        public const string ClientNotFound = "CLIENT_001";
        public const string ClientDocumentAlreadyExists = "CLIENT_002";
        public const string ClientBlocked = "CLIENT_003";
        public const string InsufficientCreditLimit = "CLIENT_004";

        public const string LoanProductNotFound = "PROD_001";
        public const string InvalidLoanTerm = "PROD_002";
        public const string LoanNotFound = "LOAN_001";
        public const string LoanInvalidStatusTransition = "LOAN_002";
        public const string LoanAlreadyPaid = "LOAN_003";

        public const string InvalidPaymentAmount = "PAY_001";
        public const string PaymentExceedsBalance = "PAY_002";
    }
}
