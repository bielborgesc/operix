import { useQuery } from '@tanstack/react-query';
import QueryError from '@/components/QueryError';
import { Badge } from '@/components/ui/badge';
import { Skeleton } from '@/components/ui/skeleton';
import { Sheet, SheetContent, SheetHeader, SheetTitle } from '@/components/ui/sheet';
import api from '@/lib/axios';
import { formatTimestamp } from '@/lib/date';
import { cn } from '@/lib/utils';
import { formatQuantity, variantLabel } from '@/lib/pdv';
import type { StockMovement } from '@/types';

import type { VariantTarget } from '../types';

export default function MovementsSheet({ target, onClose }: { target: VariantTarget | null; onClose: () => void }) {
  const { data: movements = [], isLoading, isError, error, refetch } = useQuery({
    queryKey: ['stock-movements', target?.product.id, target?.variant.id],
    queryFn: async () => {
      if (!target) return [];
      const res = await api.get<{ data: StockMovement[] }>(`/api/products/${target.product.id}/stock-movements`, {
        params: { variantId: target.variant.id },
      });
      return res.data.data;
    },
    enabled: !!target,
  });

  return (
    <Sheet open={!!target} onOpenChange={(isOpen) => { if (!isOpen) onClose(); }}>
      <SheetContent className="w-full sm:max-w-lg overflow-y-auto">
        <SheetHeader>
          <SheetTitle>Movimentações</SheetTitle>
          {target && <p className="text-sm text-muted-foreground [overflow-wrap:anywhere]">{target.product.name} · {variantLabel(target.variant)}</p>}
        </SheetHeader>

        <div className="mt-6">
          {isLoading ? (
            <div className="space-y-2">{[1, 2, 3].map((i) => <Skeleton key={i} className="h-14 w-full" />)}</div>
          ) : isError ? (
            <QueryError error={error} onRetry={() => refetch()} what="as movimentações" />
          ) : movements.length === 0 ? (
            <p className="text-center text-muted-foreground py-12">Nenhuma movimentação registrada.</p>
          ) : (
            <ul className="space-y-2">
              {movements.map((m) => (
                <li key={m.id} className="flex items-start gap-3 p-3 rounded-lg border bg-card">
                  <Badge variant="secondary" className={cn('shrink-0 mt-0.5 text-xs', m.type === 'In' ? 'text-success' : 'text-destructive')}>
                    {m.type === 'In' ? 'Entrada' : 'Saída'}
                  </Badge>
                  <div className="flex-1 min-w-0">
                    <div className="flex items-center justify-between gap-2">
                      <span className="font-medium text-sm tabular-nums">{m.type === 'In' ? '+' : '−'}{formatQuantity(m.quantity)}</span>
                      <span className="text-xs text-muted-foreground shrink-0">{formatTimestamp(m.createdAt)}</span>
                    </div>
                    {m.reason && <p className="text-xs text-muted-foreground mt-0.5 break-words">{m.reason}</p>}
                    <p className="text-xs text-muted-foreground">{m.createdByUserName}</p>
                  </div>
                </li>
              ))}
            </ul>
          )}
        </div>
      </SheetContent>
    </Sheet>
  );
}
