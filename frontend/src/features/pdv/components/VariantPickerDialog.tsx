import { useEffect, useState } from 'react';
import { CheckCircle2 } from 'lucide-react';
import { toast } from 'sonner';
import { Button } from '@/components/ui/button';
import { Input } from '@/components/ui/input';
import { Label } from '@/components/ui/label';
import { Dialog, DialogContent, DialogDescription, DialogHeader, DialogTitle } from '@/components/ui/dialog';
import { cn, formatCurrency } from '@/lib/utils';
import { formatQuantity, parseQuantity, variantLabel, variantPrice, type CartItem } from '@/lib/pdv';
import type { Product, ProductVariant } from '@/types';

export default function VariantPickerDialog({ product, onClose, onAdd }: {
  product: Product | null;
  onClose: () => void;
  onAdd: (item: CartItem) => void;
}) {
  const [selected, setSelected] = useState<ProductVariant | null>(null);
  const [quantity, setQuantity] = useState('1');

  useEffect(() => { setSelected(null); setQuantity('1'); }, [product]);

  if (!product) return null;
  const variants = product.variants.filter((v) => v.isActive);

  const handleAdd = () => {
    if (!selected) return;
    const amount = parseQuantity(quantity);
    if (amount <= 0) { toast.error('Informe uma quantidade maior que zero.'); return; }
    onAdd({
      variantId: selected.id,
      productName: product.name,
      variantDescription: selected.attributeValues.length > 0 ? variantLabel(selected) : null,
      quantity: amount,
      unitPrice: variantPrice(product, selected),
      available: selected.stockQuantity,
    });
  };

  return (
    <Dialog open onOpenChange={(isOpen) => { if (!isOpen) onClose(); }}>
      <DialogContent className="max-w-md">
        <DialogHeader>
          <DialogTitle>{product.name}</DialogTitle>
          <DialogDescription>Escolha a variante.</DialogDescription>
        </DialogHeader>
        <div className="space-y-4">
          <div className="grid grid-cols-2 gap-2" role="radiogroup" aria-label="Variantes">
            {variants.map((v) => {
              const inStock = v.stockQuantity > 0;
              const isSelected = selected?.id === v.id;
              return (
                <button
                  key={v.id}
                  type="button"
                  role="radio"
                  aria-checked={isSelected}
                  disabled={!inStock}
                  onClick={() => setSelected(v)}
                  className={cn(
                    'relative flex flex-col items-start min-w-0 p-3 rounded-lg border text-left transition-colors',
                    isSelected ? 'border-primary bg-primary/5' : 'hover:border-primary/40',
                    !inStock && 'opacity-50 cursor-not-allowed',
                  )}
                >
                  <span className="font-medium text-sm max-w-full [overflow-wrap:anywhere]">{variantLabel(v)}</span>
                  <span className="text-xs text-muted-foreground">{formatCurrency(variantPrice(product, v))}</span>
                  <span className={cn('text-xs mt-1', inStock ? 'text-muted-foreground' : 'text-destructive')}>
                    {inStock ? `${formatQuantity(v.stockQuantity)} em estoque` : 'Sem estoque'}
                  </span>
                  {isSelected && <CheckCircle2 size={14} className="absolute top-2 right-2 text-primary" aria-hidden />}
                </button>
              );
            })}
          </div>
          <div>
            <Label htmlFor="variant-quantity">Quantidade</Label>
            <Input id="variant-quantity" inputMode="decimal" value={quantity} onChange={(e) => setQuantity(e.target.value)} className="mt-1" />
          </div>
          <div className="flex justify-end gap-2">
            <Button variant="outline" onClick={onClose}>Voltar</Button>
            <Button onClick={handleAdd} disabled={!selected} className="bg-accent text-accent-foreground hover:bg-accent/90">
              Adicionar ao carrinho
            </Button>
          </div>
        </div>
      </DialogContent>
    </Dialog>
  );
}
