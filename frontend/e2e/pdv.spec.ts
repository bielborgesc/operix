import { test, expect, type Page, type Route } from '@playwright/test';
import { mockSession } from './helpers';

// Must match the API URL the app is built with (VITE_API_URL, default in src/lib/axios.ts).
const BASE = process.env.VITE_API_URL ?? 'http://localhost:5239';

const json = (route: Route, data: unknown, status = 200) =>
  route.fulfill({ status, contentType: 'application/json', body: JSON.stringify({ success: true, data }) });

const paged = (items: unknown[]) => ({ items, totalCount: items.length, page: 1, pageSize: 24, totalPages: 1 });

const product = {
  id: 'p1', categoryId: null, categoryName: null, name: 'Camiseta', description: null, basePrice: 49.9, costPrice: null,
  isActive: true, createdAt: '2026-12-01T10:00:00',
  variants: [{ id: 'v1', productId: 'p1', sku: null, priceOverride: null, stockQuantity: 10, minStockAlert: 0, isActive: true, attributeValues: [] }],
};

/** In-memory PDV backend: one register, sales kept by requestId like the real API. */
async function mockPdvApi(page: Page) {
  let session: Record<string, unknown> | null = null;
  const sales = new Map<string, Record<string, unknown>>();
  const saleRequests: string[] = [];

  await mockSession(page);
  await page.route(`${BASE}/api/dashboard*`, (route) => json(route, { openOrders: 0, completedThisMonth: 0, recentOrders: [], cashFlow: [] }));
  await page.route(`${BASE}/api/auth/login`, (route) =>
    json(route, { userId: 'u1', userName: 'Ana', userEmail: 'ana@example.com', accessToken: 'tok' }));
  await page.route(`${BASE}/api/companies`, (route) =>
    json(route, [{ company: { id: 'co1', name: 'Loja', segment: 'Varejo', phone: '11999990000', createdAt: '2026-01-01T00:00:00', businessType: 'Both' }, role: 'Owner' }]));
  await page.route(`${BASE}/api/product-categories`, (route) => json(route, []));
  await page.route(`${BASE}/api/products*`, (route) => json(route, paged([product])));
  await page.route(`${BASE}/api/cash-register/current`, (route) => json(route, session));
  await page.route(`${BASE}/api/cash-register/open`, (route) => {
    const body = route.request().postDataJSON() as { openingAmount: number };
    session = { id: 's1', openedByUserId: 'u1', status: 'Open', openingAmount: body.openingAmount, closingAmount: null, openedAt: '2026-12-21T12:00:00', closedAt: null, totalSales: 0, saleCount: 0 };
    return json(route, session, 201);
  });
  await page.route(`${BASE}/api/sales*`, async (route) => {
    const request = route.request();
    if (request.method() === 'GET') return json(route, paged([...sales.values()]));
    const body = request.postDataJSON() as { requestId: string; discountAmount: number; payments: { method: string; amount: number }[] };
    saleRequests.push(body.requestId);
    // Slow enough that a double click lands while the first request is still running.
    await new Promise((resolve) => setTimeout(resolve, 300));
    const existing = sales.get(body.requestId);
    if (existing) return json(route, existing, 200);
    const sale = {
      id: `sale-${sales.size + 1}`, number: `VD-000${sales.size + 1}`, clientId: null, clientName: null, cashRegisterSessionId: 's1',
      soldByUserId: 'u1', grossAmount: 99.8, discountAmount: body.discountAmount, totalAmount: 99.8 - body.discountAmount,
      status: 'Completed', closedAt: '2026-12-21T12:05:00', createdAt: '2026-12-21T12:05:00', items: [],
      payments: body.payments.map((p, i) => ({ id: `pay-${i}`, ...p })),
    };
    sales.set(body.requestId, sale);
    return json(route, sale, 201);
  });
  await page.route(`${BASE}/api/cash-register/s1/report`, (route) => json(route, {
    totalSales: 89.8, saleCount: sales.size, totalByCash: 89.8, totalByCard: 0, totalByPix: 0, totalWithdrawals: 0, totalDeposits: 0,
    expectedCashBalance: 189.8, declaredClosingAmount: null, difference: null,
  }));
  await page.route(`${BASE}/api/cash-register/close`, (route) => {
    const closed = { ...session, status: 'Closed' };
    session = null;
    return json(route, closed);
  });

  return { saleRequests };
}

test('venda completa no PDV: abre o caixa, vende com duplo clique e fecha o caixa', async ({ page }) => {
  const api = await mockPdvApi(page);

  await page.goto('/login');
  await page.getByPlaceholder('seu@email.com').fill('ana@example.com');
  await page.getByPlaceholder('••••••••').fill('senha-de-teste-1');
  await page.getByRole('button', { name: 'Entrar' }).click();
  await page.waitForURL('**/dashboard');
  await page.goto('/pdv');

  await page.getByLabel('Valor inicial em dinheiro').fill('100');
  await page.getByRole('button', { name: 'Abrir caixa' }).click();

  const card = page.getByRole('button', { name: /^Camiseta R\$/ });
  await card.click();
  await card.click();
  await page.getByLabel('Desconto (R$)').fill('10');
  await expect(page.getByRole('region', { name: 'Carrinho' }).getByText('R$ 89,80')).toBeVisible();

  await page.getByRole('button', { name: 'Finalizar venda' }).click();
  const checkout = page.getByRole('dialog');
  await expect(checkout.getByText('Pago: R$ 89,80')).toBeVisible();
  await checkout.getByRole('button', { name: 'Confirmar venda' }).dblclick();

  await expect(checkout).toBeHidden();
  await expect(page.getByRole('cell', { name: 'VD-0001', exact: true })).toBeVisible();
  expect(api.saleRequests).toHaveLength(1);
  expect(api.saleRequests[0]).toMatch(/^[0-9a-f-]{36}$/);

  await page.getByRole('button', { name: /Fechar caixa/ }).click();
  const closing = page.getByRole('dialog');
  await expect(closing.getByText('Vendas (1)')).toBeVisible();
  await closing.getByLabel('Dinheiro contado na gaveta').fill('189,80');
  await closing.getByRole('button', { name: 'Fechar caixa' }).click();

  await expect(page.getByRole('button', { name: 'Abrir caixa' })).toBeVisible();
});
