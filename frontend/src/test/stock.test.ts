import { describe, it, expect } from 'vitest';
import { canDeleteVariant, hasLowStock, stockAfterAdjustment, totalStock } from '@/lib/stock';
import type { Product, ProductVariant } from '@/types';

const variant = (over: Partial<ProductVariant> = {}): ProductVariant => ({
  id: 'v-1', productId: 'p-1', sku: null, priceOverride: null, stockQuantity: 10, minStockAlert: 0, isActive: true, attributeValues: [], ...over,
});
const product = (variants: ProductVariant[]): Product => ({
  id: 'p-1', categoryId: null, categoryName: null, name: 'Camiseta', description: null, basePrice: 10, costPrice: null,
  isActive: true, createdAt: '2026-12-01T10:00:00', variants,
});

describe('estoque', () => {
  it('soma o estoque das variantes sem erro de ponto flutuante', () => {
    expect(totalStock(product([variant({ stockQuantity: 0.1 }), variant({ id: 'v-2', stockQuantity: 0.2 })]))).toBe(0.3);
  });

  it('avisa estoque baixo só quando há mínimo definido', () => {
    expect(hasLowStock(product([variant({ stockQuantity: 0 })]))).toBe(false);
    expect(hasLowStock(product([variant({ stockQuantity: 2, minStockAlert: 2 })]))).toBe(true);
  });

  it('calcula o estoque depois do ajuste', () => {
    expect(stockAfterAdjustment(10, 'In', 2.5)).toBe(12.5);
    expect(stockAfterAdjustment(1, 'Out', 1.001)).toBe(-0.001);
  });

  it('não deixa excluir a última variante', () => {
    expect(canDeleteVariant(product([variant()]))).toBe(false);
    expect(canDeleteVariant(product([variant(), variant({ id: 'v-2' })]))).toBe(true);
  });
});
