import { useEffect, useRef, useState } from 'react';
import {
  Search, ShoppingCart, ChevronLeft, ChevronRight, Package,
} from 'lucide-react';
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { toast } from 'sonner';
import PageHeader from '@/components/PageHeader';
import QueryError from '@/components/QueryError';
import ConfirmDialog from '@/components/ConfirmDialog';
import MoneyInput from '@/components/MoneyInput';
import { Button } from '@/components/ui/button';
import { Input } from '@/components/ui/input';
import { Label } from '@/components/ui/label';
import { Skeleton } from '@/components/ui/skeleton';
import api from '@/lib/axios';
import { getApiErrorMessage } from '@/lib/api-error';
import { formatTimestamp } from '@/lib/date';
import { cn, formatCurrency, parseMoneyPtBR } from '@/lib/utils';
import {
  addToCart, cartTotals, formatQuantity, getDiscountProblem, newRequestId, variantLabel, variantPrice,
  type CartItem,
} from '@/lib/pdv';
import { usePermissions } from '@/hooks/usePermissions';
import { useCompanyStore } from '@/stores/companyStore';
import type { CashMovementType, CashRegisterSession, PagedResponse, Product, ProductCategory, Sale } from '@/types';

import OpenCashPanel from '@/features/pdv/components/OpenCashPanel';
import CashMovementDialog from '@/features/pdv/components/CashMovementDialog';
import CloseCashDialog from '@/features/pdv/components/CloseCashDialog';
import VariantPickerDialog from '@/features/pdv/components/VariantPickerDialog';
import CheckoutDialog from '@/features/pdv/components/CheckoutDialog';
import CatalogProductCard from '@/features/pdv/components/CatalogProductCard';
import CartLine from '@/features/pdv/components/CartLine';
import SessionSales from '@/features/pdv/components/SessionSales';
import CashActions from '@/features/pdv/components/CashActions';

// ── Page ─────────────────────────────────────────────────────────────────────

