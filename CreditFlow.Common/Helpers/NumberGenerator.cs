namespace CreditFlow.Common.Helpers
{
    public static class NumberGenerator
    {
        public static string FormatLoanNumber(int sequence) => $"PREST-{sequence:D6}";
        public static string FormatPaymentNumber(int sequence) => $"PAG-{sequence:D6}";
        public static string FormatReceiptNumber(int sequence) => $"REC-{sequence:D6}";
    }
}
