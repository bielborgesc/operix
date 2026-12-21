import { useEffect, useState } from 'react';
import { Search, Plus, Pencil, Trash2, ChevronDown, ChevronUp, ArrowUpDown, History, AlertTriangle, Tags } from 'lucide-react';
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { toast } from 'sonner';
import PageHeader from '@/components/PageHeader';
import CategoriesDialog from '@/components/CategoriesDialog';
import ConfirmDialog from '@/components/ConfirmDialog';
import EmptyState from '@/components/EmptyState';
import QueryError from '@/components/QueryError';
import MoneyInput from '@/components/MoneyInput';
import { Button } from '@/components/ui/button';
import { Input } from '@/components/ui/input';
import { Label } from '@/components/ui/label';
import { Textarea } from '@/components/ui/textarea';
import { Badge } from '@/components/ui/badge';
import { Skeleton } from '@/components/ui/skeleton';
import { Select, SelectContent, SelectItem, SelectTrigger, SelectValue } from '@/components/ui/select';
import { Dialog, DialogContent, DialogDescription, DialogHeader, DialogTitle } from '@/components/ui/dialog';
import { Sheet, SheetContent, SheetHeader, SheetTitle } from '@/components/ui/sheet';
import api from '@/lib/axios';
import { getApiErrorMessage } from '@/lib/api-error';
import { formatTimestamp } from '@/lib/date';
import { cn, formatCurrency, formatPtBR, parseMoneyPtBR } from '@/lib/utils';
import { formatQuantity, parseQuantity, variantLabel } from '@/lib/pdv';
import { canDeleteVariant, hasLowStock, isLowStock, stockAfterAdjustment, totalStock } from '@/lib/stock';
import { usePermissions } from '@/hooks/use-permissions';
import { useSingleSubmit } from '@/hooks/useSingleSubmit';
import { useCompanyStore } from '@/stores/companyStore';
import type { PagedResponse, Product, ProductCategory, ProductVariant, StockMovement, StockMovementType } from '@/types';

/** A variant together with the product it belongs to, for the dialogs that act on one variant. */
interface VariantTarget {
  product: Product;
  variant: ProductVariant;
}

function ActiveCheckbox({ id, checked, onChange }: { id: string; checked: boolean; onChange: (checked: boolean) => void }) {
  return (
    <label htmlFor={id} className="flex items-center gap-2 text-sm cursor-pointer select-none">
      <input
        id={id}
        type="checkbox"
        checked={checked}
        onChange={(e) => onChange(e.target.checked)}
        className="h-4 w-4 rounded border-input accent-primary"
      />
      Ativo (aparece no PDV)
    </label>
  );
}

// ── Product dialog ───────────────────────────────────────────────────────────

interface ProductForm {
  name: string;
  categoryId: string;
  basePrice: string;
  costPrice: string;
  description: string;
  isActive: boolean;
}

function toProductForm(product: Product | null): ProductForm {
  return {
    name: product?.name ?? '',
    categoryId: product?.categoryId ?? '',
    basePrice: product ? formatPtBR(product.basePrice) : '',
    costPrice: product?.costPrice != null ? formatPtBR(product.costPrice) : '',
    description: product?.description ?? '',
    isActive: product?.isActive ?? true,
  };
}