export default function PdvPage() {
  const qc = useQueryClient();
  const { companyId } = useCompanyStore();
  const { role, canManageCash } = usePermissions();

  const [cart, setCart] = useState<CartItem[]>([]);
  const cartRef = useRef<HTMLElement>(null);
  const [discountText, setDiscountText] = useState('');
  const [search, setSearch] = useState('');
  const [debouncedSearch, setDebouncedSearch] = useState('');
  const [categoryId, setCategoryId] = useState<string | null>(null);
  const [catalogPage, setCatalogPage] = useState(1);

  const [pickerProduct, setPickerProduct] = useState<Product | null>(null);
  const [checkoutOpen, setCheckoutOpen] = useState(false);
  // Kept across checkout attempts so a retry never sells twice; replaced only after a completed sale.
  const [requestId, setRequestId] = useState(newRequestId);
  const [movementType, setMovementType] = useState<CashMovementType | null>(null);
  const [closeOpen, setCloseOpen] = useState(false);
  const [cancelTarget, setCancelTarget] = useState<Sale | null>(null);

  useEffect(() => {
    const t = setTimeout(() => { setDebouncedSearch(search.trim()); setCatalogPage(1); }, 400);
    return () => clearTimeout(t);
  }, [search]);

  const sessionQuery = useQuery({
    queryKey: ['cash-register', companyId],
    queryFn: async () => {
      const res = await api.get<{ data: CashRegisterSession | null }>('/api/cash-register/current');
      return res.data.data ?? null;
    },
    enabled: !!companyId,
  });
  const session = sessionQuery.data;

  const { data: categories = [] } = useQuery({
    queryKey: ['product-categories', companyId],
    queryFn: async () => {
      const res = await api.get<{ data: ProductCategory[] }>('/api/product-categories');
      return res.data.data;
    },
    enabled: !!session,
  });

  const catalogQuery = useQuery({
    queryKey: ['pdv-products', companyId, debouncedSearch, categoryId, catalogPage],
    queryFn: async () => {
      const res = await api.get<{ data: PagedResponse<Product> }>('/api/products', {
        params: { search: debouncedSearch || undefined, categoryId: categoryId ?? undefined, page: catalogPage, pageSize: 24 },
      });
      return res.data.data;
    },
    enabled: !!session,
    placeholderData: (prev) => prev,
  });
  const products = (catalogQuery.data?.items ?? []).filter((p) => p.isActive && p.variants.some((v) => v.isActive));
  const totalCatalogPages = catalogQuery.data?.totalPages ?? 1;

  const discount = parseMoneyPtBR(discountText);
  const totals = cartTotals(cart, discount);
  const discountProblem = getDiscountProblem(discount, totals.gross);

  const cancelMutation = useMutation({
    mutationFn: (sale: Sale) => api.patch(`/api/sales/${sale.id}/cancel`),
    onSuccess: (_, sale) => {
      toast.success(`Venda ${sale.number} cancelada.`);
      qc.invalidateQueries({ queryKey: ['pdv-sales'] });
      qc.invalidateQueries({ queryKey: ['cash-register-report'] });
    },
    onError: (e) => toast.error(getApiErrorMessage(e, 'Erro ao cancelar a venda.')),
  });

  const putInCart = (item: CartItem) => {
    const next = addToCart(cart, item);
    if (!next) { toast.error(`Só há ${formatQuantity(item.available)} de ${item.productName} em estoque.`); return; }
    setCart(next);
    setPickerProduct(null);
  };

  const handleProductSelect = (product: Product) => {
    const variants = product.variants.filter((v) => v.isActive);
    if (variants.length > 1) { setPickerProduct(product); return; }
    const [variant] = variants;
    putInCart({
      variantId: variant.id,
      productName: product.name,
      variantDescription: variant.attributeValues.length > 0 ? variantLabel(variant) : null,
      quantity: 1,
      unitPrice: variantPrice(product, variant),
      available: variant.stockQuantity,
    });
  };

  const changeQuantity = (variantId: string, quantity: number) =>
    setCart((items) => items.map((i) => (i.variantId === variantId ? { ...i, quantity } : i)));

  const clearCart = () => { setCart([]); setDiscountText(''); };

  const handleSaleCompleted = (sale: Sale, alreadyRegistered: boolean) => {
    clearCart();
    setCheckoutOpen(false);
    setRequestId(newRequestId());
    qc.invalidateQueries({ queryKey: ['pdv-sales'] });
    qc.invalidateQueries({ queryKey: ['pdv-products'] });
    qc.invalidateQueries({ queryKey: ['cash-register-report'] });
    toast.success(alreadyRegistered ? `A venda ${sale.number} já estava registrada.` : `Venda ${sale.number} registrada.`);
  };

  const handleCashClosed = () => {
    clearCart();
    setCloseOpen(false);
    qc.setQueryData(['cash-register', companyId], null);
  };

  if (sessionQuery.isLoading) {
    return <div className="space-y-4"><Skeleton className="h-10 w-64" /><Skeleton className="h-64 w-full" /></div>;
  }
  if (sessionQuery.isError) {
    return <QueryError error={sessionQuery.error} onRetry={() => sessionQuery.refetch()} what="o caixa" />;
  }
  if (!session) {
    return <OpenCashPanel onOpened={(opened) => qc.setQueryData(['cash-register', companyId], opened)} />;
  }

  const sessionSummary = `Caixa aberto em ${formatTimestamp(session.openedAt)} com ${formatCurrency(session.openingAmount)}`;
  const itemCount = cart.reduce((sum, item) => sum + item.quantity, 0);
  const showCart = () => {
    const reduceMotion = window.matchMedia('(prefers-reduced-motion: reduce)').matches;
    cartRef.current?.scrollIntoView({ behavior: reduceMotion ? 'auto' : 'smooth', block: 'start' });
  };

  return (
    <div>
      <PageHeader
        title="PDV"
        subtitle={sessionSummary}
        action={
          <CashActions
            canManageCash={canManageCash}
            sessionSummary={sessionSummary}
            onMovement={setMovementType}
            onClose={() => setCloseOpen(true)}
          />
        }
      />

      <div className="grid grid-cols-1 gap-4 lg:grid-cols-[minmax(0,1fr)_22rem]">
        {/* Catalog */}
        <section aria-label="Produtos" className="bg-card rounded-lg shadow-sm p-4 min-w-0">
          <div className="relative mb-3">
            <Search size={14} className="absolute left-3 top-1/2 -translate-y-1/2 text-muted-foreground" aria-hidden />
            <Input
              type="search"
              aria-label="Buscar produto"
              value={search}
              onChange={(e) => setSearch(e.target.value)}
              placeholder="Buscar produto ou SKU..."
              className="pl-9"
            />
          </div>

          {categories.length > 0 && (
            <div className="-mx-1 mb-2 flex gap-2 overflow-x-auto px-1 pb-2 [scrollbar-width:none] [&::-webkit-scrollbar]:hidden" role="group" aria-label="Categorias">
              {[{ id: null, name: 'Todas' }, ...categories].map((c) => (
                <button
                  key={c.id ?? 'all'}
                  type="button"
                  aria-pressed={categoryId === c.id}
                  onClick={() => { setCategoryId(c.id); setCatalogPage(1); }}
                  title={c.name}
                  className={cn(
                    'inline-flex h-10 items-center px-4 rounded-full text-sm font-medium whitespace-nowrap transition-colors max-w-[12rem] truncate shrink-0',
                    categoryId === c.id ? 'bg-primary text-primary-foreground' : 'bg-muted text-muted-foreground hover:bg-muted/80',
                  )}
                >
                  {c.name}
                </button>
              ))}
            </div>
          )}

          {catalogQuery.isLoading ? (
            <div className="grid grid-cols-2 sm:grid-cols-3 xl:grid-cols-4 gap-3">
              {Array.from({ length: 8 }, (_, i) => <Skeleton key={i} className="h-24 w-full" />)}
            </div>
          ) : catalogQuery.isError ? (
            <QueryError error={catalogQuery.error} onRetry={() => catalogQuery.refetch()} what="os produtos" />
          ) : products.length === 0 ? (
            <div className="flex flex-col items-center justify-center py-12 gap-2 text-center">
              <Package size={32} className="text-muted-foreground/40" aria-hidden />
              <p className="text-muted-foreground text-sm">
                {debouncedSearch ? 'Nenhum produto encontrado.' : 'Nenhum produto à venda. Cadastre produtos e variantes no Estoque.'}
              </p>
            </div>
          ) : (
            <>
              <div className="grid grid-cols-2 sm:grid-cols-3 xl:grid-cols-4 gap-3">
                {products.map((p) => <CatalogProductCard key={p.id} product={p} onSelect={handleProductSelect} />)}
              </div>
              {totalCatalogPages > 1 && (
                <div className="flex items-center justify-center gap-2 mt-4">
                  <Button variant="outline" size="icon" className="h-10 w-10" aria-label="Página anterior" disabled={catalogPage <= 1} onClick={() => setCatalogPage((p) => p - 1)}>
                    <ChevronLeft size={14} />
                  </Button>
                  <span className="text-xs text-muted-foreground">{catalogPage} de {totalCatalogPages}</span>
                  <Button variant="outline" size="icon" className="h-10 w-10" aria-label="Próxima página" disabled={catalogPage >= totalCatalogPages} onClick={() => setCatalogPage((p) => p + 1)}>
                    <ChevronRight size={14} />
                  </Button>
                </div>
              )}
            </>
          )}
        </section>

        {/* Cart */}
        {/* On the phone the cart sits below the catalog; this bar keeps the total in sight and jumps to it. */}
        {cart.length > 0 && (
          <div className="sticky bottom-[calc(4.5rem+env(safe-area-inset-bottom))] z-10 flex items-center justify-between gap-3 rounded-lg bg-foreground px-4 py-2.5 text-background shadow-lg lg:hidden">
            <span className="text-sm">
              {formatQuantity(itemCount)} {itemCount === 1 ? 'item' : 'itens'} · <span className="font-semibold tabular-nums">{discountProblem ? '—' : formatCurrency(totals.total)}</span>
            </span>
            <Button size="sm" variant="secondary" className="h-10 px-4" onClick={() => showCart()}>
              Ver carrinho
            </Button>
          </div>
        )}

        <section ref={cartRef} aria-label="Carrinho" className="scroll-mt-20 bg-card rounded-lg shadow-sm flex flex-col lg:sticky lg:top-20 lg:self-start">
          <div className="px-4 py-3 border-b flex items-center justify-between">
            <h2 className="font-semibold text-sm flex items-center gap-2">
              <ShoppingCart size={16} className="text-primary" aria-hidden /> Carrinho
              {cart.length > 0 && <span className="text-muted-foreground font-normal">({cart.length})</span>}
            </h2>
            {cart.length > 0 && (
              <Button variant="ghost" size="sm" className="h-10 text-xs text-destructive px-3" onClick={clearCart}>Limpar</Button>
            )}
          </div>

          <div className="px-4 max-h-80 overflow-y-auto">
            {cart.length === 0 ? (
              <p className="text-sm text-muted-foreground text-center py-10">Toque num produto para colocar no carrinho.</p>
            ) : (
              <ul className="py-1">
                {cart.map((item) => (
                  <CartLine
                    key={item.variantId}
                    item={item}
                    onQuantityChange={(quantity) => changeQuantity(item.variantId, quantity)}
                    onRemove={() => setCart((items) => items.filter((i) => i.variantId !== item.variantId))}
                  />
                ))}
              </ul>
            )}
          </div>

          <div className="border-t px-4 py-4 space-y-3">
            <div>
              <div className="flex items-center gap-2">
                <Label htmlFor="pdv-discount" className="text-sm shrink-0">Desconto (R$)</Label>
                <MoneyInput
                  id="pdv-discount"
                  value={discountText}
                  onChange={(e) => setDiscountText(e.target.value)}
                  aria-invalid={!!discountProblem}
                  aria-describedby={discountProblem ? 'pdv-discount-error' : undefined}
                  className="h-10 text-sm"
                  disabled={cart.length === 0}
                />
              </div>
              {discountProblem && <p id="pdv-discount-error" role="alert" className="text-xs text-destructive mt-1">{discountProblem}</p>}
            </div>

            <div className="space-y-1 text-sm">
              <div className="flex justify-between text-muted-foreground"><span>Subtotal</span><span>{formatCurrency(totals.gross)}</span></div>
              {totals.discount > 0 && !discountProblem && (
                <div className="flex justify-between text-muted-foreground"><span>Desconto</span><span>− {formatCurrency(totals.discount)}</span></div>
              )}
              <div className="flex justify-between font-bold text-base border-t pt-2">
                <span>Total</span><span>{discountProblem ? '—' : formatCurrency(totals.total)}</span>
              </div>
            </div>

            <Button
              onClick={() => setCheckoutOpen(true)}
              disabled={cart.length === 0 || !!discountProblem || totals.total <= 0}
              className="w-full bg-accent text-accent-foreground hover:bg-accent/90 font-semibold"
            >
              Finalizar venda
            </Button>
          </div>
        </section>
      </div>

      <section aria-labelledby="session-sales-title" className="bg-card rounded-lg shadow-sm mt-4">
        <h2 id="session-sales-title" className="font-semibold text-sm px-4 py-3 border-b">
          {/* The API returns only the technician's own sales. */}
          {role === 'Technician' ? 'Suas vendas neste caixa' : 'Vendas deste caixa'}
        </h2>
        <div className="px-4 py-3">
          <SessionSales sessionId={session.id} onCancelRequest={setCancelTarget} />
        </div>
      </section>

      <VariantPickerDialog product={pickerProduct} onClose={() => setPickerProduct(null)} onAdd={putInCart} />

      <CheckoutDialog
        open={checkoutOpen}
        onClose={() => setCheckoutOpen(false)}
        cart={cart}
        discount={totals.discount}
        total={totals.total}
        sessionId={session.id}
        requestId={requestId}
        onCompleted={handleSaleCompleted}
        onRequestIdRejected={() => setRequestId(newRequestId())}
      />

      <CashMovementDialog type={movementType} sessionId={session.id} onClose={() => setMovementType(null)} />

      <CloseCashDialog open={closeOpen} session={session} onClose={() => setCloseOpen(false)} onClosed={handleCashClosed} />

      <ConfirmDialog
        open={!!cancelTarget}
        onClose={() => setCancelTarget(null)}
        onConfirm={() => { if (cancelTarget) cancelMutation.mutate(cancelTarget); setCancelTarget(null); }}
        title={`Cancelar a venda ${cancelTarget?.number ?? ''}?`}
        description="O valor sai do caixa e do Financeiro, e os produtos voltam para o estoque. Não dá para desfazer."
        confirmLabel="Cancelar venda"
      />
    </div>
  );
}
