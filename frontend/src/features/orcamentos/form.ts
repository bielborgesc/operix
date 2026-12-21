import { parsePtBR } from '@/lib/utils';
import type { DiscountType, PaymentType, Quote, QuoteItemType } from '@/types';

export interface ItemForm {
  type: QuoteItemType;
  description: string;
  quantity: string;
  unitPrice: string;
}

export interface QuoteForm {
  clientId: string;
  clientName: string;
  description: string;
  clientNotes: string;
  internalNotes: string;
  discount: string;
  discountType: DiscountType;
  validUntil: string;
  paymentType: PaymentType;
  installmentCount: number | null;
  items: ItemForm[];
}

// Encode payment option as a single string value for the Select widget
// Format: "Cash" or "Installment-N" (e.g. "Installment-3")
export function encodePaymentOption(paymentType: PaymentType, installmentCount: number | null): string {
  if (paymentType === 'Cash') return 'Cash';
  return `Installment-${installmentCount ?? 2}`;
}

export function decodePaymentOption(value: string): { paymentType: PaymentType; installmentCount: number | null } {
  if (value === 'Cash') return { paymentType: 'Cash', installmentCount: null };
  const parts = value.split('-');
  return { paymentType: 'Installment', installmentCount: parseInt(parts[1], 10) };
}

export const emptyForm = (): QuoteForm => ({
  clientId: '', clientName: '', description: '', clientNotes: '', internalNotes: '',
  discount: '0', discountType: 'Percentage', validUntil: '',
  paymentType: 'Cash', installmentCount: null,
  items: [],
});

// Shows a stored number in pt-BR form fields ("10.5" → "10,5") without forcing two decimals.
export function toPtBRString(n: number): string {
  return n.toLocaleString('pt-BR', { maximumFractionDigits: 4 });
}

export function fromQuote(q: Quote): QuoteForm {
  return {
    clientId: q.clientId, clientName: q.clientName,
    description: q.description, clientNotes: q.clientNotes ?? '',
    internalNotes: q.internalNotes ?? '',
    discount: toPtBRString(q.discount), discountType: q.discountType,
    validUntil: q.validUntil ? q.validUntil.slice(0, 10) : '',
    paymentType: q.paymentType ?? 'Cash',
    installmentCount: q.installmentCount ?? null,
    items: q.items.map((i) => ({
      type: i.type, description: i.description,
      quantity: toPtBRString(i.quantity), unitPrice: toPtBRString(i.unitPrice),
    })),
  };
}

export function calcTotals(items: ItemForm[], discount: string, discountType: DiscountType) {
  const subtotal = items.reduce((acc, i) => {
    const qty = parsePtBR(i.quantity);
    const price = parsePtBR(i.unitPrice);
    return acc + qty * price;
  }, 0);
  const disc = parsePtBR(discount);
  const discValue = discountType === 'Percentage' ? subtotal * (disc / 100) : disc;
  return { subtotal, total: Math.max(0, subtotal - discValue) };
}

/** Same limits the API enforces (422), checked while typing so the preview never shows an impossible total. */
export function getDiscountProblem(discount: string, discountType: DiscountType, subtotal: number): string | null {
  const value = parsePtBR(discount);
  if (value < 0) return 'O desconto não pode ser negativo.';
  if (discountType === 'Percentage' && value > 100) return 'O desconto percentual vai até 100%.';
  if (discountType === 'Fixed' && value > subtotal) return 'O desconto não pode passar do subtotal.';
  return null;
}