function ProductDialog({ open, product, categories, showCost, onClose }: {
  open: boolean;
  /** Null creates a product. */
  product: Product | null;
  categories: ProductCategory[];
  /** Technicians neither see nor send the cost price. */
  showCost: boolean;
  onClose: () => void;
}) {
  const qc = useQueryClient();
  const [form, setForm] = useState<ProductForm>(() => toProductForm(product));

  useEffect(() => { if (open) setForm(toProductForm(product)); }, [open, product]);

  const saveMutation = useMutation({
    mutationFn: () => {
      const body = {
        name: form.name.trim(),
        categoryId: form.categoryId || null,
        basePrice: parseMoneyPtBR(form.basePrice),
        description: form.description.trim() || null,
        isActive: form.isActive,
        ...(showCost && { costPrice: form.costPrice.trim() ? parseMoneyPtBR(form.costPrice) : null }),
      };
      return product ? api.put(`/api/products/${product.id}`, body) : api.post('/api/products', body);
    },
    onSuccess: () => {
      qc.invalidateQueries({ queryKey: ['products'] });
      toast.success(product ? 'Produto atualizado.' : 'Produto criado. Ele já tem uma variante padrão; adicione outras se precisar.');
      onClose();
    },
    onError: (e) => toast.error(getApiErrorMessage(e, 'Erro ao salvar o produto.')),
  });
  const submitOnce = useSingleSubmit(saveMutation.isPending);

  const handleSubmit = () => {
    if (!form.name.trim()) { toast.error('Informe o nome do produto.'); return; }
    if (parseMoneyPtBR(form.basePrice) <= 0) { toast.error('O preço de venda deve ser maior que zero.'); return; }
    if (showCost && form.costPrice.trim() && parseMoneyPtBR(form.costPrice) <= 0) {
      toast.error('O preço de custo deve ser maior que zero. Deixe em branco se não souber.');
      return;
    }
    submitOnce(() => saveMutation.mutateAsync());
  };

  const set = <K extends keyof ProductForm>(key: K, value: ProductForm[K]) => setForm((f) => ({ ...f, [key]: value }));

  return (
    <Dialog open={open} onOpenChange={(isOpen) => { if (!isOpen) onClose(); }}>
      <DialogContent className="max-w-lg max-h-[90vh] overflow-y-auto">
        <DialogHeader>
          <DialogTitle>{product ? 'Editar produto' : 'Novo produto'}</DialogTitle>
          <DialogDescription>
            {product ? 'As variantes ficam na lista de produtos.' : 'O produto nasce com uma variante padrão, com estoque zero.'}
          </DialogDescription>
        </DialogHeader>

        <form className="space-y-4" onSubmit={(e) => { e.preventDefault(); handleSubmit(); }}>
          <div>
            <Label htmlFor="product-name">Nome</Label>
            <Input id="product-name" value={form.name} onChange={(e) => set('name', e.target.value)} placeholder="Ex.: Camiseta básica" className="mt-1" autoFocus />
          </div>

          <div className={cn('grid grid-cols-1 gap-4', showCost && 'sm:grid-cols-2')}>
            <div>
              <Label htmlFor="product-price">Preço de venda</Label>
              <MoneyInput id="product-price" value={form.basePrice} onChange={(e) => set('basePrice', e.target.value)} className="mt-1" />
            </div>
            {showCost && (
              <div>
                <Label htmlFor="product-cost">Preço de custo (opcional)</Label>
                <MoneyInput id="product-cost" value={form.costPrice} onChange={(e) => set('costPrice', e.target.value)} className="mt-1" />
              </div>
            )}
          </div>

          <div>
            <Label htmlFor="product-category">Categoria</Label>
            <Select value={form.categoryId || 'none'} onValueChange={(v) => set('categoryId', v === 'none' ? '' : v)}>
              <SelectTrigger id="product-category" className="mt-1"><SelectValue /></SelectTrigger>
              <SelectContent>
                <SelectItem value="none">Sem categoria</SelectItem>
                {categories.map((c) => <SelectItem key={c.id} value={c.id}>{c.name}</SelectItem>)}
              </SelectContent>
            </Select>
          </div>

          <div>
            <Label htmlFor="product-description">Descrição (opcional)</Label>
            <Textarea id="product-description" value={form.description} onChange={(e) => set('description', e.target.value)} rows={2} className="mt-1 resize-none" />
          </div>

          <ActiveCheckbox id="product-active" checked={form.isActive} onChange={(checked) => set('isActive', checked)} />

          <div className="flex justify-end gap-2 pt-2">
            <Button type="button" variant="outline" onClick={onClose}>Voltar</Button>
            <Button type="submit" disabled={saveMutation.isPending} className="bg-accent text-accent-foreground hover:bg-accent/90">
              {saveMutation.isPending ? 'Salvando...' : 'Salvar'}
            </Button>
          </div>
        </form>
      </DialogContent>
    </Dialog>
  );
}

// ── Variant dialog ───────────────────────────────────────────────────────────

interface AttributePair {
  attributeName: string;
  value: string;
}

