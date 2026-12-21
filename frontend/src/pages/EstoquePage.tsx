import { useState, useEffect } from 'react';
import {
  Search, Plus, Pencil, Trash2, ChevronDown, ChevronUp,
  ArrowUpDown, History, Package, AlertTriangle,
} from 'lucide-react';
import { useQuery, useMutation, useQueryClient } from '@tanstack/react-query';
import PageHeader from '@/components/PageHeader';
import ConfirmDialog from '@/components/ConfirmDialog';
import EmptyState from '@/components/EmptyState';
import { Button } from '@/components/ui/button';
import { Input } from '@/components/ui/input';
import { Label } from '@/components/ui/label';
import { Textarea } from '@/components/ui/textarea';
import { Switch } from '@/components/ui/switch';
import { Select, SelectContent, SelectItem, SelectTrigger, SelectValue } from '@/components/ui/select';
import { Dialog, DialogContent, DialogHeader, DialogTitle } from '@/components/ui/dialog';
import { Sheet, SheetContent, SheetHeader, SheetTitle } from '@/components/ui/sheet';
import { RadioGroup, RadioGroupItem } from '@/components/ui/radio-group';
import { Skeleton } from '@/components/ui/skeleton';
import { Badge } from '@/components/ui/badge';
import { cn, formatCurrency } from '@/lib/utils';
import { toast } from 'sonner';
import api from '@/lib/axios';
import { useCompanyStore } from '@/stores/companyStore';
import type {
  ProductCategory,
  ProductResponse,
  VariantResponse,
  StockMovementResponse,
  StockAdjustRequest,
  PagedResponse,
} from '@/types';

// ── Helpers ────────────────────────────────────────────────────────────────────

function variantLabel(v: VariantResponse): string {
  if (v.attributeValues.length === 0) return 'Padrão';
  return v.attributeValues.map((a) => a.value).join(' / ');
}

function hasLowStock(product: ProductResponse): boolean {
  return product.variants.some(
    (v) => v.minStockAlert > 0 && v.stockQuantity <= v.minStockAlert
  );
}

function totalStock(product: ProductResponse): number {
  return product.variants.reduce((sum, v) => sum + v.stockQuantity, 0);
}

// ── Forms ──────────────────────────────────────────────────────────────────────

interface ProductForm {
  name: string;
  categoryId: string;
  basePrice: string;
  costPrice: string;
  description: string;
  isActive: boolean;
}

const emptyProductForm = (): ProductForm => ({
  name: '',
  categoryId: '',
  basePrice: '',
  costPrice: '',
  description: '',
  isActive: true,
});

function fromProduct(p: ProductResponse): ProductForm {
  return {
    name: p.name,
    categoryId: p.categoryId ?? '',
    basePrice: p.basePrice.toString(),
    costPrice: p.costPrice?.toString() ?? '',
    description: p.description ?? '',
    isActive: p.isActive,
  };
}

interface AttributePair {
  attributeName: string;
  value: string;
}

interface VariantForm {
  sku: string;
  priceOverride: string;
  stockQuantity: string;
  minStockAlert: string;
  isActive: boolean;
  attributes: AttributePair[];
}

const emptyVariantForm = (): VariantForm => ({
  sku: '',
  priceOverride: '',
  stockQuantity: '0',
  minStockAlert: '0',
  isActive: true,
  attributes: [],
});

function fromVariant(v: VariantResponse): VariantForm {
  return {
    sku: v.sku ?? '',
    priceOverride: v.priceOverride?.toString() ?? '',
    stockQuantity: v.stockQuantity.toString(),
    minStockAlert: v.minStockAlert.toString(),
    isActive: v.isActive,
    attributes: v.attributeValues.map((av) => ({
      attributeName: av.attributeName,
      value: av.value,
    })),
  };
}

interface StockAdjustForm {
  quantity: string;
  type: 'In' | 'Out';
  reason: string;
}

const emptyStockAdjustForm = (): StockAdjustForm => ({
  quantity: '',
  type: 'In',
  reason: '',
});

// ── Sub-components ─────────────────────────────────────────────────────────────

function ProductSkeleton() {
  return (
    <div className="space-y-3">
      {[1, 2, 3, 4].map((i) => (
        <div key={i} className="bg-white rounded-[10px] border border-border p-4">
          <div className="flex items-center justify-between">
            <div className="space-y-2">
              <Skeleton className="h-5 w-48" />
              <Skeleton className="h-4 w-32" />
            </div>
            <Skeleton className="h-8 w-24" />
          </div>
        </div>
      ))}
    </div>
  );
}

// ── Modals ─────────────────────────────────────────────────────────────────────

interface ProductModalProps {
  open: boolean;
  onClose: () => void;
  product: ProductResponse | null;
  categories: ProductCategory[];
  onVariantAdd: (product: ProductResponse) => void;
  onVariantEdit: (product: ProductResponse, variant: VariantResponse) => void;
  onVariantDelete: (product: ProductResponse, variant: VariantResponse) => void;
  onVariantStockAdjust: (product: ProductResponse, variant: VariantResponse) => void;
  onVariantMovements: (product: ProductResponse, variant: VariantResponse) => void;
}

