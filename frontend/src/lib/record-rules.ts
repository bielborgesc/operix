import type { FinancialEntryStatus, QuoteStatus, Sale, ServiceOrderStatus } from '@/types';

// What the API accepts for each status. Screens hide the actions it would refuse,
// so these rules live in one place and follow the backend.

export const orderRules = {
  /** Completed and cancelled orders are closed for editing. */
  canEdit: (status: ServiceOrderStatus) => status !== 'Completed' && status !== 'Cancelled',
  /** A completed order already produced a receivable; a cancelled one can still be removed. */
  canDelete: (status: ServiceOrderStatus) => status !== 'Completed',
};

export const quoteRules = {
  canEdit: (status: QuoteStatus) => status === 'Draft',
  canDelete: (status: QuoteStatus) => status === 'Draft',
};

export const entryRules = {
  /** Paid, partially paid and cancelled entries are records: no payment, edit or delete. */
  canPay: (status: FinancialEntryStatus) => status === 'Open' || status === 'Overdue',
  canEdit: (status: FinancialEntryStatus) => status === 'Open' || status === 'Overdue',
  canDelete: (status: FinancialEntryStatus) => status === 'Open' || status === 'Overdue',
};

export const saleRules = {
  canCancel: (status: Sale['status']) => status === 'Completed',
  canDownloadReceipt: (status: Sale['status']) => status === 'Completed',
};
