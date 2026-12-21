import { useEffect, useState } from 'react';
import {
  Search, ShoppingCart, Trash2, Plus, Minus, X, AlertTriangle,
  ArrowDownCircle, ArrowUpCircle, LockKeyhole, ChevronLeft, ChevronRight,
  CheckCircle2, Ban, FileDown, Package,
} from 'lucide-react';
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { toast } from 'sonner';
import PageHeader from '@/components/PageHeader';
import QueryError from '@/components/QueryError';
import ConfirmDialog from '@/components/ConfirmDialog';
import MoneyInput from '@/components/MoneyInput';
import ClientCombobox, { type SelectedClient } from '@/components/ClientCombobox';
import { Button } from '@/components/ui/button';
import { Input } from '@/components/ui/input';
import { Label } from '@/components/ui/label';
import { Badge } from '@/components/ui/badge';
import { Skeleton } from '@/components/ui/skeleton';
import { Dialog, DialogContent, DialogDescription, DialogHeader, DialogTitle } from '@/components/ui/dialog';
import { Select, SelectContent, SelectItem, SelectTrigger, SelectValue } from '@/components/ui/select';
import api from '@/lib/axios';
import { getApiErrorMessage, getApiErrorStatus } from '@/lib/api-error';
import { formatTimestamp } from '@/lib/date';
import { cn, formatCurrency, formatPtBR, parseMoneyPtBR } from '@/lib/utils';
import {
  addToCart, cartTotals, formatQuantity, getDiscountProblem, newRequestId, PAYMENT_LABELS, parseQuantity,
  paymentBalance, paymentsToRequest, sellableVariants, variantLabel, variantPrice,
  type CartItem, type PaymentLine,
} from '@/lib/pdv';
import { usePermissions } from '@/hooks/use-permissions';
import { useSingleSubmit } from '@/hooks/useSingleSubmit';
import { useCompanyStore } from '@/stores/companyStore';
import type {
  CashMovementType, CashRegisterReport, CashRegisterSession, PagedResponse,
  PaymentMethod, Product, ProductCategory, ProductVariant, Sale,
} from '@/types';

const SALE_STATUS_LABELS: Record<Sale['status'], string> = {
  Open: 'Aberta',
  Completed: 'Concluída',
  Cancelled: 'Cancelada',
};

// ── Open cash register ───────────────────────────────────────────────────────

function OpenCashPanel({ onOpened }: { onOpened: (session: CashRegisterSession) => void }) {
  const [amount, setAmount] = useState('');

  const openMutation = useMutation({
    mutationFn: async () => {
      const res = await api.post<{ data: CashRegisterSession }>('/api/cash-register/open', {
        openingAmount: parseMoneyPtBR(amount),
      });
      return res.data.data;
    },
    onSuccess: (session) => {
      toast.success('Caixa aberto.');
      onOpened(session);
    },
    onError: (e) => toast.error(getApiErrorMessage(e, 'Erro ao abrir o caixa.')),
  });
  const submitOnce = useSingleSubmit(openMutation.isPending);

  return (
    <div className="flex items-center justify-center py-12">
      <form
        className="bg-card rounded-lg shadow-sm border max-w-sm w-full p-6 sm:p-8 space-y-6"
        onSubmit={(e) => { e.preventDefault(); submitOnce(() => openMutation.mutateAsync()); }}
      >
        <div className="flex flex-col items-center text-center gap-3">
          <div className="w-12 h-12 rounded-full bg-primary/10 flex items-center justify-center">
            <LockKeyhole size={24} className="text-primary" aria-hidden />
          </div>
          <h1 className="text-xl font-bold">Abrir caixa</h1>
          <p className="text-muted-foreground text-sm">Informe o dinheiro que já está na gaveta para começar a vender.</p>
        </div>
        <div>
          <Label htmlFor="opening-amount">Valor inicial em dinheiro</Label>
          <MoneyInput id="opening-amount" value={amount} onChange={(e) => setAmount(e.target.value)} className="mt-1 h-11 text-lg" autoFocus />
          <p className="text-xs text-muted-foreground mt-1">Deixe em branco se a gaveta está vazia.</p>
        </div>
        <Button type="submit" disabled={openMutation.isPending} className="w-full h-11 bg-accent text-accent-foreground hover:bg-accent/90">
          {openMutation.isPending ? 'Abrindo...' : 'Abrir caixa'}
        </Button>
      </form>
    </div>
  );
}

