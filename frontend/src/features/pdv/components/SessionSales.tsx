import { useState } from 'react';
import { Ban, FileDown } from 'lucide-react';
import { useQuery } from '@tanstack/react-query';
import { toast } from 'sonner';
import QueryError from '@/components/QueryError';
import { Button } from '@/components/ui/button';
import { Badge } from '@/components/ui/badge';
import { Skeleton } from '@/components/ui/skeleton';
import api from '@/lib/axios';
import { getApiErrorMessage } from '@/lib/api-error';
import { cn, formatCurrency } from '@/lib/utils';
import { PAYMENT_LABELS } from '@/lib/pdv';
import { saleRules } from '@/lib/record-rules';
import { usePermissions } from '@/hooks/usePermissions';
import type { PagedResponse, Sale } from '@/types';

const SALE_STATUS_LABELS: Record<Sale['status'], string> = {
  Open: 'Aberta',
  Completed: 'Concluída',
  Cancelled: 'Cancelada',
};

export default function SessionSales({ sessionId, onCancelRequest }: { sessionId: string; onCancelRequest: (sale: Sale) => void }) {
  const { canCancelSales } = usePermissions();
  const [downloadingId, setDownloadingId] = useState<string | null>(null);

  const { data: sales = [], isLoading, isError, error, refetch } = useQuery({
    queryKey: ['pdv-sales', sessionId],
    queryFn: async () => {
      const res = await api.get<{ data: PagedResponse<Sale> }>('/api/sales', { params: { sessionId, pageSize: 50 } });
      return res.data.data.items;
    },
  });

  const downloadReceipt = async (sale: Sale) => {
    setDownloadingId(sale.id);
    try {
      const res = await api.get<Blob>(`/api/sales/${sale.id}/pdf`, { responseType: 'blob' });
      const url = URL.createObjectURL(new Blob([res.data], { type: 'application/pdf' }));
      const link = document.createElement('a');
      link.href = url;
      link.download = `recibo-${sale.number}.pdf`;
      link.click();
      URL.revokeObjectURL(url);
    } catch (e) {
      toast.error(getApiErrorMessage(e, 'Erro ao gerar o recibo.'));
    } finally {
      setDownloadingId(null);
    }
  };

  if (isLoading) return <div className="space-y-2">{[1, 2, 3].map((i) => <Skeleton key={i} className="h-9 w-full" />)}</div>;
  if (isError) return <QueryError error={error} onRetry={() => refetch()} what="as vendas do caixa" />;
  if (sales.length === 0) return <p className="text-center text-muted-foreground text-sm py-6">Nenhuma venda neste caixa ainda.</p>;

  const paymentText = (sale: Sale) => [...new Set(sale.payments.map((p) => PAYMENT_LABELS[p.method]))].join(', ');

  const actions = (sale: Sale) => (
    <div className="inline-flex items-center gap-1">
      {saleRules.canDownloadReceipt(sale.status) && <Button
        variant="ghost" size="sm" className="h-10 px-2.5 text-xs"
        aria-label={`Baixar recibo da venda ${sale.number}`}
        disabled={downloadingId === sale.id}
        onClick={() => downloadReceipt(sale)}
      >
        <FileDown size={14} className="mr-1" aria-hidden /> Recibo
      </Button>}
      {canCancelSales && saleRules.canCancel(sale.status) && (
        <Button
          variant="ghost" size="sm" className="h-10 px-2.5 text-xs text-destructive"
          aria-label={`Cancelar venda ${sale.number}`}
          onClick={() => onCancelRequest(sale)}
        >
          <Ban size={14} className="mr-1" aria-hidden /> Cancelar
        </Button>
      )}
    </div>
  );

  const status = (sale: Sale) => (
    <Badge variant="secondary" className={cn('text-[11px]', sale.status === 'Cancelled' && 'line-through')}>
      {SALE_STATUS_LABELS[sale.status]}
    </Badge>
  );

  return (
    <>
      <ul className="divide-y md:hidden">
        {sales.map((sale) => (
          <li key={sale.id} className="py-3 first:pt-0 last:pb-0">
            <div className="flex items-baseline justify-between gap-3">
              <span className="font-mono text-xs font-semibold">{sale.number}</span>
              <span className="font-semibold tabular-nums">{formatCurrency(sale.totalAmount)}</span>
            </div>
            <p className="mt-0.5 truncate text-sm text-muted-foreground">
              {sale.clientName ?? 'Consumidor final'} · {paymentText(sale)}
            </p>
            <div className="mt-1 flex items-center justify-between gap-2">
              {status(sale)}
              {actions(sale)}
            </div>
          </li>
        ))}
      </ul>

      <div className="relative hidden overflow-x-auto md:block">
        <table className="w-full text-sm">
          <thead>
            <tr className="border-b text-left text-xs text-muted-foreground">
              <th className="pb-2 pr-3 font-medium">Número</th>
              <th className="pb-2 pr-3 font-medium">Cliente</th>
              <th className="pb-2 pr-3 text-right font-medium">Total</th>
              <th className="pb-2 pr-3 font-medium">Pagamento</th>
              <th className="pb-2 pr-3 font-medium">Situação</th>
              <th className="pb-2 text-right font-medium"><span className="sr-only">Ações</span></th>
            </tr>
          </thead>
          <tbody>
            {sales.map((sale) => (
              <tr key={sale.id} className="border-b last:border-0">
                <td className="py-1.5 pr-3 font-mono text-xs font-semibold">{sale.number}</td>
                <td className="py-1.5 pr-3 text-muted-foreground">
                  <span className="block max-w-[12rem] truncate" title={sale.clientName ?? undefined}>{sale.clientName ?? 'Consumidor final'}</span>
                </td>
                <td className="py-1.5 pr-3 text-right font-semibold tabular-nums">{formatCurrency(sale.totalAmount)}</td>
                <td className="py-1.5 pr-3 text-xs text-muted-foreground">{paymentText(sale)}</td>
                <td className="py-1.5 pr-3">{status(sale)}</td>
                <td className="py-1.5 text-right">{actions(sale)}</td>
              </tr>
            ))}
          </tbody>
        </table>
      </div>
    </>
  );
}
