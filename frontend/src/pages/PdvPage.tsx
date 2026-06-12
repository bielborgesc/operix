import { useState, useEffect, useCallback } from 'react';
import {
  Search, ShoppingCart, Trash2, Plus, Minus, X,
  CreditCard, Banknote, QrCode, AlertTriangle,
  ArrowDownCircle, ArrowUpCircle, LockKeyhole, ChevronLeft,
  ChevronRight, CheckCircle2, Ban, FileDown,
} from 'lucide-react';
import { useQuery, useMutation, useQueryClient } from '@tanstack/react-query';
import { Button } from '@/components/ui/button';
import { Input } from '@/components/ui/input';
import { Label } from '@/components/ui/label';
import { Badge } from '@/components/ui/badge';
import { Skeleton } from '@/components/ui/skeleton';
import { Dialog, DialogContent, DialogHeader, DialogTitle } from '@/components/ui/dialog';
import { Select, SelectContent, SelectItem, SelectTrigger, SelectValue } from '@/components/ui/select';
import { Tabs, TabsList, TabsTrigger } from '@/components/ui/tabs';
import { cn, formatCurrency, parsePtBR, formatPtBR } from '@/lib/utils';
import { toast } from 'sonner';
import api from '@/lib/axios';
import { useCompanyStore } from '@/stores/companyStore';
import type {
  CashRegisterSession,
  CashRegisterReport,
  ProductCategory,
  ProductResponse,
  VariantResponse,
  CartItem,
  Sale,
  PaymentMethod,
  PagedResponse,
  Client,
} from '@/types';

// ── Helpers ────────────────────────────────────────────────────────────────────

function variantLabel(v: VariantResponse): string {
  if (v.attributeValues.length === 0) return 'Padrão';
  return v.attributeValues.map((a) => a.value).join(' / ');
}

function effectivePrice(product: ProductResponse, variant: VariantResponse): number {
  return variant.priceOverride ?? product.basePrice;
}

function hasStock(v: VariantResponse): boolean {
  return v.stockQuantity > 0 && v.isActive;
}

function allVariantsOutOfStock(product: ProductResponse): boolean {
  const activeVariants = product.variants.filter((v) => v.isActive);
  if (activeVariants.length === 0) return true;
  return activeVariants.every((v) => v.stockQuantity === 0);
}

function cartItemKey(variantId: string): string {
  return variantId;
}

const PAYMENT_LABELS: Record<PaymentMethod, string> = {
  Cash: 'Dinheiro',
  CreditCard: 'Cartão de Crédito',
  DebitCard: 'Cartão de Débito',
  Pix: 'Pix',
};

function PaymentMethodIcon({ method }: { method: PaymentMethod }) {
  if (method === 'Cash') return <Banknote size={14} className="shrink-0" />;
  if (method === 'Pix') return <QrCode size={14} className="shrink-0" />;
  return <CreditCard size={14} className="shrink-0" />;
}

function formatDate(iso: string): string {
  return new Date(iso).toLocaleString('pt-BR', {
    day: '2-digit', month: '2-digit',
    hour: '2-digit', minute: '2-digit',
  });
}

// ── Open Cash Register Modal ───────────────────────────────────────────────────

interface OpenCashModalProps {
  onOpened: (session: CashRegisterSession) => void;
}

function OpenCashModal({ onOpened }: OpenCashModalProps) {
  const [amount, setAmount] = useState('');
  const [loading, setLoading] = useState(false);

  const handleOpen = async () => {
    const value = parsePtBR(amount);
    if (isNaN(value) || value < 0) {
      toast.error('Informe um valor inicial válido (pode ser 0).');
      return;
    }
    setLoading(true);
    try {
      const res = await api.post<{ data: CashRegisterSession }>('/api/cash-register/open', {
        openingAmount: value,
      });
      toast.success('Caixa aberto com sucesso.');
      onOpened(res.data.data);
    } catch (err: unknown) {
      const msg = (err as { response?: { data?: { message?: string } } })?.response?.data?.message;
      toast.error(msg ?? 'Erro ao abrir caixa.');
    } finally {
      setLoading(false);
    }
  };

  return (
    <div className="fixed inset-0 bg-background/95 backdrop-blur-sm flex items-center justify-center z-50 p-4">
      <div className="bg-white rounded-[10px] shadow-xl border max-w-md w-full p-8">
        <div className="flex flex-col items-center text-center gap-4 mb-8">
          <div className="w-14 h-14 rounded-full bg-primary/10 flex items-center justify-center">
            <LockKeyhole size={28} className="text-primary" />
          </div>
          <div>
            <h1 className="text-2xl font-bold">Abrir caixa</h1>
            <p className="text-muted-foreground text-sm mt-1">
              Informe o valor inicial em dinheiro para iniciar as vendas.
            </p>
          </div>
        </div>

        <div className="space-y-4">
          <div>
            <Label htmlFor="opening-amount">Valor inicial em caixa</Label>
            <Input
              id="opening-amount"
              value={amount}
              onChange={(e) => setAmount(e.target.value)}
              placeholder="0,00"
              className="mt-1 text-lg h-12"
              autoFocus
              onKeyDown={(e) => { if (e.key === 'Enter') handleOpen(); }}
            />
            <p className="text-xs text-muted-foreground mt-1">Use vírgula como separador decimal. Ex: 150,00</p>
          </div>

          <Button
            onClick={handleOpen}
            disabled={loading}
            className="w-full h-12 bg-accent text-accent-foreground hover:bg-accent/90 text-base font-semibold"
          >
            {loading ? 'Abrindo...' : 'Abrir caixa'}
          </Button>
        </div>
      </div>
    </div>
  );
}

// ── Cash Movement Modal ────────────────────────────────────────────────────────

interface CashMovementModalProps {
  open: boolean;
  onClose: () => void;
  type: 'Withdrawal' | 'Deposit';
  sessionId: string;
}

