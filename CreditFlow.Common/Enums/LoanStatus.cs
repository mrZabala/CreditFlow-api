using System.ComponentModel;

namespace CreditFlow.Common.Enums
{
    public enum LoanStatus
    {
        [Description("Solicitado")] Requested = 1,
        [Description("Aprobado")] Approved = 2,
        [Description("Al Día")] Current = 3,
        [Description("En Mora")] Overdue = 4,
        [Description("Pagado")] Paid = 5,
        [Description("Castigado")] WrittenOff = 6,
        [Description("Rechazado")] Rejected = 7
    }
}
