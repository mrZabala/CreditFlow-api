namespace CreditFlow.Common.Enums
{
    public enum AgentSpecialty
    {
        Collection = 1,
        CardSales = 2,
        Mixed = 3
    }

    public enum CardLeadStage
    {
        Lead = 1,
        Contacted = 2,
        OfferPresented = 3,
        Documentation = 4,
        Approved = 5,
        DeliveredActivated = 6,
        Rejected = 7
    }

    public enum PaymentReconciliationStatus
    {
        Reported = 1,
        Reconciled = 2,
        Rejected = 3
    }

    public enum DispositionScope
    {
        Collection = 1,
        CardSales = 2,
        Both = 3
    }

    public enum PhoneType
    {
        Mobile = 1,
        Home = 2,
        Work = 3,
        Reference = 4,
        Other = 5
    }

    public enum PhoneStatus
    {
        ActiveValidated = 1,
        NoAnswerVoicemail = 2,
        WrongNumber = 3,
        OutOfServiceBlocked = 4
    }

    public enum ContactTemplateChannel
    {
        WhatsApp = 1,
        Email = 2,
        Sms = 3
    }

    public enum AgentLiveStatus
    {
        Offline = 0,
        Available = 1,
        InManagement = 2,
        OnBreak = 3
    }

    public enum GoalPeriodType
    {
        Daily = 1,
        Monthly = 2
    }
}
