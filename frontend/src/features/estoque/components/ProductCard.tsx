import { useState } from 'react';
import { Plus, Pencil, Trash2, ChevronDown, ChevronUp, ArrowUpDown, History, AlertTriangle } from 'lucide-react';
import { Button } from '@/components/ui/button';
import { Badge } from '@/components/ui/badge';
import { cn, formatCurrency } from '@/lib/utils';
import { formatQuantity, variantLabel } from '@/lib/pdv';
import { canDeleteVariant, hasLowStock, isLowStock, totalStock } from '@/lib/stock';
import type { Product, ProductVariant } from '@/types';

interface ProductCardProps {
  product: Product;
  canDelete: boolean;
  onEdit: () => void;
  onDelete: () => void;
  onAddVariant: () => void;
  onEditVariant: (variant: ProductVariant) => void;
  onDeleteVariant: (variant: ProductVariant) => void;
  onAdjustStock: (variant: ProductVariant) => void;
  onShowMovements: (variant: ProductVariant) => void;
}

export default function ProductCard({
  product, canDelete, onEdit, onDelete, onAddVariant, onEditVariant, onDeleteVariant, onAdjustStock, onShowMovements,
}: ProductCardProps) {
  const [expanded, setExpanded] = useState(false);
  const variantCount = product.variants.length;
  const variantDeletable = canDeleteVariant(product);
  const variantActions = { onEditVariant, onDeleteVariant, onAdjustStock, onShowMovements };

  return (
    <div className={cn('bg-card rounded-lg border shadow-sm overflow-hidden', !product.isActive && 'opacity-60')}>
      <div className="flex items-center gap-3 p-4">
        <button
          type="button"
          className="flex-1 min-w-0 text-left"
          aria-expanded={expanded}
          onClick={() => setExpanded((v) => !v)}
        >
          <div className="flex items-center gap-2 flex-wrap">
            <span className="font-semibold text-sm truncate min-w-0 max-w-full" title={product.name}>{product.name}</span>
            {product.categoryName && (
              <Badge variant="secondary" className="text-xs min-w-0 max-w-full" title={product.categoryName}>
                <span className="truncate">{product.categoryName}</span>
              </Badge>
            )}
            {hasLowStock(product) && (
              <Badge variant="secondary" className="text-xs gap-1 text-destructive"><AlertTriangle size={10} aria-hidden /> Estoque baixo</Badge>
            )}
            {!product.isActive && <Badge variant="secondary" className="text-xs">Inativo</Badge>}
          </div>
          <p className="mt-1 text-xs text-muted-foreground">
            {formatCurrency(product.basePrice)} · {variantCount} {variantCount === 1 ? 'variante' : 'variantes'} · estoque {formatQuantity(totalStock(product))}
          </p>
        </button>

        <div className="flex items-center gap-1 shrink-0">
          <Button variant="ghost" size="icon" className="h-10 w-10" aria-label={`Editar ${product.name}`} onClick={onEdit}>
            <Pencil size={15} aria-hidden />
          </Button>
          {canDelete && (
            <Button variant="ghost" size="icon" className="h-10 w-10 text-destructive" aria-label={`Excluir ${product.name}`} onClick={onDelete}>
              <Trash2 size={15} aria-hidden />
            </Button>
          )}
          <Button variant="ghost" size="icon" className="h-10 w-10" aria-label={expanded ? 'Recolher variantes' : 'Ver variantes'} aria-expanded={expanded} onClick={() => setExpanded((v) => !v)}>
            {expanded ? <ChevronUp size={15} aria-hidden /> : <ChevronDown size={15} aria-hidden />}
          </Button>
        </div>
      </div>

      {expanded && (
        <div className="border-t bg-muted/30 px-4 pb-4 pt-3">
          <VariantCards product={product} canDelete={canDelete} variantDeletable={variantDeletable} actions={variantActions} />
          <VariantTable product={product} canDelete={canDelete} variantDeletable={variantDeletable} actions={variantActions} />
          <Button variant="outline" size="sm" className="mt-3" onClick={onAddVariant}>
            <Plus size={13} className="mr-1" aria-hidden /> Variante
          </Button>
        </div>
      )}
    </div>
  );
}

type VariantActions = Pick<ProductCardProps, 'onEditVariant' | 'onDeleteVariant' | 'onAdjustStock' | 'onShowMovements'>;

