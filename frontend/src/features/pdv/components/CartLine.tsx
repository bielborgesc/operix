import { useEffect, useState } from 'react';
import { Trash2, Plus, Minus } from 'lucide-react';
import { toast } from 'sonner';
import { Button } from '@/components/ui/button';
import { Input } from '@/components/ui/input';
import { formatCurrency } from '@/lib/utils';
import { formatQuantity, parseQuantity, type CartItem } from '@/lib/pdv';

export default function CartLine({ item, onQuantityChange, onRemove }: {
  item: CartItem;
  onQuantityChange: (quantity: number) => void;
  onRemove: () => void;
}) {
  const [text, setText] = useState(formatQuantity(item.quantity));

  useEffect(() => { setText(formatQuantity(item.quantity)); }, [item.quantity]);

  const commit = () => {
    const quantity = parseQuantity(text);
    if (quantity <= 0) { setText(formatQuantity(item.quantity)); return; }
    if (quantity > item.available) {
      toast.error(`Só há ${formatQuantity(item.available)} em estoque.`);
      setText(formatQuantity(item.quantity));
      return;
    }
    onQuantityChange(quantity);
  };

  const name = item.variantDescription ? `${item.productName} (${item.variantDescription})` : item.productName;

  return (
    <li className="flex items-center gap-2 py-2 border-b last:border-0">
      <div className="flex-1 min-w-0">
        <p className="text-sm font-medium truncate" title={item.productName}>{item.productName}</p>
        {item.variantDescription && <p className="text-xs text-muted-foreground truncate" title={item.variantDescription}>{item.variantDescription}</p>}
        <p className="text-xs text-muted-foreground">{formatCurrency(item.unitPrice)} cada</p>
      </div>
      <div className="flex items-center gap-1 shrink-0">
        <Button
          type="button" variant="outline" size="icon" className="h-10 w-10"
          aria-label={`Diminuir ${name}`}
          disabled={item.quantity <= 1}
          onClick={() => onQuantityChange(item.quantity - 1)}
        >
          <Minus size={12} />
        </Button>
        <Input
          aria-label={`Quantidade de ${name}`}
          inputMode="decimal"
          value={text}
          onChange={(e) => setText(e.target.value)}
          onBlur={commit}
          onKeyDown={(e) => { if (e.key === 'Enter') commit(); }}
          className="h-10 w-14 text-center text-sm px-1"
        />
        <Button
          type="button" variant="outline" size="icon" className="h-10 w-10"
          aria-label={`Aumentar ${name}`}
          disabled={item.quantity + 1 > item.available}
          onClick={() => onQuantityChange(item.quantity + 1)}
        >
          <Plus size={12} />
        </Button>
      </div>
      <Button
        type="button" variant="ghost" size="icon" className="h-10 w-10 text-destructive shrink-0"
        aria-label={`Tirar ${name} do carrinho`}
        onClick={onRemove}
      >
        <Trash2 size={13} />
      </Button>
    </li>
  );
}
