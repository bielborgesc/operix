namespace Operix.Domain.Enums;

public enum FinancialEntryStatus
{
    Open,
    Paid,
    Overdue,
    PartiallyPaid = 3,
    // A sale receivable whose sale was cancelled: kept for the audit trail, left out of every total.
    Cancelled = 4
}
