import { useEffect, useState } from 'react';
import { useMutation, useQueryClient } from '@tanstack/react-query';
import { toast } from 'sonner';
import { Button } from '@/components/ui/button';
import { Input } from '@/components/ui/input';
import { Label } from '@/components/ui/label';
import { Dialog, DialogContent, DialogDescription, DialogHeader, DialogTitle } from '@/components/ui/dialog';
import api from '@/lib/axios';
import { getApiErrorMessage } from '@/lib/api-error';
import { cn } from '@/lib/utils';
import { formatQuantity, parseQuantity, variantLabel } from '@/lib/pdv';
import { stockAfterAdjustment } from '@/lib/stock';
import { useSingleSubmit } from '@/hooks/useSingleSubmit';
import type { StockMovementType } from '@/types';

import type { VariantTarget } from '../types';

export default function StockAdjustDialog({ target, onClose }: { target: VariantTarget | null; onClose: () => void }) {
  const qc = useQueryClient();
  const [type, setType] = useState<StockMovementType>('In');
  const [quantityText, setQuantityText] = useState('');
  const [reason, setReason] = useState('');

  useEffect(() => { if (target) { setType('In'); setQuantityText(''); setReason(''); } }, [target]);

  const quantity = parseQuantity(quantityText);

  const adjustMutation = useMutation({
    mutationFn: ({ product, variant }: VariantTarget) =>
      api.post(`/api/products/${product.id}/variants/${variant.id}/stock-adjust`, { type, quantity, reason: reason.trim() }),
    onSuccess: () => {
      qc.invalidateQueries({ queryKey: ['products'] });
      qc.invalidateQueries({ queryKey: ['stock-movements'] });
      toast.success('Estoque ajustado.');
      onClose();
    },
    onError: (e) => toast.error(getApiErrorMessage(e, 'Erro ao ajustar o estoque.')),
  });
  const submitOnce = useSingleSubmit(adjustMutation.isPending);

  if (!target) return null;
  const current = target.variant.stockQuantity;
  const after = stockAfterAdjustment(current, type, quantity);

  const handleSubmit = () => {
    if (quantity <= 0) { toast.error('Informe uma quantidade maior que zero.'); return; }
    if (after < 0) { toast.error(`Só há ${formatQuantity(current)} em estoque.`); return; }
    if (!reason.trim()) { toast.error('Informe o motivo do ajuste.'); return; }
    submitOnce(() => adjustMutation.mutateAsync(target));
  };

  return (
    <Dialog open onOpenChange={(isOpen) => { if (!isOpen) onClose(); }}>
      <DialogContent className="max-w-md">
        <DialogHeader>
          <DialogTitle>Ajustar estoque</DialogTitle>
          <DialogDescription>{target.product.name} · {variantLabel(target.variant)}</DialogDescription>
        </DialogHeader>

        <form className="space-y-4" onSubmit={(e) => { e.preventDefault(); handleSubmit(); }}>
          <div className="grid grid-cols-2 gap-1 rounded-lg bg-muted p-1" role="radiogroup" aria-label="Tipo de ajuste">
            {(['In', 'Out'] as const).map((option) => (
              <button
                key={option}
                type="button"
                role="radio"
                aria-checked={type === option}
                onClick={() => setType(option)}
                className={cn(
                  'rounded-md py-1.5 text-sm font-medium transition-colors',
                  type === option ? 'bg-card shadow-sm text-foreground' : 'text-muted-foreground hover:text-foreground',
                )}
              >
                {option === 'In' ? 'Entrada' : 'Saída'}
              </button>
            ))}
          </div>

          <div>
            <Label htmlFor="adjust-quantity">Quantidade</Label>
            <Input id="adjust-quantity" inputMode="decimal" value={quantityText} onChange={(e) => setQuantityText(e.target.value)} placeholder="0" className="mt-1" autoFocus />
          </div>

          <div>
            <Label htmlFor="adjust-reason">Motivo</Label>
            <Input
              id="adjust-reason"
              value={reason}
              onChange={(e) => setReason(e.target.value)}
              placeholder={type === 'In' ? 'Ex.: chegada do fornecedor' : 'Ex.: peça com defeito'}
              className="mt-1"
            />
          </div>

          <p role="status" className={cn('rounded-lg px-4 py-3 text-sm border', after < 0 ? 'bg-destructive/10 border-destructive/30' : 'bg-muted/40')}>
            Estoque: <strong className="tabular-nums">{formatQuantity(current)}</strong>
            {quantity > 0 && <> → <strong className="tabular-nums">{formatQuantity(after)}</strong>{after < 0 && ' (não pode ficar negativo)'}</>}
          </p>

          <div className="flex justify-end gap-2">
            <Button type="button" variant="outline" onClick={onClose}>Voltar</Button>
            <Button type="submit" disabled={adjustMutation.isPending || after < 0} className="bg-accent text-accent-foreground hover:bg-accent/90">
              {adjustMutation.isPending ? 'Salvando...' : 'Confirmar ajuste'}
            </Button>
          </div>
        </form>
      </DialogContent>
    </Dialog>
  );
}