// ── Withdrawal / deposit ─────────────────────────────────────────────────────

const MOVEMENT_TEXT: Record<CashMovementType, { title: string; notesLabel: string; placeholder: string; done: string }> = {
  Withdrawal: { title: 'Sangria', notesLabel: 'Motivo', placeholder: 'Ex.: pagamento de fornecedor', done: 'Sangria registrada.' },
  Deposit: { title: 'Suprimento', notesLabel: 'Observação', placeholder: 'Ex.: troco para o caixa', done: 'Suprimento registrado.' },
};

function CashMovementDialog({ type, sessionId, onClose }: { type: CashMovementType | null; sessionId: string; onClose: () => void }) {
  const qc = useQueryClient();
  const [amount, setAmount] = useState('');
  const [notes, setNotes] = useState('');

  useEffect(() => { if (type) { setAmount(''); setNotes(''); } }, [type]);

  const movementMutation = useMutation({
    mutationFn: (movementType: CashMovementType) =>
      api.post(`/api/cash-register/${sessionId}/movement`, {
        type: movementType,
        amount: parseMoneyPtBR(amount),
        notes: notes.trim() || null,
      }),
    onSuccess: (_, movementType) => {
      qc.invalidateQueries({ queryKey: ['cash-register-report', sessionId] });
      toast.success(MOVEMENT_TEXT[movementType].done);
      onClose();
    },
    onError: (e) => toast.error(getApiErrorMessage(e, 'Erro ao registrar a movimentação.')),
  });
  const submitOnce = useSingleSubmit(movementMutation.isPending);

  if (!type) return null;
  const text = MOVEMENT_TEXT[type];

  const handleSubmit = () => {
    if (parseMoneyPtBR(amount) <= 0) { toast.error('Informe um valor maior que zero.'); return; }
    submitOnce(() => movementMutation.mutateAsync(type));
  };

  return (
    <Dialog open onOpenChange={(isOpen) => { if (!isOpen) onClose(); }}>
      <DialogContent className="max-w-sm">
        <DialogHeader>
          <DialogTitle>{text.title}</DialogTitle>
          <DialogDescription>
            {type === 'Withdrawal' ? 'Dinheiro que sai da gaveta.' : 'Dinheiro que entra na gaveta.'}
          </DialogDescription>
        </DialogHeader>
        <form className="space-y-4" onSubmit={(e) => { e.preventDefault(); handleSubmit(); }}>
          <div>
            <Label htmlFor="movement-amount">Valor</Label>
            <MoneyInput id="movement-amount" value={amount} onChange={(e) => setAmount(e.target.value)} className="mt-1" autoFocus />
          </div>
          <div>
            <Label htmlFor="movement-notes">{text.notesLabel}</Label>
            <Input id="movement-notes" value={notes} onChange={(e) => setNotes(e.target.value)} placeholder={text.placeholder} className="mt-1" />
          </div>
          <div className="flex justify-end gap-2">
            <Button type="button" variant="outline" onClick={onClose}>Voltar</Button>
            <Button type="submit" disabled={movementMutation.isPending}>
              {movementMutation.isPending ? 'Registrando...' : `Registrar ${text.title.toLowerCase()}`}
            </Button>
          </div>
        </form>
      </DialogContent>
    </Dialog>
  );
}

// ── Close cash register ──────────────────────────────────────────────────────

function ReportRow({ label, value, className }: { label: string; value: string; className?: string }) {
  return (
    <div className={cn('flex justify-between gap-4', className)}>
      <span className="text-muted-foreground">{label}</span>
      <span>{value}</span>
    </div>
  );
}

