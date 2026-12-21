import { useEffect, useRef, useState } from 'react';
import { Plus, X } from 'lucide-react';
import { toast } from 'sonner';
import { Button } from '@/components/ui/button';
import { Input } from '@/components/ui/input';
import { Label } from '@/components/ui/label';
import { Textarea } from '@/components/ui/textarea';
import { Select, SelectContent, SelectItem, SelectTrigger, SelectValue } from '@/components/ui/select';
import { Dialog, DialogContent, DialogHeader, DialogTitle } from '@/components/ui/dialog';
import IconButton from '@/components/IconButton';
import MoneyInput from '@/components/MoneyInput';
import ClientCombobox, { type SelectedClient } from '@/components/ClientCombobox';
import { cn, formatCurrency, limitCents, parseMoneyPtBR, parsePtBR, roundTo } from '@/lib/utils';
import { dateInputFromToday, isBeforeToday } from '@/lib/date';
import type { CompanySettings, DiscountType, Quote, QuoteItemType } from '@/types';
import { calcTotals, decodePaymentOption, emptyForm, encodePaymentOption, fromQuote, getDiscountProblem, type ItemForm, type QuoteForm } from '../form';

interface QuoteFormDialogProps {
  open: boolean;
  onClose: () => void;
  editQuote: Quote | null;
  duplicateFrom: Quote | null;
  /** Company defaults from Configurações; undefined while loading or when unavailable. */
  settings: CompanySettings | undefined;
  onSubmit: (body: object) => void;
  isPending: boolean;
}

const FALLBACK_VALIDITY_DAYS = 30;

