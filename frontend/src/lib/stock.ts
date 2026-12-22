import { roundTo } from '@/lib/utils';
import { QUANTITY_DECIMALS } from '@/lib/pdv';
import type { Product, ProductVariant, StockMovementType } from '@/types';

export function isLowStock(variant: ProductVariant): boolean {
  return variant.minStockAlert > 0 && variant.stockQuantity <= variant.minStockAlert;
}

export function hasLowStock(product: Product): boolean {
  return product.variants.some(isLowStock);
}

export function totalStock(product: Product): number {
  return roundTo(product.variants.reduce((sum, v) => sum + v.stockQuantity, 0), QUANTITY_DECIMALS);
}

/** Stock after an adjustment; negative means the adjustment takes out more than exists. */
export function stockAfterAdjustment(current: number, type: StockMovementType, quantity: number): number {
  return roundTo(type === 'In' ? current + quantity : current - quantity, QUANTITY_DECIMALS);
}

/** The API refuses to delete the only variant of a product (422). */
export function canDeleteVariant(product: Product): boolean {
  return product.variants.length > 1;
}