function ProductModal({
  open, onClose, product, categories,
  onVariantAdd, onVariantEdit, onVariantDelete,
  onVariantStockAdjust, onVariantMovements,
}: ProductModalProps) {
  const qc = useQueryClient();
  const [form, setForm] = useState<ProductForm>(emptyProductForm());

  useEffect(() => {
    setForm(product ? fromProduct(product) : emptyProductForm());
  }, [product, open]);

  const saveMutation = useMutation({
    mutationFn: async () => {
      const body = {
        name: form.name.trim(),
        categoryId: form.categoryId || null,
        basePrice: parseFloat(form.basePrice) || 0,
        costPrice: form.costPrice ? parseFloat(form.costPrice) : null,
        description: form.description.trim() || null,
        isActive: form.isActive,
      };
      if (product) {
        await api.put(`/api/products/${product.id}`, body);
      } else {
        await api.post('/api/products', body);
      }
    },
    onSuccess: () => {
      qc.invalidateQueries({ queryKey: ['products'] });
      toast.success(product ? 'Produto atualizado com sucesso.' : 'Produto criado com sucesso.');
      onClose();
    },
    onError: (err: unknown) => {
      const msg = (err as { response?: { data?: { message?: string } } })?.response?.data?.message;
      toast.error(msg ?? 'Erro ao salvar produto.');
    },
  });

  const handleSubmit = (e: React.FormEvent) => {
    e.preventDefault();
    if (!form.name.trim()) { toast.error('Nome é obrigatório.'); return; }
    const price = parseFloat(form.basePrice);
    if (isNaN(price) || price <= 0) { toast.error('Preço base deve ser positivo.'); return; }
    saveMutation.mutate();
  };

  const isEditing = !!product;

  return (
    <Dialog open={open} onOpenChange={(v) => { if (!v) onClose(); }}>
      <DialogContent className="max-w-2xl max-h-[90vh] overflow-y-auto">
        <DialogHeader>
          <DialogTitle>{isEditing ? 'Editar produto' : 'Novo produto'}</DialogTitle>
        </DialogHeader>

        <form onSubmit={handleSubmit} className="space-y-4 mt-2">
          {/* Basic fields */}
          <div className="grid grid-cols-2 gap-4">
            <div className="col-span-2">
              <Label htmlFor="p-name">Nome *</Label>
              <Input
                id="p-name"
                value={form.name}
                onChange={(e) => setForm((f) => ({ ...f, name: e.target.value }))}
                placeholder="Ex: Camiseta"
                className="mt-1"
              />
            </div>

            <div>
              <Label htmlFor="p-category">Categoria</Label>
              <Select
                value={form.categoryId || 'none'}
                onValueChange={(v) => setForm((f) => ({ ...f, categoryId: v === 'none' ? '' : v }))}
              >
                <SelectTrigger id="p-category" className="mt-1">
                  <SelectValue placeholder="Sem categoria" />
                </SelectTrigger>
                <SelectContent>
                  <SelectItem value="none">Sem categoria</SelectItem>
                  {categories.map((c) => (
                    <SelectItem key={c.id} value={c.id}>{c.name}</SelectItem>
                  ))}
                </SelectContent>
              </Select>
            </div>

            <div className="flex items-center gap-3 mt-6">
              <Switch
                id="p-active"
                checked={form.isActive}
                onCheckedChange={(v) => setForm((f) => ({ ...f, isActive: v }))}
              />
              <Label htmlFor="p-active" className="cursor-pointer">Ativo</Label>
            </div>

            <div>
              <Label htmlFor="p-base-price">Preço base *</Label>
              <Input
                id="p-base-price"
                type="number"
                step="0.01"
                min="0.01"
                value={form.basePrice}
                onChange={(e) => setForm((f) => ({ ...f, basePrice: e.target.value }))}
                placeholder="0,00"
                className="mt-1"
              />
            </div>

            <div>
              <Label htmlFor="p-cost-price">Preço de custo</Label>
              <Input
                id="p-cost-price"
                type="number"
                step="0.01"
                min="0"
                value={form.costPrice}
                onChange={(e) => setForm((f) => ({ ...f, costPrice: e.target.value }))}
                placeholder="0,00"
                className="mt-1"
              />
            </div>

            <div className="col-span-2">
              <Label htmlFor="p-desc">Descrição</Label>
              <Textarea
                id="p-desc"
                value={form.description}
                onChange={(e) => setForm((f) => ({ ...f, description: e.target.value }))}
                placeholder="Descrição opcional do produto"
                className="mt-1 resize-none"
                rows={3}
              />
            </div>
          </div>

          {/* Variants section — only when editing an existing product */}
          {isEditing && product && (
            <div className="border-t pt-4">
              <div className="flex items-center justify-between mb-3">
                <h3 className="font-semibold text-sm">Variantes</h3>
                <Button
                  type="button"
                  variant="outline"
                  size="sm"
                  onClick={() => onVariantAdd(product)}
                >
                  <Plus size={14} className="mr-1" />
                  Adicionar variante
                </Button>
              </div>

              {product.variants.length === 0 ? (
                <p className="text-sm text-muted-foreground">Nenhuma variante cadastrada.</p>
              ) : (
                <div className="space-y-2">
                  {product.variants.map((v) => (
                    <div
                      key={v.id}
                      className={cn(
                        'flex items-center justify-between rounded-lg border p-3',
                        !v.isActive && 'opacity-50'
                      )}
                    >
                      <div className="flex-1 min-w-0">
                        <p className="text-sm font-medium truncate">{variantLabel(v)}</p>
                        <p className="text-xs text-muted-foreground">
                          {v.sku ? `SKU: ${v.sku} · ` : ''}
                          Estoque: {v.stockQuantity}
                          {!v.isActive ? ' · Inativo' : ''}
                        </p>
                      </div>
                      <div className="flex items-center gap-1 ml-2 shrink-0">
                        <Button
                          type="button"
                          variant="ghost"
                          size="icon"
                          className="h-7 w-7"
                          title="Ajustar estoque"
                          onClick={() => onVariantStockAdjust(product, v)}
                        >
                          <ArrowUpDown size={14} />
                        </Button>
                        <Button
                          type="button"
                          variant="ghost"
                          size="icon"
                          className="h-7 w-7"
                          title="Ver movimentações"
                          onClick={() => onVariantMovements(product, v)}
                        >
                          <History size={14} />
                        </Button>
                        <Button
                          type="button"
                          variant="ghost"
                          size="icon"
                          className="h-7 w-7"
                          title="Editar variante"
                          onClick={() => onVariantEdit(product, v)}
                        >
                          <Pencil size={14} />
                        </Button>
                        <Button
                          type="button"
                          variant="ghost"
                          size="icon"
                          className="h-7 w-7 text-destructive hover:text-destructive"
                          title="Excluir variante"
                          onClick={() => onVariantDelete(product, v)}
                        >
                          <Trash2 size={14} />
                        </Button>
                      </div>
                    </div>
                  ))}
                </div>
              )}
            </div>
          )}

          <div className="flex justify-end gap-2 pt-2">
            <Button type="button" variant="outline" onClick={onClose}>Cancelar</Button>
            <Button
              type="submit"
              className="bg-accent text-accent-foreground hover:bg-accent/90"
              disabled={saveMutation.isPending}
            >
              {saveMutation.isPending ? 'Salvando...' : 'Salvar'}
            </Button>
          </div>
        </form>
      </DialogContent>
    </Dialog>
  );
}

