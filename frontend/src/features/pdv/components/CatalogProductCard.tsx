import { AlertTriangle } from 'lucide-react';
import { Badge } from '@/components/ui/badge';
import { cn, formatCurrency } from '@/lib/utils';
import { sellableVariants } from '@/lib/pdv';
import type { Product } from '@/types';

export default function CatalogProductCard({ product, onSelect }: { product: Product; onSelect: (product: Product) => void }) {
  const outOfStock = sellableVariants(product).length === 0;
  const activeVariants = product.variants.filter((v) => v.isActive);

  return (
    <button
      type="button"
      onClick={() => onSelect(product)}
      disabled={outOfStock}
      className={cn(
        'bg-card rounded-lg border p-3 text-left transition-shadow w-full min-w-0',
        'hover:border-primary/40 hover:shadow-md',
        outOfStock && 'opacity-50 cursor-not-allowed hover:shadow-none',
      )}
    >
      {product.categoryName && (
        <Badge variant="secondary" className="text-[10px] mb-1.5 max-w-full" title={product.categoryName}>
          <span className="truncate">{product.categoryName}</span>
        </Badge>
      )}
      <p className="font-semibold text-sm leading-tight line-clamp-2 [overflow-wrap:anywhere]" title={product.name}>{product.name}</p>
      <p className="text-primary font-bold text-sm mt-1">{formatCurrency(product.basePrice)}</p>
      {outOfStock ? (
        <p className="text-[11px] text-destructive mt-1 flex items-center gap-1"><AlertTriangle size={10} aria-hidden /> Sem estoque</p>
      ) : activeVariants.length > 1 && (
        <p className="text-[11px] text-muted-foreground mt-1">{activeVariants.length} variantes</p>
      )}
    </button>
  );
}
