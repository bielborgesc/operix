import { useEffect, useState } from 'react';
import { Plus, Trash2 } from 'lucide-react';
import { useMutation, useQueryClient } from '@tanstack/react-query';
import { toast } from 'sonner';
import MoneyInput from '@/components/MoneyInput';
import { Button } from '@/components/ui/button';
import { Input } from '@/components/ui/input';
import { Label } from '@/components/ui/label';
import { Dialog, DialogContent, DialogDescription, DialogHeader, DialogTitle } from '@/components/ui/dialog';
import api from '@/lib/axios';
import { getApiErrorMessage } from '@/lib/api-error';
import { formatPtBR, parseMoneyPtBR } from '@/lib/utils';
import { formatQuantity, parseQuantity } from '@/lib/pdv';
import { useSingleSubmit } from '@/hooks/useSingleSubmit';
import type { Product, ProductVariant } from '@/types';

import type { VariantTarget } from '../types';
import ActiveCheckbox from './ActiveCheckbox';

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

export default function VariantDialog({ product, variant, onClose, onAdjustStock }: {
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
                      type="button" variant="ghost" size="icon" className="h-10 w-10 shrink-0 text-destructive"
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