interface VariantForm {
  sku: string;
  priceOverride: string;
  /** Only used when creating: later changes go through "Ajustar estoque", which keeps the reason. */
  initialStock: string;
  minStockAlert: string;
  isActive: boolean;
  attributes: AttributePair[];
}

function toVariantForm(variant: ProductVariant | null): VariantForm {
  return {
    sku: variant?.sku ?? '',
    priceOverride: variant?.priceOverride != null ? formatPtBR(variant.priceOverride) : '',
    initialStock: '',
    minStockAlert: variant ? formatQuantity(variant.minStockAlert) : '',
    isActive: variant?.isActive ?? true,
    attributes: variant?.attributeValues.map((a) => ({ attributeName: a.attributeName, value: a.value })) ?? [],
  };
}

function VariantDialog({ product, variant, onClose, onAdjustStock }: {
  /** Null keeps the dialog closed. */
  product: Product | null;
  /** Null adds a variant to the product. */
  variant: ProductVariant | null;
  onClose: () => void;
  onAdjustStock: (target: VariantTarget) => void;
}) {
  const qc = useQueryClient();
  const [form, setForm] = useState<VariantForm>(() => toVariantForm(variant));

  useEffect(() => { if (product) setForm(toVariantForm(variant)); }, [product, variant]);

  const saveMutation = useMutation({
    mutationFn: async (target: Product) => {
      const body = {
        sku: form.sku.trim() || null,
        priceOverride: form.priceOverride.trim() ? parseMoneyPtBR(form.priceOverride) : null,
        minStockAlert: parseQuantity(form.minStockAlert),
        isActive: form.isActive,
        attributes: form.attributes
          .map((a) => ({ attributeName: a.attributeName.trim(), value: a.value.trim() }))
          .filter((a) => a.attributeName && a.value),
      };
      if (variant) await api.put(`/api/products/${target.id}/variants/${variant.id}`, body);
      else await api.post(`/api/products/${target.id}/variants`, { ...body, stockQuantity: parseQuantity(form.initialStock) });
    },
    onSuccess: () => {
      qc.invalidateQueries({ queryKey: ['products'] });
      toast.success(variant ? 'Variante atualizada.' : 'Variante adicionada.');
      onClose();
    },
    onError: (e) => toast.error(getApiErrorMessage(e, 'Erro ao salvar a variante.')),
  });
  const submitOnce = useSingleSubmit(saveMutation.isPending);

  if (!product) return null;

  const handleSubmit = () => {
    if (form.priceOverride.trim() && parseMoneyPtBR(form.priceOverride) <= 0) {
      toast.error('O preço deve ser maior que zero. Deixe em branco para usar o preço do produto.');
      return;
    }
    if (parseQuantity(form.initialStock) < 0 || parseQuantity(form.minStockAlert) < 0) {
      toast.error('Estoque não pode ser negativo.');
      return;
    }
    submitOnce(() => saveMutation.mutateAsync(product));
  };

  const set = <K extends keyof VariantForm>(key: K, value: VariantForm[K]) => setForm((f) => ({ ...f, [key]: value }));
  const updateAttribute = (index: number, change: Partial<AttributePair>) =>
    set('attributes', form.attributes.map((a, i) => (i === index ? { ...a, ...change } : a)));

  return (
    <Dialog open onOpenChange={(isOpen) => { if (!isOpen) onClose(); }}>
      <DialogContent className="max-w-lg max-h-[90vh] overflow-y-auto">
        <DialogHeader>
          <DialogTitle>{variant ? 'Editar variante' : 'Nova variante'}</DialogTitle>
          <DialogDescription>{product.name}</DialogDescription>
        </DialogHeader>

        <form className="space-y-4" onSubmit={(e) => { e.preventDefault(); handleSubmit(); }}>
          <fieldset>
            <div className="flex items-center justify-between mb-2">
              <legend className="text-sm font-medium">Atributos</legend>
              <Button type="button" variant="outline" size="sm" onClick={() => set('attributes', [...form.attributes, { attributeName: '', value: '' }])}>
                <Plus size={13} className="mr-1" /> Atributo
              </Button>
            </div>
            {form.attributes.length === 0 ? (
              <p className="text-sm text-muted-foreground">Sem atributos, a variante aparece como "Padrão". Use para Cor, Tamanho etc.</p>
            ) : (
              <div className="space-y-2">
                {form.attributes.map((attribute, index) => (
                  <div key={index} className="flex items-center gap-2">
                    <Input aria-label={`Nome do atributo ${index + 1}`} value={attribute.attributeName} onChange={(e) => updateAttribute(index, { attributeName: e.target.value })} placeholder="Ex.: Cor" className="flex-1" />
                    <Input aria-label={`Valor do atributo ${index + 1}`} value={attribute.value} onChange={(e) => updateAttribute(index, { value: e.target.value })} placeholder="Ex.: Azul" className="flex-1" />
                    <Button
                      type="button" variant="ghost" size="icon" className="h-9 w-9 shrink-0 text-destructive"
                      aria-label={`Remover atributo ${index + 1}`}
                      onClick={() => set('attributes', form.attributes.filter((_, i) => i !== index))}
                    >
                      <Trash2 size={14} />
                    </Button>
                  </div>
                ))}
              </div>
            )}
          </fieldset>

          <div className="grid grid-cols-1 sm:grid-cols-2 gap-4">
            <div>
              <Label htmlFor="variant-price">Preço (opcional)</Label>
              <MoneyInput id="variant-price" value={form.priceOverride} onChange={(e) => set('priceOverride', e.target.value)} placeholder={formatPtBR(product.basePrice)} className="mt-1" />
              <p className="text-xs text-muted-foreground mt-1">Em branco usa o preço do produto.</p>
            </div>
            <div>
              <Label htmlFor="variant-sku">SKU (opcional)</Label>
              <Input id="variant-sku" value={form.sku} onChange={(e) => set('sku', e.target.value.toUpperCase())} maxLength={60} autoComplete="off" autoCapitalize="characters" spellCheck={false} className="mt-1" />
            </div>
            {variant ? (
              <div>
                <span className="text-sm font-medium">Estoque atual</span>
                <div className="mt-1 flex items-center gap-2">
                  <span className="text-lg font-semibold tabular-nums">{formatQuantity(variant.stockQuantity)}</span>
                  <Button type="button" variant="outline" size="sm" onClick={() => { onClose(); onAdjustStock({ product, variant }); }}>
                    Ajustar estoque
                  </Button>
                </div>
              </div>
            ) : (
              <div>
                <Label htmlFor="variant-initial-stock">Estoque inicial</Label>
                <Input id="variant-initial-stock" inputMode="decimal" value={form.initialStock} onChange={(e) => set('initialStock', e.target.value)} placeholder="0" className="mt-1" />
              </div>
            )}
            <div>
              <Label htmlFor="variant-min-stock">Avisar quando chegar a</Label>
              <Input id="variant-min-stock" inputMode="decimal" value={form.minStockAlert} onChange={(e) => set('minStockAlert', e.target.value)} placeholder="0" className="mt-1" />
              <p className="text-xs text-muted-foreground mt-1">Zero desliga o aviso de estoque baixo.</p>
            </div>
          </div>

          <ActiveCheckbox id="variant-active" checked={form.isActive} onChange={(checked) => set('isActive', checked)} />

          <div className="flex justify-end gap-2 pt-2">
            <Button type="button" variant="outline" onClick={onClose}>Voltar</Button>
            <Button type="submit" disabled={saveMutation.isPending} className="bg-accent text-accent-foreground hover:bg-accent/90">
              {saveMutation.isPending ? 'Salvando...' : 'Salvar'}
            </Button>
          </div>
        </form>
      </DialogContent>
    </Dialog>
  );
}