function CashMovementModal({ open, onClose, type, sessionId }: CashMovementModalProps) {
  const [amount, setAmount] = useState('');
  const [notes, setNotes] = useState('');
  const [loading, setLoading] = useState(false);

  useEffect(() => {
    if (open) { setAmount(''); setNotes(''); }
  }, [open]);

  const isWithdrawal = type === 'Withdrawal';
  const title = isWithdrawal ? 'Sangria' : 'Suprimento';

  const handleSubmit = async () => {
    const value = parsePtBR(amount);
    if (!value || value <= 0) {
      toast.error('Informe um valor maior que zero.');
      return;
    }
    setLoading(true);
    try {
      await api.post(`/api/cash-register/${sessionId}/movement`, {
        type,
        amount: value,
        notes: notes.trim() || undefined,
      });
      toast.success(`${title} registrada com sucesso.`);
      onClose();
    } catch (err: unknown) {
      const msg = (err as { response?: { data?: { message?: string } } })?.response?.data?.message;
      toast.error(msg ?? `Erro ao registrar ${title.toLowerCase()}.`);
    } finally {
      setLoading(false);
    }
  };

  return (
    <Dialog open={open} onOpenChange={(v) => { if (!v) onClose(); }}>
      <DialogContent className="max-w-sm">
        <DialogHeader>
          <DialogTitle className="flex items-center gap-2">
            {isWithdrawal
              ? <ArrowDownCircle size={18} className="text-destructive" />
              : <ArrowUpCircle size={18} className="text-green-600" />
            }
            {title}
          </DialogTitle>
        </DialogHeader>
        <div className="space-y-4 mt-2">
          <div>
            <Label htmlFor="mov-amount">Valor *</Label>
            <Input
              id="mov-amount"
              value={amount}
              onChange={(e) => setAmount(e.target.value)}
              placeholder="0,00"
              className="mt-1"
              autoFocus
            />
          </div>
          <div>
            <Label htmlFor="mov-notes">{isWithdrawal ? 'Motivo' : 'Observação'}</Label>
            <Input
              id="mov-notes"
              value={notes}
              onChange={(e) => setNotes(e.target.value)}
              placeholder={isWithdrawal ? 'Ex: Pagamento fornecedor' : 'Ex: Troco para o caixa'}
              className="mt-1"
            />
          </div>
          <div className="flex justify-end gap-2 pt-1">
            <Button variant="outline" onClick={onClose}>Cancelar</Button>
            <Button
              onClick={handleSubmit}
              disabled={loading}
              className={cn(
                isWithdrawal
                  ? 'bg-destructive text-destructive-foreground hover:bg-destructive/90'
                  : 'bg-green-600 text-white hover:bg-green-700'
              )}
            >
              {loading ? 'Registrando...' : `Confirmar ${title.toLowerCase()}`}
            </Button>
          </div>
        </div>
      </DialogContent>
    </Dialog>
  );
}

// ── Close Cash Modal ───────────────────────────────────────────────────────────

interface CloseCashModalProps {
  open: boolean;
  onClose: () => void;
  session: CashRegisterSession;
  onClosed: () => void;
}

function CloseCashModal({ open, onClose, session, onClosed }: CloseCashModalProps) {
  const [declared, setDeclared] = useState('');
  const [loading, setLoading] = useState(false);

  const { data: report, isLoading: loadingReport } = useQuery({
    queryKey: ['cash-register-report', session.id],
    queryFn: async () => {
      const res = await api.get<{ data: CashRegisterReport }>(`/api/cash-register/${session.id}/report`);
      return res.data.data;
    },
    enabled: open,
  });

  useEffect(() => {
    if (open) setDeclared('');
  }, [open]);

  const declaredValue = parsePtBR(declared);
  const diff = report ? declaredValue - report.expectedCashBalance : 0;

  const handleClose = async () => {
    if (declared === '') {
      toast.error('Informe o valor contado em caixa.');
      return;
    }
    setLoading(true);
    try {
      await api.post('/api/cash-register/close', { closingAmount: declaredValue });
      toast.success('Caixa fechado com sucesso.');
      onClosed();
    } catch (err: unknown) {
      const msg = (err as { response?: { data?: { message?: string } } })?.response?.data?.message;
      toast.error(msg ?? 'Erro ao fechar caixa.');
    } finally {
      setLoading(false);
    }
  };

  return (
    <Dialog open={open} onOpenChange={(v) => { if (!v) onClose(); }}>
      <DialogContent className="max-w-lg max-h-[90vh] overflow-y-auto">
        <DialogHeader>
          <DialogTitle>Fechar caixa</DialogTitle>
        </DialogHeader>

        {loadingReport ? (
          <div className="space-y-3 mt-4">
            {[1, 2, 3, 4].map((i) => <Skeleton key={i} className="h-8 w-full" />)}
          </div>
        ) : report && (
          <div className="space-y-4 mt-2">
            {/* Report summary */}
            <div className="rounded-lg border bg-muted/30 p-4 space-y-2 text-sm">
              <div className="flex justify-between">
                <span className="text-muted-foreground">Total de vendas</span>
                <span className="font-semibold">{formatCurrency(report.totalSales)}</span>
              </div>
              <div className="flex justify-between">
                <span className="text-muted-foreground">Dinheiro</span>
                <span>{formatCurrency(report.totalByCash)}</span>
              </div>
              <div className="flex justify-between">
                <span className="text-muted-foreground">Cartão</span>
                <span>{formatCurrency(report.totalByCard)}</span>
              </div>
              <div className="flex justify-between">
                <span className="text-muted-foreground">Pix</span>
                <span>{formatCurrency(report.totalByPix)}</span>
              </div>
              <div className="border-t pt-2 flex justify-between">
                <span className="text-muted-foreground">Sangrias</span>
                <span className="text-destructive">− {formatCurrency(report.totalWithdrawals)}</span>
              </div>
              <div className="flex justify-between">
                <span className="text-muted-foreground">Suprimentos</span>
                <span className="text-green-700">+ {formatCurrency(report.totalDeposits)}</span>
              </div>
              <div className="border-t pt-2 flex justify-between font-semibold">
                <span>Saldo esperado (dinheiro)</span>
                <span>{formatCurrency(report.expectedCashBalance)}</span>
              </div>
            </div>

            {/* Declared amount */}
            <div>
              <Label htmlFor="close-declared">Valor contado em caixa *</Label>
              <Input
                id="close-declared"
                value={declared}
                onChange={(e) => setDeclared(e.target.value)}
                placeholder="0,00"
                className="mt-1"
                autoFocus
              />
            </div>

            {/* Difference */}
            {declared !== '' && (
              <div className={cn(
                'rounded-lg px-4 py-3 text-sm font-medium flex justify-between',
                diff === 0
                  ? 'bg-green-50 border border-green-200 text-green-800'
                  : diff > 0
                    ? 'bg-blue-50 border border-blue-200 text-blue-800'
                    : 'bg-red-50 border border-red-200 text-red-800'
              )}>
                <span>Diferença</span>
                <span>
                  {diff > 0 ? '+' : ''}{formatCurrency(diff)}
                  {diff > 0 ? ' (sobra)' : diff < 0 ? ' (falta)' : ' ✓'}
                </span>
              </div>
            )}

            <div className="flex justify-end gap-2 pt-1">
              <Button variant="outline" onClick={onClose}>Cancelar</Button>
              <Button
                onClick={handleClose}
                disabled={loading || declared === ''}
                className="bg-destructive text-destructive-foreground hover:bg-destructive/90"
              >
                {loading ? 'Fechando...' : 'Confirmar fechamento'}
              </Button>
            </div>
          </div>
        )}
      </DialogContent>
    </Dialog>
  );
}

