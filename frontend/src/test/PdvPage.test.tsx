import { describe, it, expect, beforeEach, vi } from 'vitest';
import { render, screen, waitFor, fireEvent, within } from '@testing-library/react';
import { MemoryRouter } from 'react-router-dom';
import { QueryClient, QueryClientProvider } from '@tanstack/react-query';
import { http, HttpResponse } from 'msw';
import PdvPage from '@/pages/PdvPage';
import { useCompanyStore } from '@/stores/companyStore';
import { useAuthStore } from '@/stores/authStore';
import { server } from './server';
import type { CashRegisterReport, CashRegisterSession, CompanyRole, Product, ProductVariant, Sale } from '@/types';

const BASE = 'http://localhost:5239';

const toast = vi.hoisted(() => ({ success: vi.fn(), error: vi.fn() }));
vi.mock('sonner', () => ({ toast }));

const variant = (over: Partial<ProductVariant> = {}): ProductVariant => ({
  id: 'var-1', productId: 'prod-1', sku: null, priceOverride: null, stockQuantity: 10, minStockAlert: 0, isActive: true, attributeValues: [], ...over,
});

const product = (over: Partial<Product> = {}): Product => ({
  id: 'prod-1', name: 'Camiseta Azul', description: null, basePrice: 50, costPrice: null, categoryId: null, categoryName: null,
  isActive: true, variants: [variant()], createdAt: '2026-12-01T10:00:00', ...over,
});

const session: CashRegisterSession = {
  id: 'sess-1', openedByUserId: 'user-1', status: 'Open', openingAmount: 100, closingAmount: null,
  openedAt: '2026-12-11T08:00:00', closedAt: null, totalSales: 0, saleCount: 0,
};

const sale = (over: Partial<Sale> = {}): Sale => ({
  id: 'sale-1', number: 'VD-0001', clientId: null, clientName: null, cashRegisterSessionId: 'sess-1', soldByUserId: 'user-1',
  grossAmount: 50, discountAmount: 0, totalAmount: 50, status: 'Completed', closedAt: '2026-12-11T09:00:00',
  createdAt: '2026-12-11T09:00:00', items: [], payments: [{ id: 'pay-1', method: 'Cash', amount: 50 }], ...over,
});

const paged = <T,>(items: T[]) => ({ items, totalCount: items.length, page: 1, pageSize: 24, totalPages: 1 });

function mockPdv({ current = session as CashRegisterSession | null, products = [product()], sales = [] as Sale[] } = {}) {
  server.use(
    http.get(`${BASE}/api/cash-register/current`, () => HttpResponse.json({ success: true, data: current })),
    http.get(`${BASE}/api/product-categories`, () => HttpResponse.json({ success: true, data: [] })),
    http.get(`${BASE}/api/products`, () => HttpResponse.json({ success: true, data: paged(products) })),
    http.get(`${BASE}/api/sales`, () => HttpResponse.json({ success: true, data: paged(sales) })),
  );
}

function renderPdv(role: CompanyRole = 'Owner') {
  useCompanyStore.setState({
    company: { id: 'co-1', name: 'Loja Teste', segment: 'Varejo', phone: '11999990000', createdAt: '2026-01-01T00:00:00', role, businessType: 'Both' },
    companyId: 'co-1',
  });
  useAuthStore.setState({ userId: 'user-1', userName: 'Ana', userEmail: 'ana@example.com', accessToken: 'token', isAuthenticated: true });
  const qc = new QueryClient({ defaultOptions: { queries: { retry: false } } });
  return render(
    <MemoryRouter>
      <QueryClientProvider client={qc}><PdvPage /></QueryClientProvider>
    </MemoryRouter>,
  );
}

async function addShirtAndCheckout() {
  fireEvent.click(await screen.findByRole('button', { name: /Camiseta Azul/ }));
  fireEvent.click(screen.getByRole('button', { name: 'Finalizar venda' }));
  return screen.findByRole('dialog');
}

beforeEach(() => {
  useCompanyStore.setState({ company: null, companyId: null });
  toast.success.mockClear();
  toast.error.mockClear();
});

