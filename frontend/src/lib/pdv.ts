import { parsePtBR, roundTo } from '@/lib/utils';
import type { PaymentMethod, Product, ProductVariant } from '@/types';

/** One line of the cart. Prices come from the catalog; the API recomputes them on the sale. */
export interface CartItem {
  variantId: string;
  productName: string;
  variantDescription: string | null;
  quantity: number;
  unitPrice: number;
  /** Stock when the item was added, to stop the cart from asking for more than exists. */
  available: number;
}

export interface PaymentLine {
  method: PaymentMethod;
  /** Text as typed (pt-BR). */
  amount: string;
}

export const PAYMENT_LABELS: Record<PaymentMethod, string> = {
  Cash: 'Dinheiro',
  CreditCard: 'Cartão de crédito',
  DebitCard: 'Cartão de débito',
  Pix: 'Pix',
};

/** The API accepts quantities with up to three decimal places. */
export const QUANTITY_DECIMALS = 3;

export function parseQuantity(text: string): number {
  return roundTo(parsePtBR(text), QUANTITY_DECIMALS);
}

// Money is added up in whole cents so the cart total is exactly the one the API computes.
function toCents(value: number): number {
  return Math.round(value * 100);
}

/** Quantity × price rounded to the cent, half away from zero (same as the API). */
export function lineSubtotal(quantity: number, unitPrice: number): number {
  const milliUnits = Math.round(quantity * 1000);
  return Math.round((milliUnits * toCents(unitPrice)) / 1000) / 100;
}

export interface CartTotals {
  gross: number;
  discount: number;
  total: number;
}

export function cartTotals(items: CartItem[], discount: number): CartTotals {
  const grossCents = items.reduce((sum, item) => sum + toCents(lineSubtotal(item.quantity, item.unitPrice)), 0);
  const discountCents = Math.min(Math.max(toCents(discount), 0), grossCents);
  return { gross: grossCents / 100, discount: discountCents / 100, total: (grossCents - discountCents) / 100 };
}

/** What is wrong with the discount the user typed, or null. The API rejects a discount above the gross amount. */
export function getDiscountProblem(discount: number, gross: number): string | null {
  if (discount < 0) return 'O desconto não pode ser negativo.';
  if (toCents(discount) > toCents(gross)) return 'O desconto não pode passar do subtotal.';
  return null;
}

export interface PaymentBalance {
  paid: number;
  /** Positive when payments are short of the total, negative when they go over. Zero when they match. */
  remaining: number;
  isExact: boolean;
}

/** The API only completes a sale when the payments add up to the total, to the cent. */
export function paymentBalance(payments: PaymentLine[], total: number): PaymentBalance {
  const paidCents = payments.reduce((sum, p) => sum + toCents(parsePtBR(p.amount)), 0);
  const remainingCents = toCents(total) - paidCents;
  return { paid: paidCents / 100, remaining: remainingCents / 100, isExact: remainingCents === 0 };
}

/** Lines with an empty or zero amount are left out; the API refuses payments of zero. */
export function paymentsToRequest(payments: PaymentLine[]) {
  return payments
    .map((p) => ({ method: p.method, amount: roundTo(parsePtBR(p.amount), 2) }))
    .filter((p) => p.amount > 0);
}

/**
 * Identifies one checkout so that a double click or a retry after a network error
 * never creates two sales: the API returns the sale already made for a repeated id.
 */
export function newRequestId(): string {
  if (typeof crypto.randomUUID === 'function') return crypto.randomUUID();
  // randomUUID only exists in secure contexts (https or localhost).
  const bytes = crypto.getRandomValues(new Uint8Array(16));
  bytes[6] = (bytes[6] & 0x0f) | 0x40;
  bytes[8] = (bytes[8] & 0x3f) | 0x80;
  const hex = Array.from(bytes, (b) => b.toString(16).padStart(2, '0')).join('');
  return `${hex.slice(0, 8)}-${hex.slice(8, 12)}-${hex.slice(12, 16)}-${hex.slice(16, 20)}-${hex.slice(20)}`;
}

export function variantLabel(variant: ProductVariant): string {
  if (variant.attributeValues.length === 0) return 'Padrão';
  return variant.attributeValues.map((a) => a.value).join(' / ');
}

export function variantPrice(product: Product, variant: ProductVariant): number {
  return variant.priceOverride ?? product.basePrice;
}

export function sellableVariants(product: Product): ProductVariant[] {
  return product.variants.filter((v) => v.isActive && v.stockQuantity > 0);
}

/** Adds an item, or more of the same variant, without going over the stock. Returns null when there is not enough. */
export function addToCart(cart: CartItem[], item: CartItem): CartItem[] | null {
  const existing = cart.find((i) => i.variantId === item.variantId);
  const quantity = roundTo((existing?.quantity ?? 0) + item.quantity, QUANTITY_DECIMALS);
  if (quantity > item.available) return null;
  if (!existing) return [...cart, item];
  return cart.map((i) => (i.variantId === item.variantId ? { ...i, quantity, available: item.available } : i));
}

/** Quantity for display, e.g. "2" or "1,25" (up to three decimal places). */
export function formatQuantity(quantity: number): string {
  return quantity.toLocaleString('pt-BR', { maximumFractionDigits: QUANTITY_DECIMALS });
}