// ── Variant Picker Modal ───────────────────────────────────────────────────────

interface VariantPickerModalProps {
  open: boolean;
  onClose: () => void;
  product: ProductResponse | null;
  onAdd: (item: CartItem) => void;
}

function VariantPickerModal({ open, onClose, product, onAdd }: VariantPickerModalProps) {
  const [selectedVariant, setSelectedVariant] = useState<VariantResponse | null>(null);
  const [qty, setQty] = useState('1');

  useEffect(() => {
    if (open) {
      setSelectedVariant(null);
      setQty('1');
    }
  }, [open, product]);

  const handleAdd = () => {
    if (!product || !selectedVariant) {
      toast.error('Selecione uma variante.');
      return;
    }
    const quantity = parsePtBR(qty);
    if (quantity <= 0) {
      toast.error('Quantidade deve ser maior que zero.');
      return;
    }
    const price = effectivePrice(product, selectedVariant);
    onAdd({
      variantId: selectedVariant.id,
      productName: product.name,
      variantDescription: selectedVariant.attributeValues.length > 0 ? variantLabel(selectedVariant) : undefined,
      quantity,
      unitPrice: price,
      subtotal: quantity * price,
    });
    onClose();
  };

  if (!product) return null;
  const activeVariants = product.variants.filter((v) => v.isActive);

  return (
    <Dialog open={open} onOpenChange={(v) => { if (!v) onClose(); }}>
      <DialogContent className="max-w-md">
        <DialogHeader>
          <DialogTitle>{product.name}</DialogTitle>
          <p className="text-sm text-muted-foreground">{formatCurrency(product.basePrice)} · Selecione uma variante</p>
        </DialogHeader>

        <div className="space-y-4 mt-2">
          {/* Variant grid */}
          <div className="grid grid-cols-2 gap-2">
            {activeVariants.map((v) => {
              const inStock = hasStock(v);
              const price = effectivePrice(product, v);
              const isSelected = selectedVariant?.id === v.id;
              return (
                <button
                  key={v.id}
                  type="button"
                  disabled={!inStock}
                  onClick={() => setSelectedVariant(v)}
                  className={cn(
                    'relative flex flex-col items-start p-3 rounded-lg border text-left transition-all',
                    isSelected
                      ? 'border-primary bg-primary/5 shadow-sm'
                      : 'border-border hover:border-primary/40 hover:bg-muted/30',
                    !inStock && 'opacity-50 cursor-not-allowed bg-muted/20'
                  )}
                >
                  <span className="font-medium text-sm leading-tight">{variantLabel(v)}</span>
                  <span className="text-xs text-muted-foreground mt-0.5">{formatCurrency(price)}</span>
                  <span className={cn(
                    'text-xs mt-1 font-medium',
                    inStock ? 'text-green-700' : 'text-destructive'
                  )}>
                    {inStock ? `${v.stockQuantity} un` : 'Sem estoque'}
                  </span>
                  {isSelected && (
                    <CheckCircle2 size={14} className="absolute top-2 right-2 text-primary" />
                  )}
                </button>
              );
            })}
          </div>

          {/* Quantity */}
          <div>
            <Label htmlFor="variant-qty">Quantidade</Label>
            <div className="flex items-center gap-2 mt-1">
              <Button
                type="button"
                variant="outline"
                size="icon"
                className="h-9 w-9 shrink-0"
                onClick={() => setQty((q) => {
                  const v = Math.max(0.001, parsePtBR(q) - 1);
                  return formatPtBR(v);
                })}
              >
                <Minus size={14} />
              </Button>
              <Input
                id="variant-qty"
                value={qty}
                onChange={(e) => setQty(e.target.value)}
                className="text-center"
              />
              <Button
                type="button"
                variant="outline"
                size="icon"
                className="h-9 w-9 shrink-0"
                onClick={() => setQty((q) => formatPtBR(parsePtBR(q) + 1))}
              >
                <Plus size={14} />
              </Button>
            </div>
          </div>

          <div className="flex justify-end gap-2 pt-1">
            <Button variant="outline" onClick={onClose}>Cancelar</Button>
            <Button
              onClick={handleAdd}
              disabled={!selectedVariant}
              className="bg-accent text-accent-foreground hover:bg-accent/90"
            >
              Adicionar ao carrinho
            </Button>
          </div>
        </div>
      </DialogContent>
    </Dialog>
  );
}

// ── Checkout Modal ─────────────────────────────────────────────────────────────

interface PaymentLine {
  method: PaymentMethod;
  amount: string;
}

interface CheckoutModalProps {
  open: boolean;
  onClose: () => void;
  cart: CartItem[];
  discount: number;
  sessionId: string;
  onSuccess: (saleNumber: string) => void;
}

