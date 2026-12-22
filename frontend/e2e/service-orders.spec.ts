import { test, expect, type Page, type Route } from '@playwright/test';
import { mockSession } from './helpers';

// Must match the API URL the app is built with (VITE_API_URL, default in src/lib/axios.ts).
const BASE = process.env.VITE_API_URL ?? 'http://localhost:5239';

const mockOS = {
  id: 'os-1',
  number: 'OS-001',
  clientName: 'Cliente Teste',
  clientId: 'cl-1',
  description: 'Troca de tela',
  status: 'Open',
  assignedToName: 'João',
  assignedToId: 'u1',
  createdAt: '2026-04-01T00:00:00Z',
  total: 350,
  items: [],
  parts: [],
  statusHistory: [],
};

async function setupMocks(page: Page) {
  await mockSession(page);
  // Login lands on the dashboard; without this mock its 401 would log the test user out.
  await page.route(`${BASE}/api/dashboard*`, async (route: Route) => {
    await route.fulfill({ status: 200, contentType: 'application/json', body: JSON.stringify({ success: true, data: { openOrders: 0, completedThisMonth: 0, recentOrders: [], cashFlow: [] } }) });
  });
  await page.route(`${BASE}/api/auth/login`, async (route: Route) => {
    await route.fulfill({ status: 200, contentType: 'application/json', body: JSON.stringify({ success: true, data: { userId: 'u1', userName: 'João', userEmail: 'joao@test.com', accessToken: 'tok' } }) });
  });
  await page.route(`${BASE}/api/companies`, async (route: Route) => {
    await route.fulfill({ status: 200, contentType: 'application/json', body: JSON.stringify({ success: true, data: [{ company: { id: 'co1', name: 'Assistência', segment: 'Assistência técnica', phone: '11999', createdAt: '2026-01-01T00:00:00Z' }, role: 'Owner' }] }) });
  });
  await page.route(`${BASE}/api/service-orders*`, async (route: Route) => {
    await route.fulfill({ status: 200, contentType: 'application/json', body: JSON.stringify({ success: true, data: { items: [mockOS], totalCount: 1, page: 1, pageSize: 20, totalPages: 1 } }) });
  });
  await page.route(`${BASE}/api/companies/co1/members*`, async (route: Route) => {
    await route.fulfill({ status: 200, contentType: 'application/json', body: JSON.stringify({ success: true, data: [{ id: 'm1', userId: 'u1', userName: 'João', userEmail: 'joao@test.com', role: 'Owner', status: 'Active' }] }) });
  });
  await page.route(`${BASE}/api/clients*`, async (route: Route) => {
    await route.fulfill({ status: 200, contentType: 'application/json', body: JSON.stringify({ success: true, data: { items: [], totalCount: 0, page: 1, pageSize: 20, totalPages: 0 } }) });
  });
}

async function goToOrdens(page: Page) {
  await page.goto('/login');
  await page.getByPlaceholder('seu@email.com').fill('joao@test.com');
  await page.getByPlaceholder('••••••••').fill('senha123');
  await page.getByRole('button', { name: 'Entrar' }).click();
  await page.waitForURL('**/dashboard');
  await page.goto('/ordens');
}

test.describe('Ordens de Serviço — listagem', () => {
  test('exibe a OS mockada na listagem', async ({ page }) => {
    await setupMocks(page);
    await goToOrdens(page);
    await expect(page.getByRole('cell', { name: 'OS-001', exact: true })).toBeVisible();
    await expect(page.getByRole('cell', { name: 'Cliente Teste', exact: true })).toBeVisible();
    await expect(page.getByRole('cell', { name: 'Aberta', exact: true })).toBeVisible();
  });

  test('exibe botão Nova OS', async ({ page }) => {
    await setupMocks(page);
    await goToOrdens(page);
    await expect(page.getByText('Nova OS')).toBeVisible();
  });

  test('campo de busca está presente', async ({ page }) => {
    await setupMocks(page);
    await goToOrdens(page);
    await expect(page.getByPlaceholder('Buscar por cliente ou descrição...')).toBeVisible();
  });
});

test.describe('Ordens de Serviço — criação', () => {
  test('abre modal ao clicar em Nova OS', async ({ page }) => {
    await setupMocks(page);
    await goToOrdens(page);
    await page.getByRole('button', { name: 'Nova OS' }).click();
    await expect(page.getByText('Nova Ordem de Serviço')).toBeVisible();
  });

  test('modal contém campos obrigatórios', async ({ page }) => {
    await setupMocks(page);
    await goToOrdens(page);
    await page.getByRole('button', { name: 'Nova OS' }).click();
    await expect(page.getByText('Descrição do problema *')).toBeVisible();
    await expect(page.getByText('Data prevista')).toBeVisible();
  });
});

test.describe('Ordens de Serviço — permissões', () => {
  test('Owner vê botão de excluir', async ({ page }) => {
    await setupMocks(page);
    await goToOrdens(page);
    await expect(page.getByRole('button', { name: 'Excluir OS-001' })).toBeVisible();
  });

  test('Technician não vê botão de excluir', async ({ page }) => {
    await mockSession(page, { userId: 'u2', userName: 'Técnico', userEmail: 'tec@example.com' });
    await page.route(`${BASE}/api/auth/login`, async (route: Route) => {
      await route.fulfill({ status: 200, contentType: 'application/json', body: JSON.stringify({ success: true, data: { userId: 'u2', userName: 'Técnico', userEmail: 'tec@test.com', accessToken: 'tok2' } }) });
    });
    await page.route(`${BASE}/api/companies`, async (route: Route) => {
      await route.fulfill({ status: 200, contentType: 'application/json', body: JSON.stringify({ success: true, data: [{ company: { id: 'co1', name: 'Assistência', segment: 'Assistência técnica', phone: '11999', createdAt: '2026-01-01T00:00:00Z' }, role: 'Technician' }] }) });
    });
    await page.route(`${BASE}/api/service-orders*`, async (route: Route) => {
      await route.fulfill({ status: 200, contentType: 'application/json', body: JSON.stringify({ success: true, data: { items: [mockOS], totalCount: 1, page: 1, pageSize: 20, totalPages: 1 } }) });
    });
    await page.route(`${BASE}/api/companies/co1/members*`, async (route: Route) => {
      await route.fulfill({ status: 200, contentType: 'application/json', body: JSON.stringify({ success: true, data: [] }) });
    });
    await page.route(`${BASE}/api/clients*`, async (route: Route) => {
      await route.fulfill({ status: 200, contentType: 'application/json', body: JSON.stringify({ success: true, data: { items: [], totalCount: 0, page: 1, pageSize: 20, totalPages: 0 } }) });
    });
    await page.goto('/login');
    await page.getByPlaceholder('seu@email.com').fill('tec@test.com');
    await page.getByPlaceholder('••••••••').fill('senha123');
    await page.getByRole('button', { name: 'Entrar' }).click();
    await page.waitForURL('**/dashboard');
    await page.goto('/ordens');
    await expect(page.getByRole('cell', { name: 'OS-001', exact: true })).toBeVisible();
    await expect(page.getByRole('button', { name: /Excluir/ })).toHaveCount(0);
  });
});
