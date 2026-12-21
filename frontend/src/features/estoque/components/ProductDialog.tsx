import { useEffect, useState } from 'react';
import { useMutation, useQueryClient } from '@tanstack/react-query';
import { toast } from 'sonner';
import MoneyInput from '@/components/MoneyInput';
import { Button } from '@/components/ui/button';
import { Input } from '@/components/ui/input';
import { Label } from '@/components/ui/label';
import { Textarea } from '@/components/ui/textarea';
import { Select, SelectContent, SelectItem, SelectTrigger, SelectValue } from '@/components/ui/select';
import { Dialog, DialogContent, DialogDescription, DialogHeader, DialogTitle } from '@/components/ui/dialog';
import api from '@/lib/axios';
import { getApiErrorMessage } from '@/lib/api-error';
import { cn, formatPtBR, parseMoneyPtBR } from '@/lib/utils';
import { useSingleSubmit } from '@/hooks/useSingleSubmit';
import type { Product, ProductCategory } from '@/types';

import ActiveCheckbox from './ActiveCheckbox';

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

export default function ProductDialog({ open, product, categories, showCost, onClose }: {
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
