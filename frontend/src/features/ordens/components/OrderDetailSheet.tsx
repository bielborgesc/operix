import { Pencil, Trash2 } from 'lucide-react';
import { Button } from '@/components/ui/button';
import StatusBadge from '@/components/StatusBadge';
import DetailSheet, { DrawerSection } from '@/components/DetailSheet';
import { cn, formatCurrency, getStatusLabel } from '@/lib/utils';
import { formatDateOnly, formatTimestamp } from '@/lib/date';
import type { ServiceOrder, ServiceOrderStatus } from '@/types';
import { orderRules } from '@/lib/record-rules';
import { NEXT_STATUSES, transitionLabel } from '../status';

interface OrderDetailSheetProps {
  order: ServiceOrder | null;
  open: boolean;
  onOpenChange: (open: boolean) => void;
  canDelete: boolean;
  isChangingStatus: boolean;
  onTransition: (status: ServiceOrderStatus) => void;
  onEdit: () => void;
  onDelete: () => void;
}

export default function OrderDetailSheet({ order, open, onOpenChange, canDelete, isChangingStatus, onTransition, onEdit, onDelete }: OrderDetailSheetProps) {
  if (!order) return null;
  const editable = orderRules.canEdit(order.status);
  const deletable = canDelete && orderRules.canDelete(order.status);
  const nextStatuses = NEXT_STATUSES[order.status];

  const footer = (nextStatuses.length > 0 || editable || deletable) ? (
    <>
      {nextStatuses.length > 0 && (
        <div className="flex gap-2">
          {nextStatuses.map((s) => (
            <Button
              key={s}
              variant={s === 'Completed' ? 'default' : 'outline'}
              className={cn('flex-1', s === 'Completed' && 'bg-success text-white hover:bg-success/90')}
              disabled={isChangingStatus}
              onClick={() => onTransition(s)}
            >
              {transitionLabel(order.status, s)}
            </Button>
          ))}
        </div>
      )}
      {(editable || deletable) && (
        <div className="flex gap-2">
          {editable && (
            <Button variant="outline" className="flex-1" onClick={onEdit}>
              <Pencil size={14} className="mr-1" aria-hidden /> Editar
            </Button>
          )}
          {deletable && (
            <Button variant="outline" className="text-destructive hover:text-destructive" onClick={onDelete} aria-label="Excluir OS">
              <Trash2 size={14} aria-hidden />
            </Button>
          )}
        </div>
      )}
    </>
  ) : undefined;

  return (
    <DetailSheet
      open={open}
      onOpenChange={onOpenChange}
      eyebrow={order.number}
      title={order.clientName}
      meta={<StatusBadge status={order.status} />}
      footer={footer}
    >
      <DrawerSection title="Descrição">
        <p className="text-sm text-muted-foreground whitespace-pre-wrap">{order.description}</p>
      </DrawerSection>

      {order.internalNotes && (
        <DrawerSection title="Notas internas">
          <p className="text-sm text-muted-foreground whitespace-pre-wrap">{order.internalNotes}</p>
        </DrawerSection>
      )}

      {order.assignedToName && (
        <DrawerSection title="Responsável">
          <p className="text-sm">{order.assignedToName}</p>
        </DrawerSection>
      )}

      {order.expectedDate && (
        <DrawerSection title="Previsão de entrega">
          <p className="text-sm">{formatDateOnly(order.expectedDate)}</p>
        </DrawerSection>
      )}

      {order.services.length > 0 && (
        <DrawerSection title="Serviços">
          <div className="space-y-1">
            {order.services.map((s) => (
              <div key={s.id} className="flex justify-between text-sm">
                <span>{s.name}</span>
                <span className="font-medium">{formatCurrency(s.price)}</span>
              </div>
            ))}
            <div className="flex justify-between text-sm font-bold pt-2 border-t mt-2">
              <span>Subtotal serviços</span>
              <span>{formatCurrency(order.services.reduce((sum, service) => sum + service.price, 0))}</span>
            </div>
          </div>
        </DrawerSection>
      )}

      {order.parts.length > 0 && (
        <DrawerSection title="Peças / Materiais">
          <div className="space-y-1">
            {order.parts.map((p) => (
              <div key={p.id} className="flex justify-between text-sm">
                <span>{p.description}</span>
                <span className="font-medium">{formatCurrency(p.value)}</span>
              </div>
            ))}
          </div>
        </DrawerSection>
      )}

      {order.discountAmount > 0 && (
        <div className="px-4 flex justify-between text-sm text-muted-foreground">
          <span>Desconto</span>
          <span>− {formatCurrency(order.discountAmount)}</span>
        </div>
      )}
      {(order.totalValue > 0 || order.discountAmount > 0) && (
        <div className="bg-muted/50 rounded-md px-4 py-3 flex justify-between text-sm font-bold">
          <span>Total da OS</span>
          <span>{formatCurrency(order.totalValue)}</span>
        </div>
      )}

      <DrawerSection title="Histórico">
        <div className="space-y-3">
          {order.statusHistory.map((h, i) => (
            <div key={i} className="flex gap-3">
              <div className="flex flex-col items-center">
                <div className="w-2.5 h-2.5 rounded-full bg-primary mt-1 shrink-0" />
                {i < order.statusHistory.length - 1 && <div className="w-px flex-1 bg-border mt-1" />}
              </div>
              <div className="pb-2">
                <p className="text-sm font-medium">{getStatusLabel(h.status)}</p>
                <p className="text-xs text-muted-foreground">
                  {formatTimestamp(h.changedAt)} — {h.changedBy}
                </p>
              </div>
            </div>
          ))}
        </div>
      </DrawerSection>
    </DetailSheet>
  );
}