interface VariantListProps {
  product: Product;
  canDelete: boolean;
  variantDeletable: boolean;
  actions: VariantActions;
}

function VariantButtons({ product, variant, canDelete, variantDeletable, actions }: Omit<VariantListProps, 'product'> & { product: Product; variant: ProductVariant }) {
  const label = `${product.name} ${variantLabel(variant)}`;
  return (
    <div className="flex items-center justify-end gap-1">
      <Button variant="ghost" size="icon" className="h-10 w-10" aria-label={`Ajustar estoque de ${label}`} title="Ajustar estoque" onClick={() => actions.onAdjustStock(variant)}>
        <ArrowUpDown size={14} aria-hidden />
      </Button>
      <Button variant="ghost" size="icon" className="h-10 w-10" aria-label={`Movimentações de ${label}`} title="Movimentações" onClick={() => actions.onShowMovements(variant)}>
        <History size={14} aria-hidden />
      </Button>
      <Button variant="ghost" size="icon" className="h-10 w-10" aria-label={`Editar variante ${label}`} title="Editar" onClick={() => actions.onEditVariant(variant)}>
        <Pencil size={14} aria-hidden />
      </Button>
      {canDelete && (
        <Button
          variant="ghost" size="icon" className="h-10 w-10 text-destructive"
          aria-label={`Excluir variante ${label}`}
          title={variantDeletable ? 'Excluir' : 'O produto precisa de pelo menos uma variante.'}
          disabled={!variantDeletable}
          onClick={() => actions.onDeleteVariant(variant)}
        >
          <Trash2 size={14} aria-hidden />
        </Button>
      )}
    </div>
  );
}

function VariantCards({ product, ...rest }: VariantListProps) {
  return (
    <ul className="divide-y md:hidden">
      {product.variants.map((v) => (
        <li key={v.id} className={cn('py-3 first:pt-0', !v.isActive && 'opacity-50')}>
          <div className="flex items-baseline justify-between gap-3">
            <p className="min-w-0 text-sm font-medium [overflow-wrap:anywhere]">{variantLabel(v)}</p>
            <p className="shrink-0 text-sm tabular-nums">{formatCurrency(v.priceOverride ?? product.basePrice)}</p>
          </div>
          <div className="mt-1 flex items-center justify-between gap-2">
            <p className="min-w-0 text-xs text-muted-foreground [overflow-wrap:anywhere]">
              <span className={cn('tabular-nums', isLowStock(v) && 'font-semibold text-destructive')}>Estoque {formatQuantity(v.stockQuantity)}</span>
              {v.sku && <> · {v.sku}</>}
            </p>
            <VariantButtons product={product} variant={v} {...rest} />
          </div>
        </li>
      ))}
    </ul>
  );
}

function VariantTable({ product, ...rest }: VariantListProps) {
  return (
    <div className="relative hidden overflow-x-auto md:block">
      <table className="w-full text-sm">
        <thead>
          <tr className="border-b text-left text-xs text-muted-foreground">
            <th className="pb-2 pr-4 font-medium">Variante</th>
            <th className="pb-2 pr-4 font-medium">SKU</th>
            <th className="pb-2 pr-4 text-right font-medium">Preço</th>
            <th className="pb-2 pr-4 text-right font-medium">Estoque</th>
            <th className="pb-2 text-right font-medium"><span className="sr-only">Ações</span></th>
          </tr>
        </thead>
        <tbody>
          {product.variants.map((v) => (
            <tr key={v.id} className={cn('border-b last:border-0', !v.isActive && 'opacity-50')}>
              <td className="py-1.5 pr-4 [overflow-wrap:anywhere]">{variantLabel(v)}</td>
              <td className="py-1.5 pr-4 text-muted-foreground [overflow-wrap:anywhere]">{v.sku ?? '—'}</td>
              <td className="py-1.5 pr-4 text-right tabular-nums">{formatCurrency(v.priceOverride ?? product.basePrice)}</td>
              <td className={cn('py-1.5 pr-4 text-right tabular-nums', isLowStock(v) && 'font-semibold text-destructive')}>
                {formatQuantity(v.stockQuantity)}
              </td>
              <td className="py-1.5"><VariantButtons product={product} variant={v} {...rest} /></td>
            </tr>
          ))}
        </tbody>
      </table>
    </div>
  );
}