export default function QuoteFormDialog({ open, onClose, editQuote, duplicateFrom, settings, onSubmit, isPending }: QuoteFormDialogProps) {
  const [form, setForm] = useState<QuoteForm>(emptyForm());

  // Read through a ref so settings arriving late never wipe what the user is typing.
  const settingsRef = useRef(settings);
  settingsRef.current = settings;

  useEffect(() => {
    if (!open) return;
    const defaults = settingsRef.current;
    const validUntil = dateInputFromToday(defaults?.quoteDefaultValidityDays ?? FALLBACK_VALIDITY_DAYS);
    if (editQuote) {
      setForm(fromQuote(editQuote));
    } else if (duplicateFrom) {
      setForm({ ...fromQuote(duplicateFrom), validUntil });
    } else {
      setForm({ ...emptyForm(), validUntil, clientNotes: defaults?.quoteDefaultClientNotes ?? '' });
    }
  }, [open, editQuote, duplicateFrom]);

  const selectedClient: SelectedClient | null = form.clientId ? { id: form.clientId, name: form.clientName } : null;
  const selectClient = (client: SelectedClient | null) =>
    setForm((f) => ({ ...f, clientId: client?.id ?? '', clientName: client?.name ?? '' }));

  const addItem = (type: QuoteItemType) =>
    setForm((f) => ({ ...f, items: [...f.items, { type, description: '', quantity: '1', unitPrice: '' }] }));

  const removeItem = (i: number) =>
    setForm((f) => ({ ...f, items: f.items.filter((_, idx) => idx !== i) }));

  const setItem = (i: number, field: keyof ItemForm, val: string) =>
    setForm((f) => ({ ...f, items: f.items.map((item, idx) => idx === i ? { ...item, [field]: val } : item) }));

  const { subtotal, total } = calcTotals(form.items, form.discount, form.discountType);
  const discountProblem = getDiscountProblem(form.discount, form.discountType, subtotal);

  const handleSubmit = () => {
    if (!form.clientId) { toast.error('Selecione um cliente'); return; }
    if (!form.description.trim()) { toast.error('Informe a descrição'); return; }
    if (form.items.length === 0) { toast.error('Adicione pelo menos um item'); return; }
    if (discountProblem) { toast.error(discountProblem); return; }
    if (isBeforeToday(form.validUntil)) { toast.error('A validade não pode estar no passado'); return; }

    onSubmit({
      clientId: form.clientId,
      description: form.description,
      clientNotes: form.clientNotes || null,
      internalNotes: form.internalNotes || null,
      discount: parseMoneyPtBR(form.discount),
      discountType: form.discountType,
      validUntil: form.validUntil || null,
      paymentType: form.paymentType,
      // The select shows 2x when an old quote has no count; send what the user sees (the API requires it).
      installmentCount: form.paymentType === 'Installment' ? (form.installmentCount ?? 2) : null,
      items: form.items
        .filter((i) => i.description)
        .map((i) => ({
          type: i.type,
          description: i.description,
          quantity: roundTo(parsePtBR(i.quantity), 4) || 1,
          unitPrice: parseMoneyPtBR(i.unitPrice),
        })),
    });
  };

  return (
    <Dialog open={open} onOpenChange={(v) => { if (!v) onClose(); }}>
      <DialogContent className="sm:max-w-2xl max-h-[90vh] overflow-y-auto">
        <DialogHeader>
          <DialogTitle>{editQuote ? 'Editar orçamento' : duplicateFrom ? 'Duplicar orçamento' : 'Novo orçamento'}</DialogTitle>
        </DialogHeader>

        <div className="space-y-4">
          {/* Client */}
          {!editQuote && (
            <div>
              <Label htmlFor="quote-client">Cliente *</Label>
              <ClientCombobox inputId="quote-client" selected={selectedClient} onSelect={selectClient} allowQuickCreate />
            </div>
          )}

          <div>
            <Label htmlFor="quote-description">Descrição *</Label>
            <Input id="quote-description" placeholder="Ex: Orçamento de manutenção preventiva" value={form.description}
              onChange={(e) => setForm((f) => ({ ...f, description: e.target.value }))} className="mt-1" />
          </div>

          {/* Payment condition — placed prominently before items so users see it upfront */}
          <div className="grid grid-cols-1 sm:grid-cols-2 gap-3">
            <div>
              <Label htmlFor="quote-payment">Condição de pagamento</Label>
              <Select
                value={encodePaymentOption(form.paymentType, form.installmentCount)}
                onValueChange={(v) => {
                  const { paymentType, installmentCount } = decodePaymentOption(v);
                  setForm((f) => ({ ...f, paymentType, installmentCount }));
                }}
              >
                <SelectTrigger id="quote-payment" className="mt-1"><SelectValue /></SelectTrigger>
                <SelectContent>
                  <SelectItem value="Cash">À vista</SelectItem>
                  <SelectItem value="Installment-2">2x</SelectItem>
                  <SelectItem value="Installment-3">3x</SelectItem>
                  <SelectItem value="Installment-4">4x</SelectItem>
                  <SelectItem value="Installment-5">5x</SelectItem>
                  <SelectItem value="Installment-6">6x</SelectItem>
                  <SelectItem value="Installment-10">10x</SelectItem>
                  <SelectItem value="Installment-12">12x</SelectItem>
                </SelectContent>
              </Select>
            </div>
            <div>
              <Label htmlFor="quote-valid-until">Válido até</Label>
              <Input id="quote-valid-until" type="date" value={form.validUntil} min={dateInputFromToday(0)}
                onChange={(e) => setForm((f) => ({ ...f, validUntil: e.target.value }))} className="mt-1" />
            </div>
          </div>

          {form.paymentType === 'Installment' && form.installmentCount !== null && (
            <div className="rounded-md border border-primary/20 bg-primary/5 px-3 py-2 text-sm text-foreground">
              Parcelas geradas automaticamente ao concluir OS ({form.installmentCount}x de{' '}
              <span className="font-semibold">{formatCurrency(total / form.installmentCount)}</span>)
            </div>
          )}

          {/* Items */}
          <div className="border rounded-lg p-4 space-y-3">
            <div className="flex items-center justify-between">
              <h3 className="text-sm font-semibold">Itens do orçamento</h3>
              <div className="flex gap-2">
                <Button type="button" variant="outline" size="sm" onClick={() => addItem('Service')}>
                  <Plus size={13} className="mr-1" aria-hidden /> Serviço
                </Button>
                <Button type="button" variant="outline" size="sm" onClick={() => addItem('Part')}>
                  <Plus size={13} className="mr-1" aria-hidden /> Peça
                </Button>
              </div>
            </div>

            {form.items.length === 0 && (
              <p className="text-sm text-muted-foreground text-center py-4">Nenhum item ainda. Adicione serviços ou peças.</p>
            )}

            {form.items.map((item, i) => (
              <div key={i} className="flex gap-2 items-start">
                <div className="flex-1 grid grid-cols-1 sm:grid-cols-5 gap-2">
                  <div className="sm:col-span-2">
                    <Label htmlFor={`quote-item-${i}-description`} className="text-xs">{item.type === 'Service' ? 'Serviço' : 'Peça'}</Label>
                    <Input id={`quote-item-${i}-description`} placeholder="Descrição" value={item.description}
                      onChange={(e) => setItem(i, 'description', e.target.value)} className="mt-1 h-8 text-sm" />
                  </div>
                  <div>
                    <Label htmlFor={`quote-item-${i}-quantity`} className="text-xs">Qtd</Label>
                    <Input id={`quote-item-${i}-quantity`} inputMode="decimal" placeholder="1" value={item.quantity}
                      onChange={(e) => setItem(i, 'quantity', e.target.value)} className="mt-1 h-8 text-sm" />
                  </div>
                  <div>
                    <Label htmlFor={`quote-item-${i}-price`} className="text-xs">Preço unit.</Label>
                    <MoneyInput id={`quote-item-${i}-price`} value={item.unitPrice} aria-label={`Preço unitário do item ${i + 1}`}
                      onChange={(e) => setItem(i, 'unitPrice', e.target.value)} className="mt-1 h-8 text-sm" />
                  </div>
                  <div className="flex items-end pb-0.5">
                    <p className="text-sm font-medium text-right w-full">
                      {formatCurrency(parsePtBR(item.quantity) * parsePtBR(item.unitPrice))}
                    </p>
                  </div>
                </div>
                <div className="mt-5 shrink-0">
                  <IconButton icon={X} label={`Remover item ${i + 1}`} tone="destructive" onClick={() => removeItem(i)} />
                </div>
              </div>
            ))}

            {form.items.length > 0 && (
              <div className="border-t pt-3 space-y-2">
                <div className="flex gap-3 items-end">
                  <div className="flex-1">
                    <Label htmlFor="quote-discount" className="text-xs">Desconto</Label>
                    <Input id="quote-discount" inputMode="decimal" placeholder="0" value={form.discount}
                      aria-invalid={!!discountProblem} aria-describedby={discountProblem ? 'quote-discount-error' : undefined}
                      onChange={(e) => setForm((f) => ({ ...f, discount: limitCents(e.target.value) }))}
                      className={cn("mt-1 h-8 text-sm", discountProblem && "border-destructive focus-visible:ring-destructive")} />
                  </div>
                  <div className="w-36">
                    <Label htmlFor="quote-discount-type" className="text-xs">Tipo</Label>
                    <Select value={form.discountType} onValueChange={(v) => setForm((f) => ({ ...f, discountType: v as DiscountType }))}>
                      <SelectTrigger id="quote-discount-type" className="mt-1 h-8 text-sm"><SelectValue /></SelectTrigger>
                      <SelectContent>
                        <SelectItem value="Percentage">% Percentual</SelectItem>
                        <SelectItem value="Fixed">R$ Fixo</SelectItem>
                      </SelectContent>
                    </Select>
                  </div>
                </div>
                {discountProblem && (
                  <p id="quote-discount-error" role="alert" className="text-xs text-destructive">{discountProblem}</p>
                )}
                <div className="bg-muted/50 rounded px-3 py-2 text-sm space-y-1">
                  <div className="flex justify-between text-muted-foreground">
                    <span>Subtotal</span><span>{formatCurrency(subtotal)}</span>
                  </div>
                  {!discountProblem && parsePtBR(form.discount) > 0 && (
                    <div className="flex justify-between text-destructive">
                      <span>Desconto</span>
                      <span>-{formatCurrency(subtotal - total)}</span>
                    </div>
                  )}
                  <div className="flex justify-between font-bold border-t pt-1">
                    <span>Total</span><span>{discountProblem ? '—' : formatCurrency(total)}</span>
                  </div>
                </div>
              </div>
            )}
          </div>

          <div>
            <Label htmlFor="quote-client-notes">Observações ao cliente</Label>
            <Textarea id="quote-client-notes" placeholder="Texto que aparecerá no PDF do orçamento..." value={form.clientNotes}
              onChange={(e) => setForm((f) => ({ ...f, clientNotes: e.target.value }))} className="mt-1" rows={3} />
          </div>

          <div>
            <Label htmlFor="quote-internal-notes">Notas internas</Label>
            <Textarea id="quote-internal-notes" placeholder="Visível apenas pela equipe..." value={form.internalNotes}
              onChange={(e) => setForm((f) => ({ ...f, internalNotes: e.target.value }))} className="mt-1" rows={2} />
          </div>

          <Button className="w-full" onClick={handleSubmit} disabled={isPending || !!discountProblem}>
            {isPending ? 'Salvando...' : editQuote ? 'Salvar alterações' : duplicateFrom ? 'Criar cópia' : 'Criar orçamento'}
          </Button>
        </div>
      </DialogContent>
    </Dialog>
  );
}
