import { Eye, Pencil, Trash2 } from 'lucide-react';
import IconButton from '@/components/IconButton';
import StatusBadge from '@/components/StatusBadge';
import { cn } from '@/lib/utils';
import { formatTimestampDate } from '@/lib/date';
import type { ServiceOrder } from '@/types';
import { orderRules } from '@/lib/record-rules';

interface OrderListProps {
  orders: ServiceOrder[];
  canDelete: boolean;
  onOpen: (order: ServiceOrder) => void;
  onEdit: (order: ServiceOrder) => void;
  onDelete: (order: ServiceOrder) => void;
}

/** Table on wide screens, cards on the phone. Actions are always visible on touch. */
export default function OrderList(props: OrderListProps) {
  return (
    <>
      <OrderCards {...props} />
      <OrderTable {...props} />
    </>
  );
}

function OrderActions({ order, canDelete, onOpen, onEdit, onDelete, showOpen }: Omit<OrderListProps, 'orders'> & { order: ServiceOrder; showOpen?: boolean }) {
  return (
    <div className="flex shrink-0 justify-end gap-1">
      {showOpen && <IconButton icon={Eye} label={`Ver ${order.number}`} onClick={() => onOpen(order)} />}
      {orderRules.canEdit(order.status) && <IconButton icon={Pencil} label={`Editar ${order.number}`} onClick={() => onEdit(order)} />}
      {canDelete && orderRules.canDelete(order.status) && <IconButton icon={Trash2} label={`Excluir ${order.number}`} tone="destructive" onClick={() => onDelete(order)} />}
    </div>
  );
}

function OrderCards({ orders, ...actions }: OrderListProps) {
  return (
    <ul className="space-y-3 md:hidden">
      {orders.map((order) => (
        <li key={order.id} className="flex items-start gap-2 rounded-lg bg-card p-4 shadow-sm">
          <button type="button" onClick={() => actions.onOpen(order)} className="min-w-0 flex-1 rounded-md text-left focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-ring">
            <span className="flex items-center gap-2 text-xs text-muted-foreground">
              <span className="font-medium tabular-nums">{order.number}</span>
              <span aria-hidden>·</span>
              <span>{formatTimestampDate(order.createdAt)}</span>
            </span>
            <span className="mt-1 block truncate font-semibold">{order.clientName}</span>
            <span className="mt-0.5 line-clamp-2 text-sm text-muted-foreground [overflow-wrap:anywhere]">{order.description}</span>
            <span className="mt-2 flex flex-wrap items-center gap-2">
              <StatusBadge status={order.status} />
              {order.assignedToName && <span className="truncate text-xs text-muted-foreground">{order.assignedToName}</span>}
            </span>
          </button>
          <OrderActions order={order} {...actions} />
        </li>
      ))}
    </ul>
  );
}

function OrderTable({ orders, ...actions }: OrderListProps) {
  return (
    <div className="hidden overflow-x-auto rounded-lg bg-card shadow-sm md:block">
      <table className="w-full text-sm">
        <thead>
          <tr className="border-b text-left text-muted-foreground">
            <th className="p-4 font-medium">#OS</th>
            <th className="p-4 font-medium">Cliente</th>
            <th className="p-4 font-medium">Descrição</th>
            <th className="hidden p-4 font-medium lg:table-cell">Responsável</th>
            <th className="p-4 font-medium">Status</th>
            <th className="hidden p-4 font-medium lg:table-cell">Data</th>
            <th className="p-4 font-medium"><span className="sr-only">Ações</span></th>
          </tr>
        </thead>
        <tbody>
          {orders.map((order, i) => (
            // The row click is a mouse shortcut; keyboard users open the order with the "Ver" button.
            <tr
              key={order.id}
              className={cn('cursor-pointer border-b transition-colors last:border-0 hover:bg-muted/30', i % 2 === 1 && 'bg-muted/20')}
              onClick={() => actions.onOpen(order)}
            >
              <td className="whitespace-nowrap p-4 font-medium tabular-nums">{order.number}</td>
              <td className="max-w-[180px] truncate p-4">{order.clientName}</td>
              <td className="max-w-[240px] truncate p-4">{order.description}</td>
              <td className="hidden p-4 lg:table-cell">{order.assignedToName ?? '—'}</td>
              <td className="p-4"><StatusBadge status={order.status} /></td>
              <td className="hidden p-4 text-muted-foreground lg:table-cell">{formatTimestampDate(order.createdAt)}</td>
              <td className="p-2"><OrderActions order={order} {...actions} showOpen /></td>
            </tr>
          ))}
        </tbody>
      </table>
    </div>
  );
}
