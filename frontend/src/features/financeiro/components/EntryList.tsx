import { Check, Pencil, Trash2 } from 'lucide-react';
import IconButton from '@/components/IconButton';
import StatusBadge from '@/components/StatusBadge';
import { cn, formatCurrency, getFinancialStatusLabel } from '@/lib/utils';
import { formatDateOnly } from '@/lib/date';
import type { FinancialEntry, FinancialEntryType } from '@/types';
import { entryRules } from '@/lib/record-rules';
import { ORIGIN_BADGES } from '../entry-form';

interface EntryListProps {
  entries: FinancialEntry[];
  type: FinancialEntryType;
  onPay: (entry: FinancialEntry) => void;
  onEdit: (entry: FinancialEntry) => void;
  onDelete: (entry: FinancialEntry) => void;
}

/** Table on wide screens, cards on the phone. */
export default function EntryList(props: EntryListProps) {
  return (
    <>
      <EntryCards {...props} />
      <EntryTable {...props} />
    </>
  );
}

function EntryActions({ entry, type, onPay, onEdit, onDelete }: Omit<EntryListProps, 'entries'> & { entry: FinancialEntry }) {
  if (!entryRules.canEdit(entry.status) && !entryRules.canPay(entry.status) && !entryRules.canDelete(entry.status)) return null;
  return (
    <div className="flex shrink-0 justify-end gap-1">
      {entryRules.canPay(entry.status) && (
        <IconButton icon={Check} tone="success" label={`${type === 'Receivable' ? 'Marcar como recebido' : 'Marcar como pago'}: ${entry.description}`} onClick={() => onPay(entry)} />
      )}
      {entryRules.canEdit(entry.status) && <IconButton icon={Pencil} label={`Editar ${entry.description}`} onClick={() => onEdit(entry)} />}
      {entryRules.canDelete(entry.status) && <IconButton icon={Trash2} tone="destructive" label={`Excluir ${entry.description}`} onClick={() => onDelete(entry)} />}
    </div>
  );
}

function EntryTags({ entry }: { entry: FinancialEntry }) {
  return (
    <>
      {entry.origin !== 'Manual' && (
        <span className="rounded bg-muted px-1.5 py-0.5 text-xs text-muted-foreground">{ORIGIN_BADGES[entry.origin]}</span>
      )}
      {entry.installmentNumber !== null && entry.totalInstallments !== null && (
        <span className="rounded bg-muted px-1.5 py-0.5 text-xs font-medium tabular-nums text-muted-foreground">
          {entry.installmentNumber}/{entry.totalInstallments}
        </span>
      )}
    </>
  );
}

function PartialPayment({ entry }: { entry: FinancialEntry }) {
  if (entry.status !== 'PartiallyPaid' || entry.paidAmount === null) return null;
  return (
    <span className="text-xs text-purple-700">
      Recebido: {formatCurrency(entry.paidAmount)} de {formatCurrency(entry.amount)}
    </span>
  );
}

function EntryCards({ entries, ...actions }: EntryListProps) {
  return (
    <ul className="space-y-3 md:hidden">
      {entries.map((entry) => (
        <li key={entry.id} className="rounded-lg bg-card p-4 shadow-sm">
          <div className="flex items-baseline justify-between gap-3">
            <p className="min-w-0 font-semibold [overflow-wrap:anywhere]">{entry.description}</p>
            <p className="shrink-0 font-semibold tabular-nums">{formatCurrency(entry.amount)}</p>
          </div>
          <p className="mt-0.5 truncate text-sm text-muted-foreground">
            {entry.clientName ?? entry.supplierName ?? entry.category}
          </p>
          <div className="mt-1 flex flex-wrap items-center gap-2 text-xs">
            <span className={cn('text-muted-foreground', entry.status === 'Overdue' && 'font-medium text-destructive')}>
              Vence {formatDateOnly(entry.dueDate)}
            </span>
            <EntryTags entry={entry} />
          </div>
          <PartialPayment entry={entry} />
          <div className="mt-2 flex items-center justify-between gap-2">
            <StatusBadge status={entry.status} label={getFinancialStatusLabel(entry.status)} />
            <EntryActions entry={entry} {...actions} />
          </div>
        </li>
      ))}
    </ul>
  );
}

function EntryTable({ entries, ...actions }: EntryListProps) {
  return (
    <div className="hidden overflow-x-auto rounded-lg bg-card shadow-sm md:block">
      <table className="w-full text-sm">
        <thead>
          <tr className="border-b text-left text-muted-foreground">
            <th className="p-4 font-medium">Descrição</th>
            <th className="p-4 font-medium">{actions.type === 'Receivable' ? 'Cliente' : 'Fornecedor'}</th>
            <th className="hidden p-4 font-medium lg:table-cell">Categoria</th>
            <th className="p-4 font-medium">Vencimento</th>
            <th className="p-4 text-right font-medium">Valor</th>
            <th className="p-4 font-medium">Status</th>
            <th className="p-4 font-medium"><span className="sr-only">Ações</span></th>
          </tr>
        </thead>
        <tbody>
          {entries.map((entry, i) => (
            <tr key={entry.id} className={cn('border-b transition-colors last:border-0 hover:bg-muted/30', i % 2 === 1 && 'bg-muted/20')}>
              <td className="max-w-[260px] p-4">
                <div className="flex flex-col gap-0.5">
                  <div className="flex flex-wrap items-center gap-2">
                    <span className="[overflow-wrap:anywhere]">{entry.description}</span>
                    <EntryTags entry={entry} />
                  </div>
                  <PartialPayment entry={entry} />
                </div>
              </td>
              <td className="max-w-[180px] truncate p-4 text-muted-foreground">{entry.clientName ?? entry.supplierName ?? '—'}</td>
              <td className="hidden p-4 text-muted-foreground lg:table-cell">{entry.category}</td>
              <td className={cn('p-4 tabular-nums', entry.status === 'Overdue' && 'font-medium text-destructive')}>{formatDateOnly(entry.dueDate)}</td>
              <td className="p-4 text-right font-medium tabular-nums">{formatCurrency(entry.amount)}</td>
              <td className="p-4"><StatusBadge status={entry.status} label={getFinancialStatusLabel(entry.status)} /></td>
              <td className="p-2"><EntryActions entry={entry} {...actions} /></td>
            </tr>
          ))}
        </tbody>
      </table>
    </div>
  );
}