function CheckoutModal({ open, onClose, cart, discount, sessionId, onSuccess }: CheckoutModalProps) {
  const qc = useQueryClient();
  const [clientSearch, setClientSearch] = useState('');
  const [selectedClient, setSelectedClient] = useState<Client | null>(null);
  const [payments, setPayments] = useState<PaymentLine[]>([{ method: 'Cash', amount: '' }]);
  const [loading, setLoading] = useState(false);

  const total = cart.reduce((s, i) => s + i.subtotal, 0) - discount;

  // Client search
  const { data: clients = [] } = useQuery({
    queryKey: ['clients-search', clientSearch],
    queryFn: async () => {
      if (!clientSearch.trim()) return [];
      const res = await api.get<{ data: PagedResponse<Client> }>('/api/clients', {
        params: { search: clientSearch, pageSize: 8 },
      });
      return res.data.data.items;
    },
    enabled: clientSearch.length >= 2,
  });

  useEffect(() => {
    if (open) {
      setClientSearch('');
      setSelectedClient(null);
      setPayments([{ method: 'Cash', amount: formatPtBR(total) }]);
    }
  // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [open]);

  const totalPaid = payments.reduce((s, p) => s + parsePtBR(p.amount), 0);
  const diff = totalPaid - total;
  const isExact = Math.abs(diff) < 0.005;

  const addPayment = () => {
    setPayments((p) => [...p, { method: 'Pix', amount: '' }]);
  };

  const removePayment = (idx: number) => {
    setPayments((p) => p.filter((_, i) => i !== idx));
  };

  const updatePayment = (idx: number, field: keyof PaymentLine, val: string) => {
    setPayments((p) => {
      const updated = [...p];
      updated[idx] = { ...updated[idx], [field]: val as PaymentMethod };
      return updated;
    });
  };

  const handleConfirm = async () => {
    if (!isExact) {
      toast.error('A soma dos pagamentos deve ser igual ao total da venda.');
      return;
    }
    setLoading(true);
    try {
      const body = {
        clientId: selectedClient?.id ?? undefined,
        cashRegisterSessionId: sessionId,
        items: cart.map((i) => ({ productVariantId: i.variantId, quantity: i.quantity })),
        payments: payments.map((p) => ({ method: p.method, amount: parsePtBR(p.amount) })),
        discountAmount: discount > 0 ? discount : undefined,
      };
      const res = await api.post<{ data: { number: string } }>('/api/sales', body);
      qc.invalidateQueries({ queryKey: ['pdv-sales'] });
      onSuccess(res.data.data.number);
    } catch (err: unknown) {
      const msg = (err as { response?: { data?: { message?: string } } })?.response?.data?.message;
      toast.error(msg ?? 'Erro ao registrar venda.');
    } finally {
      setLoading(false);
    }
  };

  return (
    <Dialog open={open} onOpenChange={(v) => { if (!v) onClose(); }}>
      <DialogContent className="max-w-lg max-h-[90vh] overflow-y-auto">
        <DialogHeader>
          <DialogTitle>Finalizar venda — {formatCurrency(total)}</DialogTitle>
        </DialogHeader>

        <div className="space-y-5 mt-2">
          {/* Client search */}
          <div>
            <Label>Cliente (opcional)</Label>
            {selectedClient ? (
              <div className="flex items-center justify-between mt-1 px-3 py-2 rounded-lg border bg-primary/5">
                <div>
                  <p className="text-sm font-medium">{selectedClient.name}</p>
                  {selectedClient.phone && (
                    <p className="text-xs text-muted-foreground">{selectedClient.phone}</p>
                  )}
                </div>
                <Button
                  type="button"
                  variant="ghost"
                  size="icon"
                  className="h-7 w-7 shrink-0"
                  onClick={() => { setSelectedClient(null); setClientSearch(''); }}
                >
                  <X size={14} />
                </Button>
              </div>
            ) : (
              <div className="relative mt-1">
                <Search size={14} className="absolute left-3 top-1/2 -translate-y-1/2 text-muted-foreground" />
                <Input
                  value={clientSearch}
                  onChange={(e) => setClientSearch(e.target.value)}
                  placeholder="Buscar cliente pelo nome..."
                  className="pl-9"
                />
                {clients.length > 0 && (
                  <div className="absolute top-full left-0 right-0 mt-1 bg-white border rounded-lg shadow-lg z-50 max-h-48 overflow-y-auto">
                    {clients.map((c) => (
                      <button
                        key={c.id}
                        type="button"
                        className="w-full text-left px-3 py-2 hover:bg-muted/50 text-sm"
                        onClick={() => { setSelectedClient(c); setClientSearch(''); }}
                      >
                        <span className="font-medium">{c.name}</span>
                        {c.phone && <span className="text-muted-foreground ml-2 text-xs">{c.phone}</span>}
                      </button>
                    ))}
                  </div>
                )}
              </div>
            )}
            {!selectedClient && (
              <p className="text-xs text-muted-foreground mt-1">Sem cliente = "Consumidor Final"</p>
            )}
          </div>

          {/* Payment methods */}
          <div>
            <div className="flex items-center justify-between mb-2">
              <Label>Pagamentos</Label>
              <Button type="button" variant="outline" size="sm" onClick={addPayment}>
                <Plus size={12} className="mr-1" />
                Adicionar
              </Button>
            </div>

            <div className="space-y-2">
              {payments.map((p, idx) => (
                <div key={idx} className="flex items-center gap-2">
                  <Select
                    value={p.method}
                    onValueChange={(v) => updatePayment(idx, 'method', v)}
                  >
                    <SelectTrigger className="w-44 shrink-0">
                      <SelectValue />
                    </SelectTrigger>
                    <SelectContent>
                      <SelectItem value="Cash">Dinheiro</SelectItem>
                      <SelectItem value="CreditCard">Cartão de Crédito</SelectItem>
                      <SelectItem value="DebitCard">Cartão de Débito</SelectItem>
                      <SelectItem value="Pix">Pix</SelectItem>
                    </SelectContent>
                  </Select>
                  <Input
                    value={p.amount}
                    onChange={(e) => updatePayment(idx, 'amount', e.target.value)}
                    placeholder="0,00"
                    className="flex-1"
                  />
                  {payments.length > 1 && (
                    <Button
                      type="button"
                      variant="ghost"
                      size="icon"
                      className="h-9 w-9 shrink-0 text-destructive hover:text-destructive"
                      onClick={() => removePayment(idx)}
                    >
                      <X size={14} />
                    </Button>
                  )}
                </div>
              ))}
            </div>

            {/* Payment summary */}
            <div className={cn(
              'mt-3 rounded-lg px-3 py-2 flex items-center justify-between text-sm font-medium',
              isExact
                ? 'bg-green-50 border border-green-200 text-green-800'
                : 'bg-orange-50 border border-orange-200 text-orange-800'
            )}>
              <span>Total pago: {formatCurrency(totalPaid)}</span>
              {!isExact && (
                <span className="text-xs">
                  {diff < 0
                    ? `Faltam ${formatCurrency(Math.abs(diff))}`
                    : `Sobram ${formatCurrency(diff)}`
                  }
                </span>
              )}
              {isExact && <CheckCircle2 size={15} />}
            </div>
          </div>

          <div className="flex justify-end gap-2 pt-1">
            <Button variant="outline" onClick={onClose}>Cancelar</Button>
            <Button
              onClick={handleConfirm}
              disabled={loading || !isExact}
              className="bg-accent text-accent-foreground hover:bg-accent/90"
            >
              {loading ? 'Confirmando...' : 'Confirmar venda'}
            </Button>
          </div>
        </div>
      </DialogContent>
    </Dialog>
  );
}

// ── Cancel Sale Confirm ────────────────────────────────────────────────────────

interface CancelSaleDialogProps {
  open: boolean;
  onClose: () => void;
  saleId: string | null;
  saleNumber: string;
  onCancelled: () => void;
}

function CancelSaleDialog({ open, onClose, saleId, saleNumber, onCancelled }: CancelSaleDialogProps) {
  const [loading, setLoading] = useState(false);

  const handleCancel = async () => {
    if (!saleId) return;
    setLoading(true);
    try {
      await api.patch(`/api/sales/${saleId}/cancel`);
      toast.success(`Venda ${saleNumber} cancelada.`);
      onCancelled();
    } catch (err: unknown) {
      const msg = (err as { response?: { data?: { message?: string } } })?.response?.data?.message;
      toast.error(msg ?? 'Erro ao cancelar venda.');
    } finally {
      setLoading(false);
      onClose();
    }
  };

  return (
    <Dialog open={open} onOpenChange={(v) => { if (!v) onClose(); }}>
      <DialogContent className="max-w-sm">
        <DialogHeader>
          <DialogTitle className="flex items-center gap-2 text-destructive">
            <Ban size={18} />
            Cancelar venda
          </DialogTitle>
        </DialogHeader>
        <div className="space-y-4 mt-2">
          <p className="text-sm text-muted-foreground">
            Tem certeza que deseja cancelar a venda <strong>{saleNumber}</strong>?
            O estoque <strong>não</strong> será reaberto (sem devolução no MVP).
          </p>
          <div className="flex justify-end gap-2">
            <Button variant="outline" onClick={onClose}>Não, manter</Button>
            <Button
              onClick={handleCancel}
              disabled={loading}
              className="bg-destructive text-destructive-foreground hover:bg-destructive/90"
            >
              {loading ? 'Cancelando...' : 'Sim, cancelar'}
            </Button>
          </div>
        </div>
      </DialogContent>
    </Dialog>
  );
}

// ── Product Card (PDV catalog) ─────────────────────────────────────────────────

interface PdvProductCardProps {
  product: ProductResponse;
  onSelect: (product: ProductResponse, variant?: VariantResponse) => void;
}

function PdvProductCard({ product, onSelect }: PdvProductCardProps) {
  const outOfStock = allVariantsOutOfStock(product);
  const activeVariants = product.variants.filter((v) => v.isActive);
  const singleVariant = activeVariants.length === 1 ? activeVariants[0] : null;

  const handleClick = () => {
    if (outOfStock) return;
    if (singleVariant) {
      onSelect(product, singleVariant);
    } else {
      onSelect(product);
    }
  };

  return (
    <button
      type="button"
      onClick={handleClick}
      disabled={outOfStock}
      className={cn(
        'bg-white rounded-[10px] border border-border p-3 text-left transition-all w-full',
        'hover:border-primary/40 hover:shadow-md active:scale-[0.98]',
        outOfStock && 'opacity-50 cursor-not-allowed hover:border-border hover:shadow-none'
      )}
    >
      {/* Category badge */}
      {product.categoryName && (
        <Badge variant="secondary" className="text-[10px] mb-1.5">{product.categoryName}</Badge>
      )}

      <p className="font-semibold text-sm leading-tight line-clamp-2">{product.name}</p>
      <p className="text-primary font-bold text-sm mt-1">{formatCurrency(product.basePrice)}</p>

      {outOfStock && (
        <Badge className="bg-red-100 text-red-700 hover:bg-red-100 text-[10px] mt-1.5 gap-1">
          <AlertTriangle size={9} />
          Sem estoque
        </Badge>
      )}

      {!outOfStock && activeVariants.length > 1 && (
        <p className="text-[10px] text-muted-foreground mt-1">{activeVariants.length} variantes</p>
      )}
    </button>
  );
}

// ── Cart Item Row ──────────────────────────────────────────────────────────────

interface CartItemRowProps {
  item: CartItem;
  onQuantityChange: (variantId: string, qty: number) => void;
  onRemove: (variantId: string) => void;
}

function CartItemRow({ item, onQuantityChange, onRemove }: CartItemRowProps) {
  const [qtyStr, setQtyStr] = useState(formatPtBR(item.quantity));

  useEffect(() => {
    setQtyStr(formatPtBR(item.quantity));
  }, [item.quantity]);

  const handleQtyBlur = () => {
    const v = parsePtBR(qtyStr);
    if (v > 0) {
      onQuantityChange(item.variantId, v);
      setQtyStr(formatPtBR(v));
    } else {
      setQtyStr(formatPtBR(item.quantity));
    }
  };

  return (
    <div className="flex items-center gap-2 py-2 border-b last:border-0">
      <div className="flex-1 min-w-0">
        <p className="text-sm font-medium leading-tight truncate">{item.productName}</p>
        {item.variantDescription && (
          <p className="text-xs text-muted-foreground">{item.variantDescription}</p>
        )}
        <p className="text-xs text-muted-foreground">{formatCurrency(item.unitPrice)} /un</p>
      </div>

      {/* Quantity control */}
      <div className="flex items-center gap-1 shrink-0">
        <Button
          type="button"
          variant="outline"
          size="icon"
          className="h-6 w-6"
          onClick={() => {
            const nv = Math.max(0.001, item.quantity - 1);
            onQuantityChange(item.variantId, nv);
          }}
        >
          <Minus size={10} />
        </Button>
        <Input
          value={qtyStr}
          onChange={(e) => setQtyStr(e.target.value)}
          onBlur={handleQtyBlur}
          className="h-7 w-14 text-center text-xs px-1"
        />
        <Button
          type="button"
          variant="outline"
          size="icon"
          className="h-6 w-6"
          onClick={() => onQuantityChange(item.variantId, item.quantity + 1)}
        >
          <Plus size={10} />
        </Button>
      </div>

      <span className="text-sm font-semibold w-16 text-right shrink-0">
        {formatCurrency(item.subtotal)}
      </span>

      <Button
        type="button"
        variant="ghost"
        size="icon"
        className="h-7 w-7 text-destructive hover:text-destructive shrink-0"
        onClick={() => onRemove(item.variantId)}
      >
        <Trash2 size={13} />
      </Button>
    </div>
  );
}

// ── Sales History Table ────────────────────────────────────────────────────────

interface SalesHistoryProps {
  sessionId: string;
  onCancelRequest: (sale: Sale) => void;
}

function SalesHistory({ sessionId, onCancelRequest }: SalesHistoryProps) {
  const [pdfLoadingId, setPdfLoadingId] = useState<string | null>(null);

  const downloadReceipt = async (sale: Sale) => {
    setPdfLoadingId(sale.id);
    try {
      const res = await api.get(`/api/sales/${sale.id}/pdf`, { responseType: 'blob' });
      const url = URL.createObjectURL(new Blob([res.data], { type: 'application/pdf' }));
      const a = document.createElement('a');
      a.href = url;
      a.download = `recibo-${sale.number}.pdf`;
      a.click();
      URL.revokeObjectURL(url);
    } catch {
      toast.error('Erro ao gerar recibo.');
    } finally {
      setPdfLoadingId(null);
    }
  };

  const { data, isLoading } = useQuery({
    queryKey: ['pdv-sales', sessionId],
    queryFn: async () => {
      const res = await api.get<{ data: PagedResponse<Sale> }>('/api/sales', {
        params: { sessionId, pageSize: 50 },
      });
      return res.data.data.items;
    },
    refetchInterval: 30_000,
  });

  const sales = data ?? [];

  const paymentSummary = (payments: Sale['payments']) => {
    return [...new Set(payments.map((p) => p.method))]
      .map((m) => PAYMENT_LABELS[m])
      .join(', ');
  };

  if (isLoading) {
    return (
      <div className="space-y-2">
        {[1, 2, 3].map((i) => <Skeleton key={i} className="h-10 w-full" />)}
      </div>
    );
  }

  if (sales.length === 0) {
    return (
      <p className="text-center text-muted-foreground text-sm py-6">
        Nenhuma venda registrada nessa sessão.
      </p>
    );
  }

  return (
    <div className="overflow-x-auto">
      <table className="w-full text-sm">
        <thead>
          <tr className="text-left text-xs text-muted-foreground border-b">
            <th className="pb-2 pr-3 font-medium">Número</th>
            <th className="pb-2 pr-3 font-medium">Cliente</th>
            <th className="pb-2 pr-3 font-medium">Total</th>
            <th className="pb-2 pr-3 font-medium hidden md:table-cell">Pagamentos</th>
            <th className="pb-2 pr-3 font-medium">Status</th>
            <th className="pb-2 font-medium text-right">Ação</th>
          </tr>
        </thead>
        <tbody>
          {sales.map((sale) => (
            <tr key={sale.id} className="border-b last:border-0">
              <td className="py-2 pr-3 font-mono text-xs font-semibold">{sale.number}</td>
              <td className="py-2 pr-3 text-muted-foreground truncate max-w-[100px]">
                {sale.clientName ?? 'Consumidor Final'}
              </td>
              <td className="py-2 pr-3 font-semibold">{formatCurrency(sale.totalAmount)}</td>
              <td className="py-2 pr-3 text-muted-foreground text-xs hidden md:table-cell">
                {paymentSummary(sale.payments)}
              </td>
              <td className="py-2 pr-3">
                <Badge className={cn(
                  'text-[10px]',
                  sale.status === 'Completed'
                    ? 'bg-green-100 text-green-700 hover:bg-green-100'
                    : sale.status === 'Cancelled'
                      ? 'bg-muted text-muted-foreground hover:bg-muted'
                      : 'bg-primary/10 text-primary hover:bg-primary/10'
                )}>
                  {sale.status === 'Completed' ? 'Concluída'
                    : sale.status === 'Cancelled' ? 'Cancelada'
                      : 'Aberta'}
                </Badge>
              </td>
              <td className="py-2 text-right">
                {sale.status === 'Completed' && (
                  <div className="inline-flex items-center gap-1">
                    <Button
                      variant="ghost"
                      size="sm"
                      className="h-7 text-xs px-2"
                      disabled={pdfLoadingId === sale.id}
                      onClick={() => downloadReceipt(sale)}
                    >
                      <FileDown size={12} className="mr-1" />
                      Recibo
                    </Button>
                    <Button
                      variant="ghost"
                      size="sm"
                      className="h-7 text-xs text-destructive hover:text-destructive px-2"
                      onClick={() => onCancelRequest(sale)}
                    >
                      <Ban size={12} className="mr-1" />
                      Cancelar
                    </Button>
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

// ── Main Page ──────────────────────────────────────────────────────────────────

export default function PdvPage() {
  const qc = useQueryClient();
  const { companyId } = useCompanyStore();

  // Cash register state
  const [session, setSession] = useState<CashRegisterSession | null | undefined>(undefined);

  // Cart state
  const [cart, setCart] = useState<CartItem[]>([]);
  const [discount, setDiscount] = useState('0');
  const discountValue = parsePtBR(discount);

  // Catalog state
  const [search, setSearch] = useState('');
  const [debouncedSearch, setDebouncedSearch] = useState('');
  const [activeCategory, setActiveCategory] = useState<string>('all');
  const [catalogPage, setCatalogPage] = useState(1);

  // Modals
  const [variantPickerProduct, setVariantPickerProduct] = useState<ProductResponse | null>(null);
  const [checkoutOpen, setCheckoutOpen] = useState(false);
  const [withdrawalOpen, setWithdrawalOpen] = useState(false);
  const [depositOpen, setDepositOpen] = useState(false);
  const [closeOpen, setCloseOpen] = useState(false);
  const [cancelTarget, setCancelTarget] = useState<Sale | null>(null);

  // Debounce search
  useEffect(() => {
    const t = setTimeout(() => { setDebouncedSearch(search); setCatalogPage(1); }, 400);
    return () => clearTimeout(t);
  }, [search]);

  // Load current session on mount
  useEffect(() => {
    api.get<{ data: CashRegisterSession | null }>('/api/cash-register/current')
      .then((res) => setSession(res.data.data ?? null))
      .catch(() => setSession(null));
  }, [companyId]);

  // Queries
  const { data: categories = [] } = useQuery({
    queryKey: ['product-categories', companyId],
    queryFn: async () => {
      const res = await api.get<{ data: ProductCategory[] }>('/api/product-categories');
      return res.data.data;
    },
    enabled: !!session,
  });

  const { data: catalogData, isLoading: loadingCatalog } = useQuery({
    queryKey: ['pdv-products', companyId, debouncedSearch, activeCategory, catalogPage],
    queryFn: async () => {
      const res = await api.get<{ data: PagedResponse<ProductResponse> }>('/api/products', {
        params: {
          search: debouncedSearch || undefined,
          categoryId: activeCategory !== 'all' ? activeCategory : undefined,
          page: catalogPage,
          pageSize: 24,
          isActive: true,
        },
      });
      return res.data.data;
    },
    enabled: !!session,
    placeholderData: (prev) => prev,
  });

  const products = catalogData?.items.filter((p) =>
    p.isActive && p.variants.some((v) => v.isActive)
  ) ?? [];
  const totalCatalogPages = catalogData?.totalPages ?? 1;

  // Cart calculations
  const subtotal = cart.reduce((s, i) => s + i.subtotal, 0);
  const clampedDiscount = Math.min(discountValue, subtotal);
  const total = Math.max(0, subtotal - clampedDiscount);

  // Cart handlers
  const addToCart = useCallback((item: CartItem) => {
    setCart((prev) => {
      const key = cartItemKey(item.variantId);
      const existing = prev.find((i) => cartItemKey(i.variantId) === key);
      if (existing) {
        return prev.map((i) =>
          cartItemKey(i.variantId) === key
            ? { ...i, quantity: i.quantity + item.quantity, subtotal: (i.quantity + item.quantity) * i.unitPrice }
            : i
        );
      }
      return [...prev, item];
    });
    toast.success(`${item.productName} adicionado ao carrinho.`);
  }, []);

  const updateQuantity = useCallback((variantId: string, qty: number) => {
    setCart((prev) =>
      prev.map((i) =>
        i.variantId === variantId
          ? { ...i, quantity: qty, subtotal: qty * i.unitPrice }
          : i
      )
    );
  }, []);

  const removeFromCart = useCallback((variantId: string) => {
    setCart((prev) => prev.filter((i) => i.variantId !== variantId));
  }, []);

  // Product select handler
  const handleProductSelect = useCallback((product: ProductResponse, variant?: VariantResponse) => {
    if (variant) {
      if (!hasStock(variant)) {
        toast.error('Produto sem estoque.');
        return;
      }
      addToCart({
        variantId: variant.id,
        productName: product.name,
        variantDescription: variant.attributeValues.length > 0 ? variantLabel(variant) : undefined,
        quantity: 1,
        unitPrice: effectivePrice(product, variant),
        subtotal: effectivePrice(product, variant),
      });
    } else {
      setVariantPickerProduct(product);
    }
  }, [addToCart]);

  const hasOutOfStockInCart = cart.some((item) => {
    // We can only check via product catalog data, best-effort
    const product = products.find((p) =>
      p.variants.some((v) => v.id === item.variantId)
    );
    if (!product) return false;
    const variant = product.variants.find((v) => v.id === item.variantId);
    return variant ? variant.stockQuantity === 0 : false;
  });

  const handleCheckoutSuccess = (saleNumber: string) => {
    setCart([]);
    setDiscount('0');
    setCheckoutOpen(false);
    qc.invalidateQueries({ queryKey: ['pdv-sales'] });
    qc.invalidateQueries({ queryKey: ['pdv-products'] });
    toast.success(`Venda ${saleNumber} registrada com sucesso!`);
  };

  const handleCashClosed = () => {
    setSession(null);
    setCart([]);
    setDiscount('0');
    setCloseOpen(false);
  };

  // Loading state
  if (session === undefined) {
    return (
      <div className="p-6 space-y-4">
        <Skeleton className="h-10 w-64" />
        <Skeleton className="h-64 w-full" />
      </div>
    );
  }

  // Guard — no open session
  if (session === null) {
    return <OpenCashModal onOpened={(s) => setSession(s)} />;
  }

  return (
    <div className="flex flex-col h-full min-h-screen bg-[#F8FAFC]">
      {/* Top bar */}
      <div className="bg-white border-b px-4 py-3 flex items-center justify-between gap-4 shrink-0">
        <div>
          <h1 className="font-bold text-lg leading-tight">PDV</h1>
          <p className="text-xs text-muted-foreground">
            Caixa aberto às {formatDate(session.openedAt)} · {formatCurrency(session.openingAmount)} inicial
          </p>
        </div>
        <div className="flex items-center gap-2 shrink-0">
          <Button
            variant="outline"
            size="sm"
            className="text-xs gap-1.5"
            onClick={() => setWithdrawalOpen(true)}
          >
            <ArrowDownCircle size={13} className="text-destructive" />
            Sangria
          </Button>
          <Button
            variant="outline"
            size="sm"
            className="text-xs gap-1.5"
            onClick={() => setDepositOpen(true)}
          >
            <ArrowUpCircle size={13} className="text-green-600" />
            Suprimento
          </Button>
          <Button
            variant="outline"
            size="sm"
            className="text-xs gap-1.5 border-destructive/40 text-destructive hover:bg-destructive/5"
            onClick={() => setCloseOpen(true)}
          >
            <LockKeyhole size={13} />
            Fechar caixa
          </Button>
        </div>
      </div>

      {/* Main content */}
      <div className="flex flex-1 overflow-hidden">
        {/* Left — Catalog */}
        <div className="flex-1 flex flex-col border-r overflow-hidden">
          {/* Search + tabs */}
          <div className="bg-white border-b px-4 py-3 space-y-3">
            <div className="relative">
              <Search size={14} className="absolute left-3 top-1/2 -translate-y-1/2 text-muted-foreground" />
              <Input
                value={search}
                onChange={(e) => setSearch(e.target.value)}
                placeholder="Buscar produto ou SKU..."
                className="pl-9 h-9 text-sm"
              />
            </div>

            {categories.length > 0 && (
              <Tabs value={activeCategory} onValueChange={(v) => { setActiveCategory(v); setCatalogPage(1); }}>
                <TabsList className="h-8 bg-muted/50 overflow-x-auto flex-nowrap w-full justify-start">
                  <TabsTrigger value="all" className="text-xs h-7 shrink-0">Todos</TabsTrigger>
                  {categories.map((c) => (
                    <TabsTrigger key={c.id} value={c.id} className="text-xs h-7 shrink-0">
                      {c.name}
                    </TabsTrigger>
                  ))}
                </TabsList>
              </Tabs>
            )}
          </div>

          {/* Product grid */}
          <div className="flex-1 overflow-y-auto p-4">
            {loadingCatalog ? (
              <div className="grid grid-cols-2 sm:grid-cols-3 lg:grid-cols-4 gap-3">
                {[...Array(8)].map((_, i) => (
                  <Skeleton key={i} className="h-24 w-full rounded-[10px]" />
                ))}
              </div>
            ) : products.length === 0 ? (
              <div className="flex flex-col items-center justify-center h-48 gap-2">
                <Package size={36} className="text-muted-foreground/40" />
                <p className="text-muted-foreground text-sm">
                  {debouncedSearch ? 'Nenhum produto encontrado.' : 'Nenhum produto cadastrado.'}
                </p>
              </div>
            ) : (
              <>
                <div className="grid grid-cols-2 sm:grid-cols-3 lg:grid-cols-4 gap-3">
                  {products.map((p) => (
                    <PdvProductCard
                      key={p.id}
                      product={p}
                      onSelect={handleProductSelect}
                    />
                  ))}
                </div>

                {totalCatalogPages > 1 && (
                  <div className="flex items-center justify-center gap-2 mt-4">
                    <Button
                      variant="outline"
                      size="icon"
                      className="h-8 w-8"
                      disabled={catalogPage <= 1}
                      onClick={() => setCatalogPage((p) => p - 1)}
                    >
                      <ChevronLeft size={14} />
                    </Button>
                    <span className="text-xs text-muted-foreground">
                      {catalogPage} / {totalCatalogPages}
                    </span>
                    <Button
                      variant="outline"
                      size="icon"
                      className="h-8 w-8"
                      disabled={catalogPage >= totalCatalogPages}
                      onClick={() => setCatalogPage((p) => p + 1)}
                    >
                      <ChevronRight size={14} />
                    </Button>
                  </div>
                )}
              </>
            )}
          </div>
        </div>

        {/* Right — Cart */}
        <div className="w-80 xl:w-96 flex flex-col bg-white shrink-0">
          {/* Cart header */}
          <div className="px-4 py-3 border-b flex items-center justify-between">
            <div className="flex items-center gap-2">
              <ShoppingCart size={16} className="text-primary" />
              <span className="font-semibold text-sm">Carrinho</span>
              {cart.length > 0 && (
                <Badge className="h-5 w-5 p-0 text-[10px] flex items-center justify-center bg-primary">
                  {cart.length}
                </Badge>
              )}
            </div>
            {cart.length > 0 && (
              <Button
                variant="ghost"
                size="sm"
                className="h-7 text-xs text-destructive hover:text-destructive px-2"
                onClick={() => { setCart([]); setDiscount('0'); }}
              >
                Limpar
              </Button>
            )}
          </div>

          {/* Cart items */}
          <div className="flex-1 overflow-y-auto px-4">
            {cart.length === 0 ? (
              <div className="flex flex-col items-center justify-center h-full gap-2 py-12">
                <ShoppingCart size={36} className="text-muted-foreground/30" />
                <p className="text-sm text-muted-foreground text-center">
                  Selecione produtos no catálogo para adicioná-los ao carrinho.
                </p>
              </div>
            ) : (
              <div className="py-2">
                {cart.map((item) => (
                  <CartItemRow
                    key={item.variantId}
                    item={item}
                    onQuantityChange={updateQuantity}
                    onRemove={removeFromCart}
                  />
                ))}
              </div>
            )}
          </div>

          {/* Totals + actions */}
          <div className="border-t px-4 py-4 space-y-3 shrink-0">
            {/* Discount */}
            <div className="flex items-center gap-2">
              <Label htmlFor="pdv-discount" className="text-sm shrink-0">Desconto (R$)</Label>
              <Input
                id="pdv-discount"
                value={discount}
                onChange={(e) => {
                  const v = e.target.value;
                  setDiscount(v);
                }}
                onBlur={() => {
                  const v = parsePtBR(discount);
                  if (v > subtotal) {
                    toast.error('Desconto não pode ser maior que o subtotal.');
                    setDiscount(formatPtBR(0));
                  } else {
                    setDiscount(formatPtBR(v));
                  }
                }}
                placeholder="0,00"
                className="h-8 text-sm"
                disabled={cart.length === 0}
              />
            </div>

            {/* Summary */}
            <div className="space-y-1 text-sm">
              <div className="flex justify-between text-muted-foreground">
                <span>Subtotal</span>
                <span>{formatCurrency(subtotal)}</span>
              </div>
              {clampedDiscount > 0 && (
                <div className="flex justify-between text-orange-600">
                  <span>Desconto</span>
                  <span>− {formatCurrency(clampedDiscount)}</span>
                </div>
              )}
              <div className="flex justify-between font-bold text-base border-t pt-2 mt-1">
                <span>Total</span>
                <span className="text-primary">{formatCurrency(total)}</span>
              </div>
            </div>

            {hasOutOfStockInCart && (
              <div className="flex items-center gap-2 text-xs text-destructive bg-red-50 border border-red-200 rounded-lg px-3 py-2">
                <AlertTriangle size={13} className="shrink-0" />
                Item sem estoque no carrinho. Remova antes de finalizar.
              </div>
            )}

            <Button
              onClick={() => setCheckoutOpen(true)}
              disabled={cart.length === 0 || hasOutOfStockInCart}
              className="w-full bg-accent text-accent-foreground hover:bg-accent/90 font-semibold"
            >
              Finalizar venda
            </Button>
          </div>
        </div>
      </div>

      {/* Bottom — Sales history */}
      <div className="bg-white border-t shrink-0">
        <div className="px-4 py-3 border-b">
          <h2 className="font-semibold text-sm">Vendas da sessão</h2>
        </div>
        <div className="px-4 py-3 max-h-52 overflow-y-auto">
          <SalesHistory
            sessionId={session.id}
            onCancelRequest={(sale) => setCancelTarget(sale)}
          />
        </div>
      </div>

      {/* Modals */}
      <VariantPickerModal
        open={!!variantPickerProduct}
        onClose={() => setVariantPickerProduct(null)}
        product={variantPickerProduct}
        onAdd={addToCart}
      />

      <CheckoutModal
        open={checkoutOpen}
        onClose={() => setCheckoutOpen(false)}
        cart={cart}
        discount={clampedDiscount}
        sessionId={session.id}
        onSuccess={handleCheckoutSuccess}
      />

      {session && (
        <>
          <CashMovementModal
            open={withdrawalOpen}
            onClose={() => setWithdrawalOpen(false)}
            type="Withdrawal"
            sessionId={session.id}
          />
          <CashMovementModal
            open={depositOpen}
            onClose={() => setDepositOpen(false)}
            type="Deposit"
            sessionId={session.id}
          />
          <CloseCashModal
            open={closeOpen}
            onClose={() => setCloseOpen(false)}
            session={session}
            onClosed={handleCashClosed}
          />
        </>
      )}

      <CancelSaleDialog
        open={!!cancelTarget}
        onClose={() => setCancelTarget(null)}
        saleId={cancelTarget?.id ?? null}
        saleNumber={cancelTarget?.number ?? ''}
        onCancelled={() => {
          qc.invalidateQueries({ queryKey: ['pdv-sales'] });
          qc.invalidateQueries({ queryKey: ['pdv-products'] });
          setCancelTarget(null);
        }}
      />
    </div>
  );
}
