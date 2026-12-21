import { useEffect, useState } from 'react';
import { Plus, X, CheckCircle2 } from 'lucide-react';
import { useMutation } from '@tanstack/react-query';
import { toast } from 'sonner';
import MoneyInput from '@/components/MoneyInput';
import ClientCombobox, { type SelectedClient } from '@/components/ClientCombobox';
import { Button } from '@/components/ui/button';
import { Label } from '@/components/ui/label';
import { Dialog, DialogContent, DialogDescription, DialogHeader, DialogTitle } from '@/components/ui/dialog';
import { Select, SelectContent, SelectItem, SelectTrigger, SelectValue } from '@/components/ui/select';
import api from '@/lib/axios';
import { getApiErrorMessage, getApiErrorStatus } from '@/lib/api-error';
import { cn, formatCurrency, formatPtBR } from '@/lib/utils';
import { PAYMENT_LABELS, paymentBalance, paymentsToRequest, type CartItem, type PaymentLine } from '@/lib/pdv';
import { usePermissions } from '@/hooks/usePermissions';
import { useSingleSubmit } from '@/hooks/useSingleSubmit';
import type { PaymentMethod, Sale } from '@/types';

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

export default function CheckoutDialog({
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
                      className="h-10 w-10 shrink-0 text-destructive"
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
