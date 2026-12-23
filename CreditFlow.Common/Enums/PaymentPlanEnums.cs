namespace CreditFlow.Common.Enums
{
    public enum CaseLifecycleStatus
    {
        New = 1,
        InProgress = 2,
        Managed = 3,
        Completed = 4,
        WrittenOff = 5,
        Returned = 6
    }

    public enum PaymentPlanFrequency
    {
        Weekly = 1,
        Biweekly = 2,
        Monthly = 3
    }

    public enum PaymentPlanStatus
    {
        Active = 1,
        Completed = 2,
        Defaulted = 3,
        Cancelled = 4,
        PendingApproval = 5,
        Broken = 6
    }
}