describe('PdvPage — caixa', () => {
  it('pede para abrir o caixa e libera o PDV depois', async () => {
    mockPdv({ current: null });
    let body: unknown;
    server.use(http.post(`${BASE}/api/cash-register/open`, async ({ request }) => {
      body = await request.json();
      return HttpResponse.json({ success: true, data: session }, { status: 201 });
    }));
    renderPdv();

    fireEvent.change(await screen.findByLabelText('Valor inicial em dinheiro'), { target: { value: '100,50' } });
    fireEvent.click(screen.getByRole('button', { name: 'Abrir caixa' }));

    expect(await screen.findByRole('button', { name: /Fechar caixa/ })).toBeInTheDocument();
    expect(body).toEqual({ openingAmount: 100.5 });
  });

  it('mostra erro com "Tentar novamente" quando o caixa não carrega', async () => {
    server.use(http.get(`${BASE}/api/cash-register/current`, () => HttpResponse.json({ success: false }, { status: 500 })));
    renderPdv();
    expect(await screen.findByRole('button', { name: 'Tentar novamente' })).toBeInTheDocument();
  });

  it('o fechamento mostra a quantidade de vendas e envia o valor contado', async () => {
    mockPdv();
    const report: CashRegisterReport = {
      totalSales: 150, saleCount: 3, totalByCash: 100, totalByCard: 50, totalByPix: 0,
      totalWithdrawals: 0, totalDeposits: 0, expectedCashBalance: 200, declaredClosingAmount: null, difference: null,
    };
    let body: unknown;
    server.use(
      http.get(`${BASE}/api/cash-register/sess-1/report`, () => HttpResponse.json({ success: true, data: report })),
      http.post(`${BASE}/api/cash-register/close`, async ({ request }) => {
        body = await request.json();
        return HttpResponse.json({ success: true, data: { ...session, status: 'Closed' } });
      }),
    );
    renderPdv();

    fireEvent.click(await screen.findByRole('button', { name: /Fechar caixa/ }));
    const dialog = await screen.findByRole('dialog');
    expect(await within(dialog).findByText('Vendas (3)')).toBeInTheDocument();
    fireEvent.change(within(dialog).getByLabelText('Dinheiro contado na gaveta'), { target: { value: '190' } });
    expect(within(dialog).getByText(/falta/)).toBeInTheDocument();
    fireEvent.click(within(dialog).getByRole('button', { name: 'Fechar caixa' }));

    await waitFor(() => expect(body).toEqual({ closingAmount: 190 }));
  });
});

describe('PdvPage — venda', () => {
  it('envia requestId, mantém o mesmo na nova tentativa e troca depois da venda', async () => {
    mockPdv();
    const requestIds: string[] = [];
    let attempt = 0;
    server.use(http.post(`${BASE}/api/sales`, async ({ request }) => {
      const body = (await request.json()) as { requestId: string; payments: unknown; items: unknown; cashRegisterSessionId: string };
      requestIds.push(body.requestId);
      attempt += 1;
      if (attempt === 1) return HttpResponse.error();
      expect(body.payments).toEqual([{ method: 'Cash', amount: 50 }]);
      expect(body.items).toEqual([{ productVariantId: 'var-1', quantity: 1 }]);
      expect(body.cashRegisterSessionId).toBe('sess-1');
      return HttpResponse.json({ success: true, data: sale({ number: `VD-000${attempt}` }) }, { status: 201 });
    }));
    renderPdv();

    let dialog = await addShirtAndCheckout();
    fireEvent.click(within(dialog).getByRole('button', { name: 'Confirmar venda' }));
    await waitFor(() => expect(toast.error).toHaveBeenCalled());
    const confirm = within(dialog).getByRole('button', { name: 'Confirmar venda' });
    await waitFor(() => expect(confirm).toBeEnabled());
    fireEvent.click(confirm);
    await waitFor(() => expect(screen.queryByRole('dialog')).not.toBeInTheDocument());

    dialog = await addShirtAndCheckout();
    fireEvent.click(within(dialog).getByRole('button', { name: 'Confirmar venda' }));
    await waitFor(() => expect(requestIds).toHaveLength(3));

    expect(requestIds[0]).toMatch(/^[0-9a-f-]{36}$/);
    expect(requestIds[1]).toBe(requestIds[0]);
    expect(requestIds[2]).not.toBe(requestIds[0]);
  });

  it('trata "Venda já registrada." (200) como sucesso e limpa o carrinho', async () => {
    mockPdv();
    server.use(http.post(`${BASE}/api/sales`, () =>
      HttpResponse.json({ success: true, message: 'Venda já registrada.', data: sale() }, { status: 200 })));
    renderPdv();

    const dialog = await addShirtAndCheckout();
    fireEvent.click(within(dialog).getByRole('button', { name: 'Confirmar venda' }));

    await waitFor(() => expect(toast.success).toHaveBeenCalledWith('A venda VD-0001 já estava registrada.'));
    expect(screen.getByText('Toque num produto para colocar no carrinho.')).toBeInTheDocument();
  });

  it('só confirma quando os pagamentos batem com o total ao centavo', async () => {
    mockPdv();
    renderPdv();

    const dialog = await addShirtAndCheckout();
    const amount = within(dialog).getByLabelText('Valor do pagamento 1');
    fireEvent.change(amount, { target: { value: '49,99' } });
    expect(within(dialog).getByText(/Faltam R\$\s*0,01/)).toBeInTheDocument();
    expect(within(dialog).getByRole('button', { name: 'Confirmar venda' })).toBeDisabled();

    fireEvent.change(amount, { target: { value: '50,00' } });
    expect(within(dialog).getByRole('button', { name: 'Confirmar venda' })).toBeEnabled();
  });

  it('não deixa o desconto passar do subtotal', async () => {
    mockPdv();
    renderPdv();

    fireEvent.click(await screen.findByRole('button', { name: /Camiseta Azul/ }));
    fireEvent.change(screen.getByLabelText('Desconto (R$)'), { target: { value: '60' } });

    expect(screen.getByRole('alert')).toHaveTextContent('O desconto não pode passar do subtotal.');
    expect(screen.getByRole('button', { name: 'Finalizar venda' })).toBeDisabled();
  });

  it('não põe no carrinho mais do que há em estoque', async () => {
    mockPdv({ products: [product({ variants: [variant({ stockQuantity: 1 })] })] });
    renderPdv();

    const card = await screen.findByRole('button', { name: /Camiseta Azul/ });
    fireEvent.click(card);
    fireEvent.click(card);

    expect(toast.error).toHaveBeenCalledWith('Só há 1 de Camiseta Azul em estoque.');
    expect(screen.getByLabelText('Quantidade de Camiseta Azul')).toHaveValue('1');
  });
});