// ── Variant Modal ──────────────────────────────────────────────────────────────

interface VariantModalProps {
  open: boolean;
  onClose: () => void;
  product: ProductResponse | null;
  variant: VariantResponse | null;
}

function VariantModal({ open, onClose, product, variant }: VariantModalProps) {
  const qc = useQueryClient();
  const [form, setForm] = useState<VariantForm>(emptyVariantForm());

  useEffect(() => {
    setForm(variant ? fromVariant(variant) : emptyVariantForm());
  }, [variant, open]);

  const saveMutation = useMutation({
    mutationFn: async () => {
      if (!product) return;
      const body = {
        sku: form.sku.trim() || null,
        priceOverride: form.priceOverride ? parseFloat(form.priceOverride) : null,
        stockQuantity: parseFloat(form.stockQuantity) || 0,
        minStockAlert: parseFloat(form.minStockAlert) || 0,
        isActive: form.isActive,
        attributes: form.attributes
          .filter((a) => a.attributeName.trim() && a.value.trim())
          .map((a) => ({ attributeName: a.attributeName.trim(), value: a.value.trim() })),
      };
      if (variant) {
        await api.put(`/api/products/${product.id}/variants/${variant.id}`, body);
      } else {
        await api.post(`/api/products/${product.id}/variants`, body);
      }
    },
    onSuccess: () => {
      qc.invalidateQueries({ queryKey: ['products'] });
      toast.success(variant ? 'Variante atualizada.' : 'Variante adicionada.');
      onClose();
    },
    onError: (err: unknown) => {
      const msg = (err as { response?: { data?: { message?: string } } })?.response?.data?.message;
      toast.error(msg ?? 'Erro ao salvar variante.');
    },
  });

  const handleSubmit = (e: React.FormEvent) => {
    e.preventDefault();
    saveMutation.mutate();
  };

  const addAttribute = () => {
    setForm((f) => ({ ...f, attributes: [...f.attributes, { attributeName: '', value: '' }] }));
  };

  const updateAttribute = (idx: number, field: keyof AttributePair, val: string) => {
    setForm((f) => {
      const updated = [...f.attributes];
      updated[idx] = { ...updated[idx], [field]: val };
      return { ...f, attributes: updated };
    });
  };

  const removeAttribute = (idx: number) => {
    setForm((f) => ({ ...f, attributes: f.attributes.filter((_, i) => i !== idx) }));
  };

  const basePriceLabel = product ? ` (base: ${formatCurrency(product.basePrice)})` : '';

  return (
    <Dialog open={open} onOpenChange={(v) => { if (!v) onClose(); }}>
      <DialogContent className="max-w-lg max-h-[90vh] overflow-y-auto">
        <DialogHeader>
          <DialogTitle>{variant ? 'Editar variante' : 'Adicionar variante'}</DialogTitle>
          {product && (
            <p className="text-sm text-muted-foreground">{product.name}</p>
          )}
        </DialogHeader>

        <form onSubmit={handleSubmit} className="space-y-4 mt-2">
          <div className="grid grid-cols-2 gap-4">
            <div>
              <Label htmlFor="v-sku">SKU</Label>
              <Input
                id="v-sku"
                value={form.sku}
                onChange={(e) => setForm((f) => ({ ...f, sku: e.target.value }))}
                placeholder="Opcional"
                className="mt-1"
              />
            </div>

            <div>
              <Label htmlFor="v-price">{`Preço${basePriceLabel}`}</Label>
              <Input
                id="v-price"
                type="number"
                step="0.01"
                min="0"
                value={form.priceOverride}
                onChange={(e) => setForm((f) => ({ ...f, priceOverride: e.target.value }))}
                placeholder={product ? `${product.basePrice}` : '0,00'}
                className="mt-1"
              />
            </div>

            <div>
              <Label htmlFor="v-stock">Estoque inicial</Label>
              <Input
                id="v-stock"
                type="number"
                step="0.001"
                min="0"
                value={form.stockQuantity}
                onChange={(e) => setForm((f) => ({ ...f, stockQuantity: e.target.value }))}
                className="mt-1"
              />
            </div>

            <div>
              <Label htmlFor="v-min-stock">Estoque mínimo</Label>
              <Input
                id="v-min-stock"
                type="number"
                step="0.001"
                min="0"
                value={form.minStockAlert}
                onChange={(e) => setForm((f) => ({ ...f, minStockAlert: e.target.value }))}
                className="mt-1"
              />
            </div>

            <div className="col-span-2 flex items-center gap-3">
              <Switch
                id="v-active"
                checked={form.isActive}
                onCheckedChange={(v) => setForm((f) => ({ ...f, isActive: v }))}
              />
              <Label htmlFor="v-active" className="cursor-pointer">Ativo</Label>
            </div>
          </div>

          {/* Attributes */}
          <div>
            <div className="flex items-center justify-between mb-2">
              <Label>Atributos</Label>
              <Button type="button" variant="outline" size="sm" onClick={addAttribute}>
                <Plus size={13} className="mr-1" />
                Adicionar atributo
              </Button>
            </div>

            {form.attributes.length === 0 ? (
              <p className="text-sm text-muted-foreground">
                Nenhum atributo. Use atributos para variações como Cor, Tamanho, etc.
              </p>
            ) : (
              <div className="space-y-2">
                {form.attributes.map((attr, idx) => (
                  <div key={idx} className="flex items-center gap-2">
                    <Input
                      value={attr.attributeName}
                      onChange={(e) => updateAttribute(idx, 'attributeName', e.target.value)}
                      placeholder="Atributo (ex: Cor)"
                      className="flex-1"
                    />
                    <Input
                      value={attr.value}
                      onChange={(e) => updateAttribute(idx, 'value', e.target.value)}
                      placeholder="Valor (ex: Azul)"
                      className="flex-1"
                    />
                    <Button
                      type="button"
                      variant="ghost"
                      size="icon"
                      className="h-9 w-9 text-destructive hover:text-destructive shrink-0"
                      onClick={() => removeAttribute(idx)}
                    >
                      <Trash2 size={14} />
                    </Button>
                  </div>
                ))}
              </div>
            )}
          </div>

          <div className="flex justify-end gap-2 pt-2">
            <Button type="button" variant="outline" onClick={onClose}>Cancelar</Button>
            <Button
              type="submit"
              className="bg-accent text-accent-foreground hover:bg-accent/90"
              disabled={saveMutation.isPending}
            >
              {saveMutation.isPending ? 'Salvando...' : 'Salvar'}
            </Button>
          </div>
        </form>
      </DialogContent>
    </Dialog>
  );
}

