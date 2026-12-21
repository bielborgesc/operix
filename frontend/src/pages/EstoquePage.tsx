import { useEffect, useState } from 'react';
import { Search, Plus, Tags } from 'lucide-react';
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { toast } from 'sonner';
import PageHeader from '@/components/PageHeader';
import CategoriesDialog from '@/features/estoque/components/CategoriesDialog';
import ConfirmDialog from '@/components/ConfirmDialog';
import EmptyState from '@/components/EmptyState';
import Pagination from '@/components/Pagination';
import QueryError from '@/components/QueryError';
import { Button } from '@/components/ui/button';
import { Input } from '@/components/ui/input';
import { Skeleton } from '@/components/ui/skeleton';
import { Select, SelectContent, SelectItem, SelectTrigger, SelectValue } from '@/components/ui/select';
import api from '@/lib/axios';
import { getApiErrorMessage } from '@/lib/api-error';
import { variantLabel } from '@/lib/pdv';
import { usePermissions } from '@/hooks/usePermissions';
import { useCompanyStore } from '@/stores/companyStore';
import type { PagedResponse, Product, ProductCategory } from '@/types';

import type { VariantTarget } from '@/features/estoque/types';
import ProductDialog from '@/features/estoque/components/ProductDialog';
import VariantDialog from '@/features/estoque/components/VariantDialog';
import StockAdjustDialog from '@/features/estoque/components/StockAdjustDialog';
import MovementsSheet from '@/features/estoque/components/MovementsSheet';
import ProductCard from '@/features/estoque/components/ProductCard';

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
          <div className="flex shrink-0 gap-2">
            <Button variant="outline" onClick={() => setCategoriesOpen(true)} aria-label="Categorias" className="px-3 sm:px-4">
              <Tags size={16} aria-hidden />
              <span className="hidden sm:ml-2 sm:inline">Categorias</span>
            </Button>
            <Button onClick={() => setProductDialog({ productId: null })} className="bg-accent text-accent-foreground hover:bg-accent/90">
              <Plus size={16} className="mr-2" aria-hidden /> Novo produto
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

      <Pagination page={page} totalPages={totalPages} onPageChange={setPage} />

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
