import { Copy, Eye, FileDown, Pencil, Trash2 } from 'lucide-react';
import IconButton from '@/components/IconButton';
import StatusBadge from '@/components/StatusBadge';
import { cn, formatCurrency } from '@/lib/utils';
import { formatDateOnly } from '@/lib/date';
import { quoteRules } from '@/lib/record-rules';
import type { Quote } from '@/types';

interface QuoteListProps {
  quotes: Quote[];
  isDownloading: boolean;
  onOpen: (quote: Quote) => void;
  onEdit: (quote: Quote) => void;
  onDuplicate: (quote: Quote) => void;
  onDownload: (quote: Quote) => void;
  onDelete: (quote: Quote) => void;
}

/** Table on wide screens, cards on the phone. Actions are always visible on touch. */
export default function QuoteList(props: QuoteListProps) {
  return (
    <>
      <QuoteCards {...props} />
      <QuoteTable {...props} />
    </>
  );
}

function QuoteActions({ quote, isDownloading, onOpen, onEdit, onDuplicate, onDownload, onDelete, showOpen }: Omit<QuoteListProps, 'quotes'> & { quote: Quote; showOpen?: boolean }) {
  return (
    <div className="flex shrink-0 justify-end gap-1">
      {showOpen && <IconButton icon={Eye} label={`Ver ${quote.number}`} onClick={() => onOpen(quote)} />}
      {quoteRules.canEdit(quote.status) && <IconButton icon={Pencil} label={`Editar ${quote.number}`} onClick={() => onEdit(quote)} />}
      <IconButton icon={Copy} label={`Duplicar ${quote.number}`} onClick={() => onDuplicate(quote)} />
      <IconButton icon={FileDown} label={`Baixar PDF de ${quote.number}`} disabled={isDownloading} onClick={() => onDownload(quote)} />
      {quoteRules.canDelete(quote.status) && <IconButton icon={Trash2} label={`Excluir ${quote.number}`} tone="destructive" onClick={() => onDelete(quote)} />}
    </div>
  );
}

function QuoteCards({ quotes, ...actions }: QuoteListProps) {
  return (
    <ul className="space-y-3 md:hidden">
      {quotes.map((quote) => (
        <li key={quote.id} className="rounded-lg bg-card p-4 shadow-sm">
          <button type="button" onClick={() => actions.onOpen(quote)} className="block w-full rounded-md text-left focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-ring">
            <span className="flex items-center justify-between gap-2 text-xs text-muted-foreground">
              <span className="font-medium tabular-nums">{quote.number}</span>
              <span>Válido até {formatDateOnly(quote.validUntil)}</span>
            </span>
            <span className="mt-1 flex items-baseline justify-between gap-3">
              <span className="truncate font-semibold">{quote.clientName}</span>
              <span className="shrink-0 font-semibold tabular-nums">{formatCurrency(quote.total)}</span>
            </span>
            <span className="mt-0.5 line-clamp-2 text-sm text-muted-foreground [overflow-wrap:anywhere]">{quote.description}</span>
          </button>
          <div className="mt-2 flex items-center justify-between gap-2">
            <StatusBadge status={quote.status} />
            <QuoteActions quote={quote} {...actions} />
          </div>
        </li>
      ))}
    </ul>
  );
}

function QuoteTable({ quotes, ...actions }: QuoteListProps) {
  return (
    <div className="hidden overflow-x-auto rounded-lg bg-card shadow-sm md:block">
      <table className="w-full text-sm">
        <thead>
          <tr className="border-b text-left text-muted-foreground">
            <th className="p-4 font-medium">#</th>
            <th className="p-4 font-medium">Cliente</th>
            <th className="hidden p-4 font-medium lg:table-cell">Descrição</th>
            <th className="p-4 text-right font-medium">Total</th>
            <th className="p-4 font-medium">Status</th>
            <th className="hidden p-4 font-medium lg:table-cell">Válido até</th>
            <th className="p-4 font-medium"><span className="sr-only">Ações</span></th>
          </tr>
        </thead>
        <tbody>
          {quotes.map((quote, i) => (
            // The row click is a mouse shortcut; keyboard users open the quote with the "Ver" button.
            <tr
              key={quote.id}
              className={cn('cursor-pointer border-b transition-colors last:border-0 hover:bg-muted/30', i % 2 === 1 && 'bg-muted/20')}
              onClick={() => actions.onOpen(quote)}
            >
              <td className="whitespace-nowrap p-4 font-medium tabular-nums">{quote.number}</td>
              <td className="max-w-[180px] truncate p-4">{quote.clientName}</td>
              <td className="hidden max-w-[220px] truncate p-4 lg:table-cell">{quote.description}</td>
              <td className="p-4 text-right font-medium tabular-nums">{formatCurrency(quote.total)}</td>
              <td className="p-4"><StatusBadge status={quote.status} /></td>
              <td className="hidden p-4 text-muted-foreground lg:table-cell">{formatDateOnly(quote.validUntil)}</td>
              <td className="p-2"><QuoteActions quote={quote} {...actions} showOpen /></td>
            </tr>
          ))}
        </tbody>
      </table>
    </div>
  );
}