function CashReportSummary({ report }: { report: CashRegisterReport }) {
  return (
    <div className="rounded-lg border bg-muted/30 p-4 space-y-2 text-sm">
      <ReportRow
        label={`Vendas (${report.saleCount})`}
        value={formatCurrency(report.totalSales)}
        className="font-semibold [&>span:first-child]:text-foreground"
      />
      <ReportRow label="Dinheiro" value={formatCurrency(report.totalByCash)} />
      <ReportRow label="Cartão" value={formatCurrency(report.totalByCard)} />
      <ReportRow label="Pix" value={formatCurrency(report.totalByPix)} />
      <ReportRow label="Sangrias" value={`− ${formatCurrency(report.totalWithdrawals)}`} className="border-t pt-2" />
      <ReportRow label="Suprimentos" value={`+ ${formatCurrency(report.totalDeposits)}`} />
      <ReportRow
        label="Dinheiro esperado na gaveta"
        value={formatCurrency(report.expectedCashBalance)}
        className="border-t pt-2 font-semibold [&>span:first-child]:text-foreground"
      />
    </div>
  );
}

function CashDifference({ report, declared }: { report: CashRegisterReport; declared: string }) {
  if (declared === '') return null;
  const difference = parseMoneyPtBR(declared) - report.expectedCashBalance;

  return (
    <p
      role="status"
      className={cn(
        'rounded-lg px-4 py-3 text-sm font-medium flex justify-between border',
        difference === 0 ? 'bg-success/10 border-success/30' : difference > 0 ? 'bg-primary/10 border-primary/30' : 'bg-destructive/10 border-destructive/30',
      )}
    >
      <span>Diferença</span>
      <span>
        {difference > 0 ? '+' : ''}{formatCurrency(difference)}
        {difference > 0 ? ' (sobra)' : difference < 0 ? ' (falta)' : ''}
      </span>
    </p>
  );
}

function CloseCashDialog({ open, session, onClose, onClosed }: {
  open: boolean;
  session: CashRegisterSession;
  onClose: () => void;
  onClosed: () => void;
}) {
  // Technicians close the register by counting the drawer, without seeing the totals.
  const { canManageCash } = usePermissions();
  const [declared, setDeclared] = useState('');

  const reportQuery = useQuery({
    queryKey: ['cash-register-report', session.id],
    queryFn: async () => {
      const res = await api.get<{ data: CashRegisterReport }>(`/api/cash-register/${session.id}/report`);
      return res.data.data;
    },
    enabled: open && canManageCash,
  });

  useEffect(() => { if (open) setDeclared(''); }, [open]);

  const closeMutation = useMutation({
    mutationFn: () => api.post('/api/cash-register/close', { closingAmount: parseMoneyPtBR(declared) }),
    onSuccess: () => {
      toast.success('Caixa fechado.');
      onClosed();
    },
    onError: (e) => toast.error(getApiErrorMessage(e, 'Erro ao fechar o caixa.')),
  });
  const submitOnce = useSingleSubmit(closeMutation.isPending);

  const renderBody = () => {
    if (canManageCash && reportQuery.isLoading) {
      return <div className="space-y-2">{[1, 2, 3, 4].map((i) => <Skeleton key={i} className="h-7 w-full" />)}</div>;
    }
    if (canManageCash && reportQuery.isError) {
      return <QueryError error={reportQuery.error} onRetry={() => reportQuery.refetch()} what="o resumo do caixa" />;
    }
    return (
      <form className="space-y-4" onSubmit={(e) => { e.preventDefault(); submitOnce(() => closeMutation.mutateAsync()); }}>
        {reportQuery.data && <CashReportSummary report={reportQuery.data} />}

        <div>
          <Label htmlFor="close-declared">Dinheiro contado na gaveta</Label>
          <MoneyInput id="close-declared" value={declared} onChange={(e) => setDeclared(e.target.value)} className="mt-1" autoFocus />
        </div>

        {reportQuery.data && <CashDifference report={reportQuery.data} declared={declared} />}

        <div className="flex justify-end gap-2">
          <Button type="button" variant="outline" onClick={onClose}>Voltar</Button>
          <Button
            type="submit"
            disabled={closeMutation.isPending || declared === ''}
            className="bg-destructive text-destructive-foreground hover:bg-destructive/90"
          >
            {closeMutation.isPending ? 'Fechando...' : 'Fechar caixa'}
          </Button>
        </div>
      </form>
    );
  };

  return (
    <Dialog open={open} onOpenChange={(isOpen) => { if (!isOpen) onClose(); }}>
      <DialogContent className="max-w-lg max-h-[90vh] overflow-y-auto">
        <DialogHeader>
          <DialogTitle>Fechar caixa</DialogTitle>
          <DialogDescription>
            {canManageCash ? 'Confira os valores e conte o dinheiro da gaveta.' : 'Conte o dinheiro da gaveta e informe o valor.'}
            {' '}Depois de fechado, o caixa não reabre e as vendas dele não podem mais ser canceladas.
          </DialogDescription>
        </DialogHeader>
        {renderBody()}
      </DialogContent>
    </Dialog>
  );
}