// ── Stock Adjust Modal ─────────────────────────────────────────────────────────

interface StockAdjustModalProps {
  open: boolean;
  onClose: () => void;
  product: ProductResponse | null;
  variant: VariantResponse | null;
}

function StockAdjustModal({ open, onClose, product, variant }: StockAdjustModalProps) {
  const qc = useQueryClient();
  const [form, setForm] = useState<StockAdjustForm>(emptyStockAdjustForm());

  useEffect(() => {
    setForm(emptyStockAdjustForm());
  }, [open]);

  const qty = parseFloat(form.quantity) || 0;
  const currentStock = variant?.stockQuantity ?? 0;
  const newStock = form.type === 'In' ? currentStock + qty : currentStock - qty;

  const adjustMutation = useMutation({
    mutationFn: async () => {
      if (!product || !variant) return;
      const body: StockAdjustRequest = {
        quantity: qty,
        type: form.type,
        reason: form.reason.trim(),
      };
      await api.post(`/api/products/${product.id}/variants/${variant.id}/stock-adjust`, body);
    },
    onSuccess: () => {
      qc.invalidateQueries({ queryKey: ['products'] });
      toast.success('Estoque ajustado com sucesso.');
      onClose();
    },
    onError: (err: unknown) => {
      const msg = (err as { response?: { data?: { message?: string } } })?.response?.data?.message;
      toast.error(msg ?? 'Erro ao ajustar estoque.');
    },
  });

  const handleSubmit = (e: React.FormEvent) => {
    e.preventDefault();
    if (qty <= 0) { toast.error('Quantidade deve ser maior que zero.'); return; }
    if (form.reason.trim().length < 5) { toast.error('Motivo deve ter pelo menos 5 caracteres.'); return; }
    adjustMutation.mutate();
  };

  return (
    <Dialog open={open} onOpenChange={(v) => { if (!v) onClose(); }}>
      <DialogContent className="max-w-md">
        <DialogHeader>
          <DialogTitle>Ajustar estoque</DialogTitle>
          {product && variant && (
            <p className="text-sm text-muted-foreground">
              {product.name}
              {variant.attributeValues.length > 0 && (
                <span> · {variantLabel(variant)}</span>
              )}
            </p>
          )}
        </DialogHeader>

        <form onSubmit={handleSubmit} className="space-y-4 mt-2">
          <RadioGroup
            value={form.type}
            onValueChange={(v) => setForm((f) => ({ ...f, type: v as 'In' | 'Out' }))}
            className="flex gap-4"
          >
            <div className="flex items-center gap-2">
              <RadioGroupItem value="In" id="adj-in" />
              <Label htmlFor="adj-in" className="cursor-pointer text-green-700 font-medium">
                Entrada
              </Label>
            </div>
            <div className="flex items-center gap-2">
              <RadioGroupItem value="Out" id="adj-out" />
              <Label htmlFor="adj-out" className="cursor-pointer text-destructive font-medium">
                Saída
              </Label>
            </div>
          </RadioGroup>

          <div>
            <Label htmlFor="adj-qty">Quantidade *</Label>
            <Input
              id="adj-qty"
              type="number"
              step="0.001"
              min="0.001"
              value={form.quantity}
              onChange={(e) => setForm((f) => ({ ...f, quantity: e.target.value }))}
              placeholder="0"
              className="mt-1"
            />
          </div>

          <div>
            <Label htmlFor="adj-reason">Motivo *</Label>
            <Input
              id="adj-reason"
              value={form.reason}
              onChange={(e) => setForm((f) => ({ ...f, reason: e.target.value }))}
              placeholder="Ex: Recebimento de fornecedor"
              className="mt-1"
            />
            <p className="text-xs text-muted-foreground mt-1">Mínimo 5 caracteres</p>
          </div>

          {/* Preview */}
          {qty > 0 && variant && (
            <div className={cn(
              'rounded-lg px-4 py-3 text-sm font-medium border',
              form.type === 'In'
                ? 'bg-green-50 border-green-200 text-green-800'
                : 'bg-red-50 border-red-200 text-red-800'
            )}>
              Estoque atual: <strong>{currentStock}</strong>
              {' → '}
              Novo estoque: <strong>{newStock < 0 ? '⚠ negativo' : newStock}</strong>
            </div>
          )}

          <div className="flex justify-end gap-2 pt-2">
            <Button type="button" variant="outline" onClick={onClose}>Cancelar</Button>
            <Button
              type="submit"
              className="bg-accent text-accent-foreground hover:bg-accent/90"
              disabled={adjustMutation.isPending}
            >
              {adjustMutation.isPending ? 'Salvando...' : 'Confirmar ajuste'}
            </Button>
          </div>
        </form>
      </DialogContent>
    </Dialog>
  );
}

