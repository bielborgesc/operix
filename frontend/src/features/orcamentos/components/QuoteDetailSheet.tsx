import { Link } from 'react-router-dom';
import { ArrowRight, Copy, FileDown, Pencil, Trash2 } from 'lucide-react';
import { Button } from '@/components/ui/button';
import StatusBadge from '@/components/StatusBadge';
import DetailSheet, { DrawerSection } from '@/components/DetailSheet';
import { cn, formatCurrency, getStatusLabel } from '@/lib/utils';
import { formatDateOnly, isBeforeToday } from '@/lib/date';
import type { Quote, QuoteStatus } from '@/types';
import { quoteRules } from '@/lib/record-rules';
import { NEXT_STATUSES, TRANSITION_LABELS } from '../status';
import { toPtBRString } from '../form';

interface QuoteDetailSheetProps {
  quote: Quote | null;
  open: boolean;
  onOpenChange: (open: boolean) => void;
  isChangingStatus: boolean;
  isDownloading: boolean;
  onTransition: (status: QuoteStatus) => void;
  onDownload: () => void;
  onDuplicate: () => void;
  onEdit: () => void;
  onDelete: () => void;
}

export default function QuoteDetailSheet({ quote, open, onOpenChange, isChangingStatus, isDownloading, onTransition, onDownload, onDuplicate, onEdit, onDelete }: QuoteDetailSheetProps) {
  if (!quote) return null;
  const nextStatuses = NEXT_STATUSES[quote.status];
  // The API refuses to approve an expired quote; say so before the user tries.
  const isExpired = isBeforeToday(quote.validUntil);
  const approveBlocked = isExpired && nextStatuses.includes('Approved');

  const footer = (
    <>
      {approveBlocked && (
        <p className="text-sm text-muted-foreground">Este orçamento venceu. Edite a validade para poder aprovar.</p>
      )}
      {nextStatuses.length > 0 && (
        <div className="flex gap-2">
          {nextStatuses.map((s) => (
            <Button
              key={s}
              variant={s === 'Rejected' ? 'outline' : 'default'}
              className={cn(
                'flex-1',
                s === 'Approved' && 'bg-success text-white hover:bg-success/90',
                s === 'Rejected' && 'border-destructive text-destructive hover:bg-destructive/10',
              )}
              disabled={isChangingStatus || (s === 'Approved' && isExpired)}
              onClick={() => onTransition(s)}
            >
              {TRANSITION_LABELS[s] ?? getStatusLabel(s)}
            </Button>
          ))}
        </div>
      )}
      <div className="flex gap-2">
        <Button variant="outline" className="flex-1" disabled={isDownloading} onClick={onDownload}>
          <FileDown size={14} className="mr-1" aria-hidden /> {isDownloading ? 'Gerando...' : 'Baixar PDF'}
        </Button>
        <Button variant="outline" onClick={onDuplicate} aria-label="Duplicar orçamento" title="Duplicar">
          <Copy size={14} aria-hidden />
        </Button>
        {quoteRules.canEdit(quote.status) && (
          <Button variant="outline" onClick={onEdit} aria-label="Editar orçamento" title="Editar">
            <Pencil size={14} aria-hidden />
          </Button>
        )}
        {quoteRules.canDelete(quote.status) && (
          <Button variant="outline" className="text-destructive hover:text-destructive" onClick={onDelete} aria-label="Excluir orçamento" title="Excluir">
            <Trash2 size={14} aria-hidden />
          </Button>
        )}
      </div>
    </>
  );

  return (
    <DetailSheet
      open={open}
      onOpenChange={onOpenChange}
      eyebrow={quote.number}
      title={quote.clientName}
      meta={<StatusBadge status={quote.status} />}
      footer={footer}
    >
      <DrawerSection title="Descrição">
        <p className="text-sm text-muted-foreground whitespace-pre-wrap [overflow-wrap:anywhere]">{quote.description}</p>
      </DrawerSection>

      {quote.clientNotes && (
        <DrawerSection title="Observações ao cliente">
          <p className="text-sm text-muted-foreground whitespace-pre-wrap">{quote.clientNotes}</p>
        </DrawerSection>
      )}

      <DrawerSection title="Itens">
        <div className="space-y-1">
          {quote.items.map((item) => (
            <div key={item.id} className="flex justify-between text-sm py-1">
              <div>
                <span className="font-medium">{item.description}</span>
                <span className="text-muted-foreground ml-2 text-xs">
                  {toPtBRString(item.quantity)}× {formatCurrency(item.unitPrice)}
                </span>
              </div>
              <span>{formatCurrency(item.subtotal)}</span>
            </div>
          ))}
        </div>
      </DrawerSection>

      <div className="bg-muted/50 rounded-md px-4 py-3 space-y-1 text-sm">
        <div className="flex justify-between">
          <span className="text-muted-foreground">Subtotal</span>
          <span>{formatCurrency(quote.subtotal)}</span>
        </div>
        {quote.discount > 0 && (
          <div className="flex justify-between text-destructive">
            <span>Desconto ({quote.discountType === 'Percentage' ? `${toPtBRString(quote.discount)}%` : 'fixo'})</span>
            <span>
              -{formatCurrency(
                quote.discountType === 'Percentage'
                  ? quote.subtotal * (quote.discount / 100)
                  : quote.discount
              )}
            </span>
          </div>
        )}
        <div className="flex justify-between font-bold border-t pt-1">
          <span>Total</span>
          <span>{formatCurrency(quote.total)}</span>
        </div>
      </div>

      <DrawerSection title="Validade">
        <p className="text-sm">
          {formatDateOnly(quote.validUntil)}
          {isExpired && <span className="ml-2 text-destructive font-medium">Vencido</span>}
        </p>
      </DrawerSection>

      <DrawerSection title="Responsável">
        <p className="text-sm">{quote.responsibleName}</p>
      </DrawerSection>

      {quote.serviceOrderId && (
        <DrawerSection title="OS gerada">
          <p className="text-sm text-muted-foreground">Criada automaticamente na aprovação.</p>
          <Link to={`/ordens?os=${quote.serviceOrderId}`} className="mt-1 inline-flex items-center gap-1 text-sm font-medium text-primary underline-offset-4 hover:underline">
            Abrir a OS <ArrowRight size={14} aria-hidden />
          </Link>
        </DrawerSection>
      )}
    </DetailSheet>
  );
}