// ── Variant picker ───────────────────────────────────────────────────────────

function VariantPickerDialog({ product, onClose, onAdd }: {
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

// ── Checkout ─────────────────────────────────────────────────────────────────

interface CheckoutDialogProps {
  open: boolean;
  onClose: () => void;
  cart: CartItem[];
  discount: number;
  total: number;
  sessionId: string;
  requestId: string;
  onCompleted: (sale: Sale, alreadyRegistered: boolean) => void;
  /** The API refused this requestId (409, e.g. already used with other data): the next attempt needs a new one. */
  onRequestIdRejected: () => void;
}

function CheckoutDialog({
  open, onClose, cart, discount, total, sessionId, requestId, onCompleted, onRequestIdRejected,
}: CheckoutDialogProps) {
  const { role } = usePermissions();
  const [client, setClient] = useState<SelectedClient | null>(null);
  const [payments, setPayments] = useState<PaymentLine[]>([]);

  // Each time the checkout opens, start with one cash payment of the whole total.
  useEffect(() => {
    if (open) {
      setClient(null);
      setPayments([{ method: 'Cash', amount: formatPtBR(total) }]);
    }
  }, [open, total]);

  const balance = paymentBalance(payments, total);

  const saleMutation = useMutation({
    mutationFn: async () => {
      const res = await api.post<{ data: Sale }>('/api/sales', {
        requestId,
        clientId: client?.id ?? null,
        cashRegisterSessionId: sessionId,
        items: cart.map((i) => ({ productVariantId: i.variantId, quantity: i.quantity })),
        payments: paymentsToRequest(payments),
        discountAmount: discount,
      });
      // 200 means this requestId was already sold (a retry); 201 is a new sale.
      return { sale: res.data.data, alreadyRegistered: res.status === 200 };
    },
    onSuccess: ({ sale, alreadyRegistered }) => onCompleted(sale, alreadyRegistered),
    onError: (e) => {
      // A 409 means no sale was made with this id, so trying again safely needs a new one.
      if (getApiErrorStatus(e) === 409) onRequestIdRejected();
      toast.error(getApiErrorMessage(e, 'Erro ao registrar a venda.'));
    },
  });
  const submitOnce = useSingleSubmit(saleMutation.isPending);

  const updatePayment = (index: number, change: Partial<PaymentLine>) =>
    setPayments((lines) => lines.map((line, i) => (i === index ? { ...line, ...change } : line)));

  const addPayment = () =>
    setPayments((lines) => [...lines, { method: 'Pix', amount: balance.remaining > 0 ? formatPtBR(balance.remaining) : '' }]);

  return (
    <Dialog open={open} onOpenChange={(isOpen) => { if (!isOpen && !saleMutation.isPending) onClose(); }}>
      <DialogContent className="max-w-lg max-h-[90vh] overflow-y-auto">
        <DialogHeader>
          <DialogTitle>Finalizar venda</DialogTitle>
          <DialogDescription>Total de {formatCurrency(total)}</DialogDescription>
        </DialogHeader>

        <form className="space-y-5" onSubmit={(e) => { e.preventDefault(); if (balance.isExact) submitOnce(() => saleMutation.mutateAsync()); }}>
          <div>
            <Label htmlFor="sale-client">Cliente (opcional)</Label>
            <ClientCombobox
              inputId="sale-client"
              selected={client}
              onSelect={setClient}
              emptyHint={role === 'Technician' ? 'Você vê só os clientes das suas OS.' : undefined}
            />
            {!client && <p className="text-xs text-muted-foreground mt-1">Sem cliente, a venda sai como "Consumidor final".</p>}
          </div>

          <fieldset>
            <div className="flex items-center justify-between mb-2">
              <legend className="text-sm font-medium">Pagamentos</legend>
              <Button type="button" variant="outline" size="sm" onClick={addPayment}>
                <Plus size={12} className="mr-1" /> Outra forma
              </Button>
            </div>
            <div className="space-y-2">
              {payments.map((payment, index) => (
                <div key={index} className="flex items-center gap-2">
                  <Select value={payment.method} onValueChange={(method) => updatePayment(index, { method: method as PaymentMethod })}>
                    <SelectTrigger className="w-40 shrink-0" aria-label={`Forma de pagamento ${index + 1}`}><SelectValue /></SelectTrigger>
                    <SelectContent>
                      {Object.entries(PAYMENT_LABELS).map(([method, label]) => (
                        <SelectItem key={method} value={method}>{label}</SelectItem>
                      ))}
                    </SelectContent>
                  </Select>
                  <MoneyInput
                    aria-label={`Valor do pagamento ${index + 1}`}
                    value={payment.amount}
                    onChange={(e) => updatePayment(index, { amount: e.target.value })}
                    className="flex-1"
                  />
                  {payments.length > 1 && (
                    <Button
                      type="button"
                      variant="ghost"
                      size="icon"
                      className="h-9 w-9 shrink-0 text-destructive"
                      aria-label={`Remover pagamento ${index + 1}`}
                      onClick={() => setPayments((lines) => lines.filter((_, i) => i !== index))}
                    >
                      <X size={14} />
                    </Button>
                  )}
                </div>
              ))}
            </div>

            <p
              role="status"
              className={cn(
                'mt-3 rounded-lg px-3 py-2 flex items-center justify-between text-sm font-medium border',
                balance.isExact ? 'bg-success/10 border-success/30' : 'bg-accent/10 border-accent/30',
              )}
            >
              <span>Pago: {formatCurrency(balance.paid)}</span>
              {balance.isExact
                ? <CheckCircle2 size={15} aria-label="Pagamentos conferem" />
                : <span>{balance.remaining > 0 ? `Faltam ${formatCurrency(balance.remaining)}` : `Passou ${formatCurrency(-balance.remaining)}`}</span>}
            </p>
          </fieldset>

          <div className="flex justify-end gap-2">
            <Button type="button" variant="outline" onClick={onClose} disabled={saleMutation.isPending}>Voltar</Button>
            <Button type="submit" disabled={saleMutation.isPending || !balance.isExact} className="bg-accent text-accent-foreground hover:bg-accent/90">
              {saleMutation.isPending ? 'Registrando...' : 'Confirmar venda'}
            </Button>
          </div>
        </form>
      </DialogContent>
    </Dialog>
  );
}

// ── Catalog card ─────────────────────────────────────────────────────────────

function ProductCard({ product, onSelect }: { product: Product; onSelect: (product: Product) => void }) {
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

// ── Cart line ────────────────────────────────────────────────────────────────

function CartLine({ item, onQuantityChange, onRemove }: {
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
          type="button" variant="outline" size="icon" className="h-7 w-7"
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
          className="h-7 w-14 text-center text-xs px-1"
        />
        <Button
          type="button" variant="outline" size="icon" className="h-7 w-7"
          aria-label={`Aumentar ${name}`}
          disabled={item.quantity + 1 > item.available}
          onClick={() => onQuantityChange(item.quantity + 1)}
        >
          <Plus size={12} />
        </Button>
      </div>
      <Button
        type="button" variant="ghost" size="icon" className="h-7 w-7 text-destructive shrink-0"
        aria-label={`Tirar ${name} do carrinho`}
        onClick={onRemove}
      >
        <Trash2 size={13} />
      </Button>
    </li>
  );
}

// ── Sales of the session ─────────────────────────────────────────────────────

function SessionSales({ sessionId, onCancelRequest }: { sessionId: string; onCancelRequest: (sale: Sale) => void }) {
  const { canCancelSales } = usePermissions();
  const [downloadingId, setDownloadingId] = useState<string | null>(null);

  const { data: sales = [], isLoading, isError, error, refetch } = useQuery({
    queryKey: ['pdv-sales', sessionId],
    queryFn: async () => {
      const res = await api.get<{ data: PagedResponse<Sale> }>('/api/sales', { params: { sessionId, pageSize: 50 } });
      return res.data.data.items;
    },
  });

  const downloadReceipt = async (sale: Sale) => {
    setDownloadingId(sale.id);
    try {
      const res = await api.get<Blob>(`/api/sales/${sale.id}/pdf`, { responseType: 'blob' });
      const url = URL.createObjectURL(new Blob([res.data], { type: 'application/pdf' }));
      const link = document.createElement('a');
      link.href = url;
      link.download = `recibo-${sale.number}.pdf`;
      link.click();
      URL.revokeObjectURL(url);
    } catch (e) {
      toast.error(getApiErrorMessage(e, 'Erro ao gerar o recibo.'));
    } finally {
      setDownloadingId(null);
    }
  };

  if (isLoading) return <div className="space-y-2">{[1, 2, 3].map((i) => <Skeleton key={i} className="h-9 w-full" />)}</div>;
  if (isError) return <QueryError error={error} onRetry={() => refetch()} what="as vendas do caixa" />;
  if (sales.length === 0) return <p className="text-center text-muted-foreground text-sm py-6">Nenhuma venda neste caixa ainda.</p>;

  return (
    <div className="relative overflow-x-auto">
      <table className="w-full text-sm">
        <thead>
          <tr className="text-left text-xs text-muted-foreground border-b">
            <th className="pb-2 pr-3 font-medium">Número</th>
            <th className="pb-2 pr-3 font-medium">Cliente</th>
            <th className="pb-2 pr-3 font-medium">Total</th>
            <th className="pb-2 pr-3 font-medium hidden md:table-cell">Pagamento</th>
            <th className="pb-2 pr-3 font-medium">Situação</th>
            <th className="pb-2 font-medium text-right"><span className="sr-only">Ações</span></th>
          </tr>
        </thead>
        <tbody>
          {sales.map((sale) => (
            <tr key={sale.id} className="border-b last:border-0">
              <td className="py-2 pr-3 font-mono text-xs font-semibold">{sale.number}</td>
              <td className="py-2 pr-3 text-muted-foreground">
                <span className="block truncate max-w-[10rem]" title={sale.clientName ?? undefined}>{sale.clientName ?? 'Consumidor final'}</span>
              </td>
              <td className="py-2 pr-3 font-semibold">{formatCurrency(sale.totalAmount)}</td>
              <td className="py-2 pr-3 text-muted-foreground text-xs hidden md:table-cell">
                {[...new Set(sale.payments.map((p) => PAYMENT_LABELS[p.method]))].join(', ')}
              </td>
              <td className="py-2 pr-3">
                <Badge variant="secondary" className={cn('text-[10px]', sale.status === 'Cancelled' && 'line-through')}>
                  {SALE_STATUS_LABELS[sale.status]}
                </Badge>
              </td>
              <td className="py-2 text-right">
                {sale.status === 'Completed' && (
                  <div className="inline-flex items-center gap-1">
                    <Button
                      variant="ghost" size="sm" className="h-7 text-xs px-2"
                      disabled={downloadingId === sale.id}
                      onClick={() => downloadReceipt(sale)}
                    >
                      <FileDown size={12} className="mr-1" /> Recibo
                    </Button>
                    {canCancelSales && (
                      <Button
                        variant="ghost" size="sm" className="h-7 text-xs text-destructive px-2"
                        aria-label={`Cancelar venda ${sale.number}`}
                        onClick={() => onCancelRequest(sale)}
                      >
                        <Ban size={12} className="mr-1" /> Cancelar
                      </Button>
                    )}
                  </div>
                )}
              </td>
            </tr>
          ))}
        </tbody>
      </table>
    </div>
  );
}

// ── Page ─────────────────────────────────────────────────────────────────────

export default function PdvPage() {
  const qc = useQueryClient();
  const { companyId } = useCompanyStore();
  const { role, canManageCash } = usePermissions();

  const [cart, setCart] = useState<CartItem[]>([]);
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

  return (
    <div>
      <PageHeader
        title="PDV"
        subtitle={`Caixa aberto em ${formatTimestamp(session.openedAt)} com ${formatCurrency(session.openingAmount)}`}
        action={
          <div className="flex flex-wrap gap-2">
            {canManageCash && (
              <>
                <Button variant="outline" size="sm" onClick={() => setMovementType('Withdrawal')}>
                  <ArrowDownCircle size={14} className="mr-1.5" aria-hidden /> Sangria
                </Button>
                <Button variant="outline" size="sm" onClick={() => setMovementType('Deposit')}>
                  <ArrowUpCircle size={14} className="mr-1.5" aria-hidden /> Suprimento
                </Button>
              </>
            )}
            <Button variant="outline" size="sm" className="text-destructive" onClick={() => setCloseOpen(true)}>
              <LockKeyhole size={14} className="mr-1.5" aria-hidden /> Fechar caixa
            </Button>
          </div>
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
            <div className="flex gap-2 overflow-x-auto pb-2 mb-2" role="group" aria-label="Categorias">
              {[{ id: null, name: 'Todas' }, ...categories].map((c) => (
                <button
                  key={c.id ?? 'all'}
                  type="button"
                  aria-pressed={categoryId === c.id}
                  onClick={() => { setCategoryId(c.id); setCatalogPage(1); }}
                  title={c.name}
                  className={cn(
                    'px-3 py-1 rounded-full text-xs font-medium whitespace-nowrap transition-colors max-w-[12rem] truncate shrink-0',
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
                {products.map((p) => <ProductCard key={p.id} product={p} onSelect={handleProductSelect} />)}
              </div>
              {totalCatalogPages > 1 && (
                <div className="flex items-center justify-center gap-2 mt-4">
                  <Button variant="outline" size="icon" className="h-8 w-8" aria-label="Página anterior" disabled={catalogPage <= 1} onClick={() => setCatalogPage((p) => p - 1)}>
                    <ChevronLeft size={14} />
                  </Button>
                  <span className="text-xs text-muted-foreground">{catalogPage} de {totalCatalogPages}</span>
                  <Button variant="outline" size="icon" className="h-8 w-8" aria-label="Próxima página" disabled={catalogPage >= totalCatalogPages} onClick={() => setCatalogPage((p) => p + 1)}>
                    <ChevronRight size={14} />
                  </Button>
                </div>
              )}
            </>
          )}
        </section>

        {/* Cart */}
        <section aria-label="Carrinho" className="bg-card rounded-lg shadow-sm flex flex-col lg:sticky lg:top-4 lg:self-start">
          <div className="px-4 py-3 border-b flex items-center justify-between">
            <h2 className="font-semibold text-sm flex items-center gap-2">
              <ShoppingCart size={16} className="text-primary" aria-hidden /> Carrinho
              {cart.length > 0 && <span className="text-muted-foreground font-normal">({cart.length})</span>}
            </h2>
            {cart.length > 0 && (
              <Button variant="ghost" size="sm" className="h-7 text-xs text-destructive px-2" onClick={clearCart}>Limpar</Button>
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
                  className="h-8 text-sm"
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