// ── Movements Drawer ───────────────────────────────────────────────────────────

interface MovementsDrawerProps {
  open: boolean;
  onClose: () => void;
  product: ProductResponse | null;
  variant: VariantResponse | null;
}

function MovementsDrawer({ open, onClose, product, variant }: MovementsDrawerProps) {
  const { data: movements, isLoading } = useQuery({
    queryKey: ['stock-movements', product?.id, variant?.id],
    queryFn: async () => {
      if (!product || !variant) return [];
      const res = await api.get<{ data: StockMovementResponse[] }>(
        `/api/products/${product.id}/stock-movements`,
        { params: { variantId: variant.id } }
      );
      return res.data.data;
    },
    enabled: open && !!product && !!variant,
  });

  const formatDate = (iso: string) =>
    new Date(iso).toLocaleDateString('pt-BR', {
      day: '2-digit', month: '2-digit', year: 'numeric',
      hour: '2-digit', minute: '2-digit',
    });

  return (
    <Sheet open={open} onOpenChange={(v) => { if (!v) onClose(); }}>
      <SheetContent className="w-full sm:max-w-lg overflow-y-auto">
        <SheetHeader>
          <SheetTitle>Movimentações</SheetTitle>
          {product && variant && (
            <p className="text-sm text-muted-foreground">
              {product.name}
              {variant.attributeValues.length > 0 && ` · ${variantLabel(variant)}`}
            </p>
          )}
        </SheetHeader>

        <div className="mt-6">
          {isLoading ? (
            <div className="space-y-3">
              {[1, 2, 3].map((i) => <Skeleton key={i} className="h-14 w-full" />)}
            </div>
          ) : !movements || movements.length === 0 ? (
            <p className="text-center text-muted-foreground py-12">
              Nenhuma movimentação registrada.
            </p>
          ) : (
            <div className="space-y-2">
              {movements.map((m) => (
                <div key={m.id} className="flex items-start gap-3 p-3 rounded-lg border bg-white">
                  <Badge
                    className={cn(
                      'shrink-0 mt-0.5 text-xs',
                      m.type === 'In'
                        ? 'bg-green-100 text-green-700 hover:bg-green-100'
                        : 'bg-red-100 text-red-700 hover:bg-red-100'
                    )}
                  >
                    {m.type === 'In' ? 'Entrada' : 'Saída'}
                  </Badge>
                  <div className="flex-1 min-w-0">
                    <div className="flex items-center justify-between gap-2">
                      <span className="font-medium text-sm">
                        {m.type === 'In' ? '+' : '-'}{m.quantity}
                      </span>
                      <span className="text-xs text-muted-foreground shrink-0">
                        {formatDate(m.createdAt)}
                      </span>
                    </div>
                    {m.reason && (
                      <p className="text-xs text-muted-foreground mt-0.5 truncate">{m.reason}</p>
                    )}
                    <p className="text-xs text-muted-foreground/70">{m.createdByUserName}</p>
                  </div>
                </div>
              ))}
            </div>
          )}
        </div>
      </SheetContent>
    </Sheet>
  );
}

// ── Product Card ───────────────────────────────────────────────────────────────

