import { test, expect, type Page, type Route } from '@playwright/test';
import { skipChangelog } from './helpers';

// Must match the API URL the app is built with (VITE_API_URL, default in src/lib/axios.ts).
const BASE = process.env.VITE_API_URL ?? 'http://localhost:5239';

async function mockAuthAndCompany(page: Page) {
  await skipChangelog(page);
  await page.route(`${BASE}/api/auth/login`, async (route: Route) => {
    await route.fulfill({
      status: 200,
      contentType: 'application/json',
      body: JSON.stringify({
        success: true,
        data: { userId: 'u1', userName: 'João Silva', userEmail: 'joao@test.com', accessToken: 'token-abc' },
      }),
    });
  });

  await page.route(`${BASE}/api/companies`, async (route: Route) => {
    await route.fulfill({
      status: 200,
      contentType: 'application/json',
      body: JSON.stringify({
        success: true,
        data: [{ company: { id: 'co1', name: 'Assistência do João', segment: 'Assistência técnica', phone: '11999', createdAt: '2026-01-01T00:00:00Z' }, role: 'Owner' }],
      }),
    });
  });

  await page.route(`${BASE}/api/dashboard*`, async (route: Route) => {
    await route.fulfill({
      status: 200,
      contentType: 'application/json',
      body: JSON.stringify({
        success: true,
        data: {
          openOrders: 5,
          completedToday: 2,
          receivableThisMonth: 3500,
          payableThisMonth: 1200,
          recentOrders: [],
          cashFlow: [],
          totalIncomeThisMonth: 5000,
          totalExpensesThisMonth: 1200,
          balanceThisMonth: 3800,
        },
      }),
    });
  });
}

async function login(page: Page) {
  await page.goto('/login');
  await page.getByPlaceholder('seu@email.com').fill('joao@test.com');
  await page.getByPlaceholder('••••••••').fill('senha123');
  await page.getByRole('button', { name: 'Entrar' }).click();
  await page.waitForURL('**/dashboard');
}

test.describe('Dashboard', () => {
  test('redireciona para login quando não autenticado', async ({ page }) => {
    await page.goto('/dashboard');
    await expect(page).toHaveURL(/.*login/);
  });

  test('exibe dashboard após login', async ({ page }) => {
    await mockAuthAndCompany(page);
    await login(page);
    await expect(page.getByText('Dashboard')).toBeVisible();
  });

  test('exibe KPIs do dashboard', async ({ page }) => {
    await mockAuthAndCompany(page);
    await login(page);
    await expect(page.getByText('OS Abertas')).toBeVisible();
    await expect(page.getByText('Recebido no mês')).toBeVisible();
    await expect(page.getByText('Pago no mês')).toBeVisible();
  });

  test('exibe o nome da empresa na topbar', async ({ page }) => {
    await mockAuthAndCompany(page);
    await login(page);
    await expect(page.getByText('Assistência do João')).toBeVisible();
  });
});

test.describe('Navegação lateral', () => {
  test('sidebar exibe todos os itens de menu para Owner', async ({ page }) => {
    await mockAuthAndCompany(page);
    await login(page);
    await expect(page.getByRole('link', { name: 'Ordens de Serviço' })).toBeVisible();
    await expect(page.getByRole('link', { name: 'Orçamentos' })).toBeVisible();
    await expect(page.getByRole('link', { name: 'Financeiro' })).toBeVisible();
    await expect(page.getByRole('link', { name: 'Clientes' })).toBeVisible();
    await expect(page.getByRole('link', { name: 'Configurações' })).toBeVisible();
  });

  test('navega para Ordens de Serviço', async ({ page }) => {
    await mockAuthAndCompany(page);
    await page.route(`${BASE}/api/service-orders*`, async (route: Route) => {
      await route.fulfill({ status: 200, contentType: 'application/json', body: JSON.stringify({ success: true, data: { items: [], totalCount: 0, page: 1, pageSize: 20, totalPages: 0 } }) });
    });
    await login(page);
    await page.getByRole('link', { name: 'Ordens de Serviço' }).click();
    await expect(page).toHaveURL(/.*ordens/);
    await expect(page.getByText('Gerencie todos os chamados do seu negócio')).toBeVisible();
  });
});