describe('PdvPage — cancelamento', () => {
  it('pede confirmação antes de cancelar', async () => {
    mockPdv({ sales: [sale()] });
    let cancelled = false;
    server.use(http.patch(`${BASE}/api/sales/sale-1/cancel`, () => {
      cancelled = true;
      return HttpResponse.json({ success: true, data: sale({ status: 'Cancelled' }) });
    }));
    renderPdv('Manager');

    // Table and phone list are both in the DOM; CSS shows one of them.
    fireEvent.click((await screen.findAllByRole('button', { name: 'Cancelar venda VD-0001' }))[0]);
    const dialog = await screen.findByRole('alertdialog');
    expect(within(dialog).getByText(/os produtos voltam para o estoque/)).toBeInTheDocument();
    expect(cancelled).toBe(false);

    fireEvent.click(within(dialog).getByRole('button', { name: 'Cancelar venda' }));
    await waitFor(() => expect(cancelled).toBe(true));
  });

  it('o técnico não vê o botão de cancelar', async () => {
    mockPdv({ sales: [sale()] });
    renderPdv('Technician');

    expect((await screen.findAllByText('VD-0001')).length).toBeGreaterThan(0);
    expect(screen.queryAllByRole('button', { name: 'Cancelar venda VD-0001' })).toHaveLength(0);
    expect(screen.getAllByRole('button', { name: /Baixar recibo/ }).length).toBeGreaterThan(0);
  });
});

describe('PdvPage — técnico', () => {
  it('não vê sangria, suprimento nem os totais do caixa, mas fecha o caixa', async () => {
    mockPdv();
    let reportRequested = false;
    let closed = false;
    server.use(
      http.get(`${BASE}/api/cash-register/sess-1/report`, () => { reportRequested = true; return HttpResponse.json({ success: true, data: null }); }),
      http.post(`${BASE}/api/cash-register/close`, () => { closed = true; return HttpResponse.json({ success: true, data: { ...session, status: 'Closed' } }); }),
    );
    renderPdv('Technician');

    fireEvent.click(await screen.findByRole('button', { name: /Fechar caixa/ }));
    expect(screen.queryByRole('button', { name: /Sangria/ })).not.toBeInTheDocument();
    expect(screen.queryByRole('button', { name: /Suprimento/ })).not.toBeInTheDocument();

    const dialog = await screen.findByRole('dialog');
    expect(within(dialog).queryByText(/Dinheiro esperado/)).not.toBeInTheDocument();
    fireEvent.change(within(dialog).getByLabelText('Dinheiro contado na gaveta'), { target: { value: '150' } });
    expect(within(dialog).queryByText('Diferença')).not.toBeInTheDocument();
    fireEvent.click(within(dialog).getByRole('button', { name: 'Fechar caixa' }));

    await waitFor(() => expect(closed).toBe(true));
    expect(reportRequested).toBe(false);
  });
});

describe('PdvPage — requestId recusado', () => {
  it('gera um requestId novo depois de um 409 e mostra a mensagem', async () => {
    mockPdv();
    const requestIds: string[] = [];
    server.use(http.post(`${BASE}/api/sales`, async ({ request }) => {
      const body = (await request.json()) as { requestId: string };
      requestIds.push(body.requestId);
      if (requestIds.length === 1) {
        return HttpResponse.json({ success: false, message: 'requestId já usado com outros dados.' }, { status: 409 });
      }
      return HttpResponse.json({ success: true, data: sale() }, { status: 201 });
    }));
    renderPdv();

    const dialog = await addShirtAndCheckout();
    fireEvent.click(within(dialog).getByRole('button', { name: 'Confirmar venda' }));
    await waitFor(() => expect(toast.error).toHaveBeenCalledWith(expect.stringContaining('requestId já usado com outros dados.')));

    const confirm = within(dialog).getByRole('button', { name: 'Confirmar venda' });
    await waitFor(() => expect(confirm).toBeEnabled());
    fireEvent.click(confirm);
    await waitFor(() => expect(requestIds).toHaveLength(2));
    expect(requestIds[1]).not.toBe(requestIds[0]);
  });
});

