import { describe, it, expect } from 'vitest';
import {
  addToCart, cartTotals, getDiscountProblem, lineSubtotal, newRequestId, parseQuantity,
  paymentBalance, paymentsToRequest, type CartItem,
} from '@/lib/pdv';

const item = (over: Partial<CartItem> = {}): CartItem => ({
  variantId: 'v-1', productName: 'Camiseta', variantDescription: null, quantity: 1, unitPrice: 10, available: 5, ...over,
});

describe('totais do carrinho', () => {
  it('arredonda cada linha ao centavo como a API', () => {
    expect(lineSubtotal(0.333, 10)).toBe(3.33);
    expect(lineSubtotal(0.125, 1)).toBe(0.13);
    expect(lineSubtotal(3, 0.1)).toBe(0.3);
  });

  it('soma em centavos e aplica o desconto', () => {
    const totals = cartTotals([item({ quantity: 3, unitPrice: 0.1 }), item({ variantId: 'v-2', unitPrice: 19.9 })], 0.2);
    expect(totals).toEqual({ gross: 20.2, discount: 0.2, total: 20 });
  });

  it('não deixa o desconto passar do subtotal', () => {
    expect(getDiscountProblem(30, 20)).toBe('O desconto não pode passar do subtotal.');
    expect(getDiscountProblem(-1, 20)).toBe('O desconto não pode ser negativo.');
    expect(getDiscountProblem(20, 20)).toBeNull();
  });
});

describe('pagamentos', () => {
  it('exige que a soma bata ao centavo, sem tolerância', () => {
    expect(paymentBalance([{ method: 'Cash', amount: '19,99' }], 20)).toEqual({ paid: 19.99, remaining: 0.01, isExact: false });
    expect(paymentBalance([{ method: 'Cash', amount: '10' }, { method: 'Pix', amount: '10,00' }], 20).isExact).toBe(true);
    expect(paymentBalance([{ method: 'Cash', amount: '25' }], 20).remaining).toBe(-5);
  });

  it('não envia linhas vazias', () => {
    expect(paymentsToRequest([{ method: 'Cash', amount: '20' }, { method: 'Pix', amount: '' }])).toEqual([{ method: 'Cash', amount: 20 }]);
  });
});

describe('carrinho', () => {
  it('junta a mesma variante e respeita o estoque', () => {
    const cart = addToCart([], item({ quantity: 2 }));
    expect(cart).toHaveLength(1);
    const more = addToCart(cart!, item({ quantity: 3 }));
    expect(more![0].quantity).toBe(5);
    expect(addToCart(more!, item({ quantity: 1 }))).toBeNull();
  });

  it('lê quantidade com até três casas', () => {
    expect(parseQuantity('1,2345')).toBe(1.235);
  });
});

describe('requestId', () => {
  it('gera um GUID novo a cada venda', () => {
    const first = newRequestId();
    expect(first).toMatch(/^[0-9a-f]{8}-[0-9a-f]{4}-4[0-9a-f]{3}-[89ab][0-9a-f]{3}-[0-9a-f]{12}$/);
    expect(newRequestId()).not.toBe(first);
  });
});