interface ProductCardProps {
  product: ProductResponse;
  onEdit: (p: ProductResponse) => void;
  onDelete: (p: ProductResponse) => void;
  onVariantStockAdjust: (p: ProductResponse, v: VariantResponse) => void;
  onVariantMovements: (p: ProductResponse, v: VariantResponse) => void;
  onVariantEdit: (p: ProductResponse, v: VariantResponse) => void;
  onVariantDelete: (p: ProductResponse, v: VariantResponse) => void;
}

function ProductCard({
  product, onEdit, onDelete,
  onVariantStockAdjust, onVariantMovements, onVariantEdit, onVariantDelete,
}: ProductCardProps) {
  const [expanded, setExpanded] = useState(false);
  const lowStock = hasLowStock(product);
  const stock = totalStock(product);
  const variantCount = product.variants.length;

  return (
    <div className={cn(
      'bg-white rounded-[10px] border border-border shadow-sm overflow-hidden transition-opacity',
      !product.isActive && 'opacity-60'
    )}>
      {/* Collapsed header */}
      <div className="flex items-center gap-3 p-4">
        <div className="flex-1 min-w-0">
          <div className="flex items-center gap-2 flex-wrap">
            <span className="font-semibold text-sm text-foreground truncate">{product.name}</span>
            {product.categoryName && (
              <Badge variant="secondary" className="text-xs shrink-0">{product.categoryName}</Badge>
            )}
            {lowStock && (
              <Badge className="bg-red-100 text-red-700 hover:bg-red-100 text-xs shrink-0 gap-1">
                <AlertTriangle size={10} />
                Estoque baixo
              </Badge>
            )}
            {!product.isActive && (
              <Badge variant="secondary" className="text-xs shrink-0">Inativo</Badge>
            )}
          </div>
          <div className="flex items-center gap-3 mt-1 text-xs text-muted-foreground">
            <span>{formatCurrency(product.basePrice)}</span>
            <span>·</span>
            <span>{variantCount} {variantCount === 1 ? 'variante' : 'variantes'}</span>
            <span>·</span>
            <span>estoque total: {stock}</span>
          </div>
        </div>

        <div className="flex items-center gap-1 shrink-0">
          <Button
            variant="ghost"
            size="icon"
            className="h-8 w-8"
            title="Editar produto"
            onClick={() => onEdit(product)}
          >
            <Pencil size={15} />
          </Button>
          <Button
            variant="ghost"
            size="icon"
            className="h-8 w-8 text-destructive hover:text-destructive"
            title="Excluir produto"
            onClick={() => onDelete(product)}
          >
            <Trash2 size={15} />
          </Button>
          <Button
            variant="ghost"
            size="icon"
            className="h-8 w-8"
            title={expanded ? 'Recolher variantes' : 'Expandir variantes'}
            onClick={() => setExpanded((v) => !v)}
          >
            {expanded ? <ChevronUp size={15} /> : <ChevronDown size={15} />}
          </Button>
        </div>
      </div>

      {/* Expanded variants table */}
      {expanded && (
        <div className="border-t bg-muted/30 px-4 pb-4 pt-3">
          {product.variants.length === 0 ? (
            <p className="text-sm text-muted-foreground py-2">Nenhuma variante.</p>
          ) : (
            <div className="overflow-x-auto">
              <table className="w-full text-sm">
                <thead>
                  <tr className="text-left text-xs text-muted-foreground border-b">
                    <th className="pb-2 pr-4 font-medium">Variante</th>
                    <th className="pb-2 pr-4 font-medium">SKU</th>
                    <th className="pb-2 pr-4 font-medium">Preço</th>
                    <th className="pb-2 pr-4 font-medium">Estoque</th>
                    <th className="pb-2 font-medium text-right">Ações</th>
                  </tr>
                </thead>
                <tbody>
                  {product.variants.map((v) => (
                    <tr key={v.id} className={cn('border-b last:border-0', !v.isActive && 'opacity-50')}>
                      <td className="py-2 pr-4">
                        <div className="flex items-center gap-1.5">
                          <span>{variantLabel(v)}</span>
                          {v.minStockAlert > 0 && v.stockQuantity <= v.minStockAlert && (
                            <AlertTriangle size={12} className="text-red-500 shrink-0" />
                          )}
                        </div>
                      </td>
                      <td className="py-2 pr-4 text-muted-foreground">{v.sku || '—'}</td>
                      <td className="py-2 pr-4">
                        {v.priceOverride != null
                          ? formatCurrency(v.priceOverride)
                          : formatCurrency(product.basePrice)}
                      </td>
                      <td className="py-2 pr-4">
                        <span className={cn(
                          v.minStockAlert > 0 && v.stockQuantity <= v.minStockAlert
                            ? 'text-red-600 font-semibold'
                            : ''
                        )}>
                          {v.stockQuantity}
                        </span>
                      </td>
                      <td className="py-2">
                        <div className="flex items-center justify-end gap-1">
                          <Button
                            variant="ghost"
                            size="icon"
                            className="h-7 w-7"
                            title="Ajustar estoque"
                            onClick={() => onVariantStockAdjust(product, v)}
                          >
                            <ArrowUpDown size={13} />
                          </Button>
                          <Button
                            variant="ghost"
                            size="icon"
                            className="h-7 w-7"
                            title="Ver movimentações"
                            onClick={() => onVariantMovements(product, v)}
                          >
                            <History size={13} />
                          </Button>
                          <Button
                            variant="ghost"
                            size="icon"
                            className="h-7 w-7"
                            title="Editar variante"
                            onClick={() => onVariantEdit(product, v)}
                          >
                            <Pencil size={13} />
                          </Button>
                          <Button
                            variant="ghost"
                            size="icon"
                            className="h-7 w-7 text-destructive hover:text-destructive"
                            title="Excluir variante"
                            onClick={() => onVariantDelete(product, v)}
                          >
                            <Trash2 size={13} />
                          </Button>
                        </div>
                      </td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
          )}
        </div>
      )}
    </div>
  );
}

// ── Main page ──────────────────────────────────────────────────────────────────

export default function EstoquePage() {
  const qc = useQueryClient();
  const { companyId } = useCompanyStore();

  // Search / filter
  const [search, setSearch] = useState('');
  const [debouncedSearch, setDebouncedSearch] = useState('');
  const [categoryFilter, setCategoryFilter] = useState<string>('all');
  const [page, setPage] = useState(1);

  useEffect(() => {
    const t = setTimeout(() => { setDebouncedSearch(search); setPage(1); }, 400);
    return () => clearTimeout(t);
  }, [search]);

  // Modal state
  const [productModalOpen, setProductModalOpen] = useState(false);
  const [editProduct, setEditProduct] = useState<ProductResponse | null>(null);

  const [variantModalOpen, setVariantModalOpen] = useState(false);
  const [variantModalProduct, setVariantModalProduct] = useState<ProductResponse | null>(null);
  const [editVariant, setEditVariant] = useState<VariantResponse | null>(null);

  const [stockAdjustOpen, setStockAdjustOpen] = useState(false);
  const [stockAdjustProduct, setStockAdjustProduct] = useState<ProductResponse | null>(null);
  const [stockAdjustVariant, setStockAdjustVariant] = useState<VariantResponse | null>(null);

  const [movementsOpen, setMovementsOpen] = useState(false);
  const [movementsProduct, setMovementsProduct] = useState<ProductResponse | null>(null);
  const [movementsVariant, setMovementsVariant] = useState<VariantResponse | null>(null);

  const [deleteProductTarget, setDeleteProductTarget] = useState<ProductResponse | null>(null);
  const [deleteVariantTarget, setDeleteVariantTarget] = useState<{ product: ProductResponse; variant: VariantResponse } | null>(null);

  // Queries
  const { data: categories = [] } = useQuery({
    queryKey: ['product-categories', companyId],
    queryFn: async () => {
      const res = await api.get<{ data: ProductCategory[] }>('/api/product-categories');
      return res.data.data;
    },
  });

  const { data, isLoading } = useQuery({
    queryKey: ['products', companyId, debouncedSearch, categoryFilter, page],
    queryFn: async () => {
      const res = await api.get<{ data: PagedResponse<ProductResponse> }>('/api/products', {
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

  // Delete product mutation
  const deleteProductMutation = useMutation({
    mutationFn: async (id: string) => {
      await api.delete(`/api/products/${id}`);
    },
    onSuccess: () => {
      qc.invalidateQueries({ queryKey: ['products'] });
      toast.success('Produto excluído com sucesso.');
      setDeleteProductTarget(null);
    },
    onError: (err: unknown) => {
      const msg = (err as { response?: { data?: { message?: string } } })?.response?.data?.message;
      toast.error(msg ?? 'Erro ao excluir produto.');
      setDeleteProductTarget(null);
    },
  });

  // Delete variant mutation
  const deleteVariantMutation = useMutation({
    mutationFn: async ({ productId, variantId }: { productId: string; variantId: string }) => {
      await api.delete(`/api/products/${productId}/variants/${variantId}`);
    },
    onSuccess: () => {
      qc.invalidateQueries({ queryKey: ['products'] });
      toast.success('Variante excluída com sucesso.');
      setDeleteVariantTarget(null);
    },
    onError: (err: unknown) => {
      const msg = (err as { response?: { data?: { message?: string } } })?.response?.data?.message;
      toast.error(msg ?? 'Erro ao excluir variante.');
      setDeleteVariantTarget(null);
    },
  });

  // Handlers
  const handleNewProduct = () => {
    setEditProduct(null);
    setProductModalOpen(true);
  };

  const handleEditProduct = (p: ProductResponse) => {
    setEditProduct(p);
    setProductModalOpen(true);
  };

  const handleDeleteProduct = (p: ProductResponse) => {
    setDeleteProductTarget(p);
  };

  const handleVariantAdd = (p: ProductResponse) => {
    setVariantModalProduct(p);
    setEditVariant(null);
    setVariantModalOpen(true);
  };

  const handleVariantEdit = (p: ProductResponse, v: VariantResponse) => {
    setVariantModalProduct(p);
    setEditVariant(v);
    setVariantModalOpen(true);
  };

  const handleVariantDelete = (p: ProductResponse, v: VariantResponse) => {
    setDeleteVariantTarget({ product: p, variant: v });
  };

  const handleVariantStockAdjust = (p: ProductResponse, v: VariantResponse) => {
    setStockAdjustProduct(p);
    setStockAdjustVariant(v);
    setStockAdjustOpen(true);
  };

  const handleVariantMovements = (p: ProductResponse, v: VariantResponse) => {
    setMovementsProduct(p);
    setMovementsVariant(v);
    setMovementsOpen(true);
  };

  const products = data?.items ?? [];
  const totalPages = data?.totalPages ?? 1;

  const deleteProductVariantCount = deleteProductTarget?.variants.length ?? 0;

  return (
    <div className="p-6">
      <PageHeader
        title="Estoque"
        subtitle="Gerencie seus produtos e variantes"
        action={
          <Button
            onClick={handleNewProduct}
            className="bg-accent text-accent-foreground hover:bg-accent/90"
          >
            <Plus size={16} className="mr-2" />
            Novo produto
          </Button>
        }
      />

      {/* Filters */}
      <div className="flex flex-col sm:flex-row gap-3 mb-6">
        <div className="relative flex-1">
          <Search size={15} className="absolute left-3 top-1/2 -translate-y-1/2 text-muted-foreground" />
          <Input
            value={search}
            onChange={(e) => setSearch(e.target.value)}
            placeholder="Buscar por nome ou SKU..."
            className="pl-9"
          />
        </div>
        <Select value={categoryFilter} onValueChange={(v) => { setCategoryFilter(v); setPage(1); }}>
          <SelectTrigger className="w-full sm:w-52">
            <SelectValue placeholder="Todas as categorias" />
          </SelectTrigger>
          <SelectContent>
            <SelectItem value="all">Todas as categorias</SelectItem>
            {categories.map((c) => (
              <SelectItem key={c.id} value={c.id}>{c.name}</SelectItem>
            ))}
          </SelectContent>
        </Select>
      </div>

      {/* Product list */}
      {isLoading ? (
        <ProductSkeleton />
      ) : products.length === 0 ? (
        <EmptyState
          message={
            debouncedSearch || categoryFilter !== 'all'
              ? 'Nenhum produto encontrado para os filtros aplicados.'
              : 'Nenhum produto cadastrado ainda.'
          }
          actionLabel={debouncedSearch || categoryFilter !== 'all' ? undefined : 'Adicionar produto'}
          onAction={debouncedSearch || categoryFilter !== 'all' ? undefined : handleNewProduct}
        />
      ) : (
        <div className="space-y-3">
          {products.map((p) => (
            <ProductCard
              key={p.id}
              product={p}
              onEdit={handleEditProduct}
              onDelete={handleDeleteProduct}
              onVariantStockAdjust={handleVariantStockAdjust}
              onVariantMovements={handleVariantMovements}
              onVariantEdit={(prod, v) => {
                // Open product modal focused on edit, or variant modal
                handleVariantEdit(prod, v);
              }}
              onVariantDelete={handleVariantDelete}
            />
          ))}
        </div>
      )}

      {/* Pagination */}
      {totalPages > 1 && (
        <div className="flex items-center justify-center gap-2 mt-6">
          <Button
            variant="outline"
            size="sm"
            disabled={page <= 1}
            onClick={() => setPage((p) => p - 1)}
          >
            Anterior
          </Button>
          <span className="text-sm text-muted-foreground">
            Página {page} de {totalPages}
          </span>
          <Button
            variant="outline"
            size="sm"
            disabled={page >= totalPages}
            onClick={() => setPage((p) => p + 1)}
          >
            Próxima
          </Button>
        </div>
      )}

      {/* Modals */}
      <ProductModal
        open={productModalOpen}
        onClose={() => { setProductModalOpen(false); setEditProduct(null); }}
        product={editProduct}
        categories={categories}
        onVariantAdd={handleVariantAdd}
        onVariantEdit={handleVariantEdit}
        onVariantDelete={handleVariantDelete}
        onVariantStockAdjust={handleVariantStockAdjust}
        onVariantMovements={handleVariantMovements}
      />

      <VariantModal
        open={variantModalOpen}
        onClose={() => { setVariantModalOpen(false); setEditVariant(null); setVariantModalProduct(null); }}
        product={variantModalProduct}
        variant={editVariant}
      />

      <StockAdjustModal
        open={stockAdjustOpen}
        onClose={() => { setStockAdjustOpen(false); setStockAdjustProduct(null); setStockAdjustVariant(null); }}
        product={stockAdjustProduct}
        variant={stockAdjustVariant}
      />

      <MovementsDrawer
        open={movementsOpen}
        onClose={() => { setMovementsOpen(false); setMovementsProduct(null); setMovementsVariant(null); }}
        product={movementsProduct}
        variant={movementsVariant}
      />

      {/* Delete product confirm */}
      <ConfirmDialog
        open={!!deleteProductTarget}
        onClose={() => setDeleteProductTarget(null)}
        onConfirm={() => deleteProductTarget && deleteProductMutation.mutate(deleteProductTarget.id)}
        title="Excluir produto"
        description={
          `Tem certeza que deseja excluir "${deleteProductTarget?.name}"?` +
          (deleteProductVariantCount > 0
            ? ` Este produto possui ${deleteProductVariantCount} ${deleteProductVariantCount === 1 ? 'variante' : 'variantes'}.`
            : '') +
          ' Esta ação não pode ser desfeita.'
        }
      />

      {/* Delete variant confirm */}
      <ConfirmDialog
        open={!!deleteVariantTarget}
        onClose={() => setDeleteVariantTarget(null)}
        onConfirm={() =>
          deleteVariantTarget &&
          deleteVariantMutation.mutate({
            productId: deleteVariantTarget.product.id,
            variantId: deleteVariantTarget.variant.id,
          })
        }
        title="Excluir variante"
        description={`Tem certeza que deseja excluir a variante "${deleteVariantTarget ? variantLabel(deleteVariantTarget.variant) : ''}" do produto "${deleteVariantTarget?.product.name}"? Esta ação não pode ser desfeita.`}
      />
    </div>
  );
}