// ── Stock adjustment ─────────────────────────────────────────────────────────

function StockAdjustDialog({ target, onClose }: { target: VariantTarget | null; onClose: () => void }) {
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

// ── Stock movements ──────────────────────────────────────────────────────────

function MovementsSheet({ target, onClose }: { target: VariantTarget | null; onClose: () => void }) {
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

// ── Product card ─────────────────────────────────────────────────────────────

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

function ProductCard({
  product, canDelete, onEdit, onDelete, onAddVariant, onEditVariant, onDeleteVariant, onAdjustStock, onShowMovements,
}: ProductCardProps) {
  const [expanded, setExpanded] = useState(false);
  const variantCount = product.variants.length;
  const variantDeletable = canDeleteVariant(product);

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
          <Button variant="ghost" size="icon" className="h-8 w-8" aria-label={`Editar ${product.name}`} onClick={onEdit}>
            <Pencil size={15} />
          </Button>
          {canDelete && (
            <Button variant="ghost" size="icon" className="h-8 w-8 text-destructive" aria-label={`Excluir ${product.name}`} onClick={onDelete}>
              <Trash2 size={15} />
            </Button>
          )}
          <Button variant="ghost" size="icon" className="h-8 w-8" aria-label={expanded ? 'Recolher variantes' : 'Ver variantes'} onClick={() => setExpanded((v) => !v)}>
            {expanded ? <ChevronUp size={15} /> : <ChevronDown size={15} />}
          </Button>
        </div>
      </div>

      {expanded && (
        <div className="border-t bg-muted/30 px-4 pb-4 pt-3">
          <div className="relative overflow-x-auto">
            <table className="w-full text-sm">
              <thead>
                <tr className="text-left text-xs text-muted-foreground border-b">
                  <th className="pb-2 pr-4 font-medium">Variante</th>
                  <th className="pb-2 pr-4 font-medium hidden sm:table-cell">SKU</th>
                  <th className="pb-2 pr-4 font-medium">Preço</th>
                  <th className="pb-2 pr-4 font-medium">Estoque</th>
                  <th className="pb-2 font-medium text-right"><span className="sr-only">Ações</span></th>
                </tr>
              </thead>
              <tbody>
                {product.variants.map((v) => {
                  const label = `${product.name} ${variantLabel(v)}`;
                  return (
                    <tr key={v.id} className={cn('border-b last:border-0', !v.isActive && 'opacity-50')}>
                      <td className="py-2 pr-4 [overflow-wrap:anywhere]">{variantLabel(v)}</td>
                      <td className="py-2 pr-4 text-muted-foreground hidden sm:table-cell [overflow-wrap:anywhere]">{v.sku ?? '—'}</td>
                      <td className="py-2 pr-4">{formatCurrency(v.priceOverride ?? product.basePrice)}</td>
                      <td className={cn('py-2 pr-4 tabular-nums', isLowStock(v) && 'text-destructive font-semibold')}>
                        {formatQuantity(v.stockQuantity)}
                      </td>
                      <td className="py-2">
                        <div className="flex items-center justify-end gap-1">
                          <Button variant="ghost" size="icon" className="h-7 w-7" aria-label={`Ajustar estoque de ${label}`} onClick={() => onAdjustStock(v)}>
                            <ArrowUpDown size={13} />
                          </Button>
                          <Button variant="ghost" size="icon" className="h-7 w-7" aria-label={`Movimentações de ${label}`} onClick={() => onShowMovements(v)}>
                            <History size={13} />
                          </Button>
                          <Button variant="ghost" size="icon" className="h-7 w-7" aria-label={`Editar variante ${label}`} onClick={() => onEditVariant(v)}>
                            <Pencil size={13} />
                          </Button>
                          {canDelete && (
                            <Button
                              variant="ghost" size="icon" className="h-7 w-7 text-destructive"
                              aria-label={`Excluir variante ${label}`}
                              title={variantDeletable ? undefined : 'O produto precisa de pelo menos uma variante.'}
                              disabled={!variantDeletable}
                              onClick={() => onDeleteVariant(v)}
                            >
                              <Trash2 size={13} />
                            </Button>
                          )}
                        </div>
                      </td>
                    </tr>
                  );
                })}
              </tbody>
            </table>
          </div>
          <Button variant="outline" size="sm" className="mt-3" onClick={onAddVariant}>
            <Plus size={13} className="mr-1" /> Variante
          </Button>
        </div>
      )}
    </div>
  );
}

// ── Page ─────────────────────────────────────────────────────────────────────

type DeleteTarget = { kind: 'product'; product: Product } | ({ kind: 'variant' } & VariantTarget);

export default function EstoquePage() {
  const qc = useQueryClient();
  const { companyId } = useCompanyStore();
  const { canDeleteProducts, canViewCosts } = usePermissions();

  const [search, setSearch] = useState('');
  const [debouncedSearch, setDebouncedSearch] = useState('');
  const [categoryFilter, setCategoryFilter] = useState('all');
  const [page, setPage] = useState(1);

  // Dialogs keep ids, not snapshots, so they always show the product as last loaded.
  const [productDialog, setProductDialog] = useState<{ productId: string | null } | null>(null);
  const [variantDialog, setVariantDialog] = useState<{ productId: string; variantId: string | null } | null>(null);
  const [adjustTarget, setAdjustTarget] = useState<VariantTarget | null>(null);
  const [movementsTarget, setMovementsTarget] = useState<VariantTarget | null>(null);
  const [deleteTarget, setDeleteTarget] = useState<DeleteTarget | null>(null);
  const [categoriesOpen, setCategoriesOpen] = useState(false);

  useEffect(() => {
    const t = setTimeout(() => { setDebouncedSearch(search.trim()); setPage(1); }, 400);
    return () => clearTimeout(t);
  }, [search]);

  const { data: categories = [] } = useQuery({
    queryKey: ['product-categories', companyId],
    queryFn: async () => {
      const res = await api.get<{ data: ProductCategory[] }>('/api/product-categories');
      return res.data.data;
    },
  });

  // A deleted category cannot stay selected in the filter.
  useEffect(() => {
    if (categoryFilter !== 'all' && !categories.some((c) => c.id === categoryFilter)) setCategoryFilter('all');
  }, [categories, categoryFilter]);

  const productsQuery = useQuery({
    queryKey: ['products', companyId, debouncedSearch, categoryFilter, page],
    queryFn: async () => {
      const res = await api.get<{ data: PagedResponse<Product> }>('/api/products', {
        params: {
          search: debouncedSearch || undefined,
          categoryId: categoryFilter !== 'all' ? categoryFilter : undefined,
          page,
          pageSize: 20,
        },
      });
      return res.data.data;
    },
    placeholderData: (prev) => prev,
  });
  const products = productsQuery.data?.items ?? [];
  const totalPages = productsQuery.data?.totalPages ?? 1;
  const findProduct = (id: string | null | undefined) => products.find((p) => p.id === id) ?? null;

  const deleteMutation = useMutation({
    mutationFn: (target: DeleteTarget) =>
      target.kind === 'product'
        ? api.delete(`/api/products/${target.product.id}`)
        : api.delete(`/api/products/${target.product.id}/variants/${target.variant.id}`),
    onSuccess: (_, target) => {
      qc.invalidateQueries({ queryKey: ['products'] });
      toast.success(target.kind === 'product' ? 'Produto excluído.' : 'Variante excluída.');
    },
    onError: (e) => toast.error(getApiErrorMessage(e, 'Erro ao excluir.')),
  });

  const variantDialogProduct = findProduct(variantDialog?.productId);
  const variantDialogVariant = variantDialogProduct?.variants.find((v) => v.id === variantDialog?.variantId) ?? null;
  const isFiltering = !!debouncedSearch || categoryFilter !== 'all';

  return (
    <div>
      <PageHeader
        title="Estoque"
        subtitle="Produtos, variantes e quantidades"
        action={
          <div className="flex flex-wrap gap-2">
            <Button variant="outline" onClick={() => setCategoriesOpen(true)}>
              <Tags size={16} className="mr-2" aria-hidden /> Categorias
            </Button>
            <Button onClick={() => setProductDialog({ productId: null })} className="bg-accent text-accent-foreground hover:bg-accent/90">
              <Plus size={16} className="mr-2" /> Novo produto
            </Button>
          </div>
        }
      />

      <div className="flex flex-col sm:flex-row gap-3 mb-6">
        <div className="relative flex-1">
          <Search size={15} className="absolute left-3 top-1/2 -translate-y-1/2 text-muted-foreground" aria-hidden />
          <Input type="search" aria-label="Buscar produto" value={search} onChange={(e) => setSearch(e.target.value)} placeholder="Buscar por nome ou SKU..." className="pl-9" />
        </div>
        <Select value={categoryFilter} onValueChange={(v) => { setCategoryFilter(v); setPage(1); }}>
          <SelectTrigger className="w-full sm:w-52" aria-label="Categoria"><SelectValue /></SelectTrigger>
          <SelectContent>
            <SelectItem value="all">Todas as categorias</SelectItem>
            {categories.map((c) => <SelectItem key={c.id} value={c.id}>{c.name}</SelectItem>)}
          </SelectContent>
        </Select>
      </div>

      {productsQuery.isLoading ? (
        <div className="space-y-3">{[1, 2, 3, 4].map((i) => <Skeleton key={i} className="h-[72px] w-full" />)}</div>
      ) : productsQuery.isError ? (
        <QueryError error={productsQuery.error} onRetry={() => productsQuery.refetch()} what="os produtos" />
      ) : products.length === 0 ? (
        <EmptyState
          message={isFiltering ? 'Nenhum produto encontrado.' : 'Nenhum produto cadastrado ainda.'}
          actionLabel={isFiltering ? undefined : 'Cadastrar produto'}
          onAction={isFiltering ? undefined : () => setProductDialog({ productId: null })}
        />
      ) : (
        <div className="space-y-3">
          {products.map((p) => (
            <ProductCard
              key={p.id}
              product={p}
              canDelete={canDeleteProducts}
              onEdit={() => setProductDialog({ productId: p.id })}
              onDelete={() => setDeleteTarget({ kind: 'product', product: p })}
              onAddVariant={() => setVariantDialog({ productId: p.id, variantId: null })}
              onEditVariant={(v) => setVariantDialog({ productId: p.id, variantId: v.id })}
              onDeleteVariant={(v) => setDeleteTarget({ kind: 'variant', product: p, variant: v })}
              onAdjustStock={(v) => setAdjustTarget({ product: p, variant: v })}
              onShowMovements={(v) => setMovementsTarget({ product: p, variant: v })}
            />
          ))}
        </div>
      )}

      {totalPages > 1 && (
        <div className="flex items-center justify-center gap-2 mt-6">
          <Button variant="outline" size="sm" disabled={page <= 1} onClick={() => setPage((p) => p - 1)}>Anterior</Button>
          <span className="text-sm text-muted-foreground">Página {page} de {totalPages}</span>
          <Button variant="outline" size="sm" disabled={page >= totalPages} onClick={() => setPage((p) => p + 1)}>Próxima</Button>
        </div>
      )}

      <ProductDialog
        open={!!productDialog}
        product={findProduct(productDialog?.productId)}
        categories={categories}
        showCost={canViewCosts}
        onClose={() => setProductDialog(null)}
      />

      <VariantDialog
        product={variantDialogProduct}
        variant={variantDialogVariant}
        onClose={() => setVariantDialog(null)}
        onAdjustStock={setAdjustTarget}
      />

      <CategoriesDialog open={categoriesOpen} onClose={() => setCategoriesOpen(false)} categories={categories} canDelete={canDeleteProducts} />

      <StockAdjustDialog target={adjustTarget} onClose={() => setAdjustTarget(null)} />

      <MovementsSheet target={movementsTarget} onClose={() => setMovementsTarget(null)} />

      <ConfirmDialog
        open={!!deleteTarget}
        onClose={() => setDeleteTarget(null)}
        onConfirm={() => { if (deleteTarget) deleteMutation.mutate(deleteTarget); setDeleteTarget(null); }}
        title={deleteTarget?.kind === 'variant' ? 'Excluir variante?' : 'Excluir produto?'}
        description={
          deleteTarget?.kind === 'variant'
            ? `A variante "${variantLabel(deleteTarget.variant)}" de ${deleteTarget.product.name} sai do estoque e do PDV. Não dá para desfazer.`
            : `${deleteTarget?.product.name ?? ''} e todas as variantes saem do estoque e do PDV. Produto que já foi vendido não pode ser excluído; nesse caso, desmarque "Ativo". Não dá para desfazer.`
        }
        confirmLabel="Excluir"
      />
    </div>
  );
}
