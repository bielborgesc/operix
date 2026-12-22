import { formatPtBR } from '@/lib/utils';
import type { FinancialEntry, FinancialEntryOrigin, FinancialEntryType } from '@/types';

/** Short tag for entries created by other modules. */
export const ORIGIN_BADGES: Record<Exclude<FinancialEntryOrigin, 'Manual'>, string> = {
  ServiceOrder: 'OS',
  Quote: 'Orç.',
  Sale: 'Venda',
};

export const CATEGORIES = ['Serviços', 'Aluguel', 'Fornecedores', 'Utilidades', 'Salários', 'Impostos', 'Outros'];

export interface EntryForm {
  type: FinancialEntryType;
  description: string;
  clientId: string;
  clientName: string;
  supplierName: string;
  amount: string;
  dueDate: string;
  category: string;
  notes: string;
}

export const emptyForm = (type: FinancialEntryType): EntryForm => ({
  type, description: '', clientId: '', clientName: '', supplierName: '',
  amount: '', dueDate: '', category: '', notes: '',
});

export function fromEntry(e: FinancialEntry): EntryForm {
  return {
    type: e.type, description: e.description,
    clientId: e.clientId ?? '', clientName: e.clientName ?? '', supplierName: e.supplierName ?? '',
    amount: formatPtBR(e.amount),
    dueDate: e.dueDate.slice(0, 10),
    category: e.category, notes: e.notes ?? '',
  };
}
