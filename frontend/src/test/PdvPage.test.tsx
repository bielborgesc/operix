import { describe, it, expect, beforeEach } from 'vitest';
import { render, screen, waitFor, fireEvent, within } from '@testing-library/react';
import { MemoryRouter } from 'react-router-dom';
import { QueryClient, QueryClientProvider } from '@tanstack/react-query';
import { http, HttpResponse } from 'msw';
import PdvPage from '@/pages/PdvPage';
import { useCompanyStore } from '@/stores/companyStore';
import { useAuthStore } from '@/stores/authStore';
import { server } from './server';
import type {
  CashRegisterSession, Company, CompanyRole, ProductResponse, Sale, VariantResponse,
} from '@/types';

const BASE = 'http://localhost:5239';

function makeVariant(overrides: Partial<VariantResponse> = {}): VariantResponse {
  return {
    id: 'var-1',
    sku: 'CAM-001',
    priceOverride: null,
    stockQuantity: 10,
    minStockAlert: 0,
    isActive: true,
    attributeValues: [],
    ...overrides,
  };
}

function makeProduct(overrides: Partial<ProductResponse> = {}): ProductResponse {
  return {
    id: 'prod-1',
    name: 'Camiseta Azul',
    description: null,
    basePrice: 50,
    costPrice: null,
    categoryId: null,
    categoryName: null,
    isActive: true,
    variants: [makeVariant()],
    createdAt: '2026-05-01T00:00:00Z',
    ...overrides,
  };
}

function makeSession(overrides: Partial<CashRegisterSession> = {}): CashRegisterSession {
  return {
    id: 'sess-1',
    companyId: 'co-1',
    openedByUserId: 'user-1',
    status: 'Open',
    openingAmount: 100,
    closingAmount: null,
    openedAt: '2026-06-11T08:00:00Z',
    closedAt: null,
    ...overrides,
  };
}

function makeSale(overrides: Partial<Sale> = {}): Sale {
  return {
    id: 'sale-1',
    number: 'VD-0001',
    clientId: null,
    clientName: null,
    cashRegisterSessionId: 'sess-1',
    soldByUserId: 'user-1',
    grossAmount: 50,
    discountAmount: 0,
    totalAmount: 50,
    status: 'Completed',
    closedAt: '2026-06-11T09:00:00Z',
    createdAt: '2026-06-11T09:00:00Z',
    items: [],
    payments: [{ id: 'pay-1', saleId: 'sale-1', method: 'Cash', amount: 50 }],
    ...overrides,
  };
}

function paged<T>(items: T[]) {
  return { items, totalCount: items.length, page: 1, pageSize: 24, totalPages: 1 };
}

/** Registers the handlers every PdvPage render needs. */
function usePdvHandlers({
  session = makeSession(),
  products = [makeProduct()],
  sales = [] as Sale[],
}: {
  session?: CashRegisterSession | null;
  products?: ProductResponse[];
  sales?: Sale[];
} = {}) {
  server.use(
    http.get(`${BASE}/api/cash-register/current`, () =>
      HttpResponse.json({ success: true, data: session })
    ),
    http.get(`${BASE}/api/product-categories`, () =>
      HttpResponse.json({ success: true, data: [] })
    ),
    http.get(`${BASE}/api/products`, () =>
      HttpResponse.json({ success: true, data: paged(products) })
    ),
    http.get(`${BASE}/api/sales`, () =>
      HttpResponse.json({ success: true, data: paged(sales) })
    ),
  );
}

function renderPdvPage(role: CompanyRole = 'Owner') {
  const qc = new QueryClient({ defaultOptions: { queries: { retry: false } } });
  useCompanyStore.setState({
    company: {
      id: 'co-1', name: 'Loja Teste', segment: 'Varejo',
      phone: '11999', createdAt: '2026-01-01T00:00:00Z', role,
    } as Company & { role: CompanyRole },
    companyId: 'co-1',
  });
  useAuthStore.setState({
    userId: 'user-1', userName: 'João', userEmail: 'joao@test.com',
    accessToken: 'token', isAuthenticated: true,
  });
  return render(
    <MemoryRouter>
      <QueryClientProvider client={qc}>
        <PdvPage />
      </QueryClientProvider>
    </MemoryRouter>
  );
}

beforeEach(() => {
  useCompanyStore.setState({ company: null, companyId: null });
  useAuthStore.setState({ userId: null, userName: null, userEmail: null, accessToken: null, isAuthenticated: false });
});

// ── Guard de caixa fechado ───────────────────────────────────────────────────

describe('PdvPage — guard de caixa fechado', () => {
  it('exibe modal de abertura quando não há caixa aberto', async () => {
    usePdvHandlers({ session: null });
    renderPdvPage();

    await waitFor(() => {
      expect(screen.getByText('Abrir caixa', { selector: 'h1' })).toBeInTheDocument();
    });
    expect(screen.getByLabelText('Valor inicial em caixa')).toBeInTheDocument();
    // O carrinho não é renderizado enquanto o caixa está fechado
    expect(screen.queryByText('Finalizar venda')).not.toBeInTheDocument();
  });

  it('abre o caixa e libera o PDV ao informar valor inicial', async () => {
    usePdvHandlers({ session: null });
    server.use(
      http.post(`${BASE}/api/cash-register/open`, () =>
        HttpResponse.json({ success: true, data: makeSession() })
      )
    );
    renderPdvPage();

    await waitFor(() => {
      expect(screen.getByLabelText('Valor inicial em caixa')).toBeInTheDocument();
    });

    fireEvent.change(screen.getByLabelText('Valor inicial em caixa'), { target: { value: '100,00' } });
    fireEvent.click(screen.getByRole('button', { name: 'Abrir caixa' }));

    await waitFor(() => {
      expect(screen.getByText('PDV')).toBeInTheDocument();
    });
    expect(screen.getByText('Sangria')).toBeInTheDocument();
    expect(screen.getByText('Suprimento')).toBeInTheDocument();
    expect(screen.getByText('Fechar caixa')).toBeInTheDocument();
  });
});

// ── Catálogo ─────────────────────────────────────────────────────────────────

describe('PdvPage — catálogo', () => {
  it('lista produtos com nome e preço', async () => {
    usePdvHandlers();
    renderPdvPage();

    await waitFor(() => {
      expect(screen.getByText('Camiseta Azul')).toBeInTheDocument();
    });
    expect(screen.getByText(/R\$\s*50,00/)).toBeInTheDocument();
  });

  it('exibe badge "Sem estoque" e desabilita produto esgotado (RN-EST-002)', async () => {
    usePdvHandlers({
      products: [makeProduct({ variants: [makeVariant({ stockQuantity: 0 })] })],
    });
    renderPdvPage();

    await waitFor(() => {
      expect(screen.getByText('Sem estoque')).toBeInTheDocument();
    });
    const card = screen.getByText('Camiseta Azul').closest('button')!;
    expect(card).toBeDisabled();
  });

  it('não exibe produto inativo no catálogo (RN-EST-006)', async () => {
    usePdvHandlers({
      products: [
        makeProduct(),
        makeProduct({ id: 'prod-2', name: 'Produto Inativo', isActive: false }),
      ],
    });
    renderPdvPage();

    await waitFor(() => {
      expect(screen.getByText('Camiseta Azul')).toBeInTheDocument();
    });
    expect(screen.queryByText('Produto Inativo')).not.toBeInTheDocument();
  });

  it('oculta produto cujas variantes estão todas inativas (RN-EST-001)', async () => {
    usePdvHandlers({
      products: [
        makeProduct(),
        makeProduct({
          id: 'prod-3',
          name: 'Sem Variante Ativa',
          variants: [makeVariant({ id: 'var-x', isActive: false })],
        }),
      ],
    });
    renderPdvPage();

    await waitFor(() => {
      expect(screen.getByText('Camiseta Azul')).toBeInTheDocument();
    });
    expect(screen.queryByText('Sem Variante Ativa')).not.toBeInTheDocument();
  });
});

// ── Carrinho ─────────────────────────────────────────────────────────────────

describe('PdvPage — carrinho', () => {
  it('começa vazio com botão "Finalizar venda" desabilitado', async () => {
    usePdvHandlers();
    renderPdvPage();

    await waitFor(() => {
      expect(screen.getByText('Finalizar venda')).toBeInTheDocument();
    });
    expect(screen.getByText(/Selecione produtos no catálogo/)).toBeInTheDocument();
    expect(screen.getByRole('button', { name: 'Finalizar venda' })).toBeDisabled();
  });

  it('adiciona produto de variante única ao carrinho com um clique', async () => {
    usePdvHandlers();
    renderPdvPage();

    await waitFor(() => {
      expect(screen.getByText('Camiseta Azul')).toBeInTheDocument();
    });

    fireEvent.click(screen.getByText('Camiseta Azul').closest('button')!);

    await waitFor(() => {
      expect(screen.getByText('Carrinho').parentElement).toBeInTheDocument();
      // Produto agora aparece também na coluna do carrinho
      expect(screen.getAllByText('Camiseta Azul').length).toBeGreaterThan(1);
    });
    expect(screen.getByRole('button', { name: 'Finalizar venda' })).toBeEnabled();
    // Total reflete o item adicionado
    expect(screen.getByText('Total')).toBeInTheDocument();
  });

  it('abre seletor de variantes para produto com múltiplas variantes', async () => {
    usePdvHandlers({
      products: [
        makeProduct({
          variants: [
            makeVariant({
              id: 'var-p',
              attributeValues: [{ attributeName: 'Tamanho', value: 'P' }],
            }),
            makeVariant({
              id: 'var-m',
              sku: 'CAM-002',
              attributeValues: [{ attributeName: 'Tamanho', value: 'M' }],
            }),
          ],
        }),
      ],
    });
    renderPdvPage();

    await waitFor(() => {
      expect(screen.getByText('Camiseta Azul')).toBeInTheDocument();
    });
    expect(screen.getByText('2 variantes')).toBeInTheDocument();

    fireEvent.click(screen.getByText('Camiseta Azul').closest('button')!);

    await waitFor(() => {
      expect(screen.getByText('P')).toBeInTheDocument();
      expect(screen.getByText('M')).toBeInTheDocument();
    });
  });

  it('zera desconto maior que o subtotal no blur (RN-PDV-009)', async () => {
    usePdvHandlers();
    renderPdvPage();

    await waitFor(() => {
      expect(screen.getByText('Camiseta Azul')).toBeInTheDocument();
    });
    fireEvent.click(screen.getByText('Camiseta Azul').closest('button')!);

    const discountInput = screen.getByLabelText('Desconto (R$)');
    fireEvent.change(discountInput, { target: { value: '999,00' } });
    fireEvent.blur(discountInput);

    await waitFor(() => {
      expect((discountInput as HTMLInputElement).value).toMatch(/^0(,00)?$/);
    });
  });
});

// ── Checkout ─────────────────────────────────────────────────────────────────

describe('PdvPage — checkout', () => {
  async function renderWithItemInCart() {
    usePdvHandlers();
    renderPdvPage();
    await waitFor(() => {
      expect(screen.getByText('Camiseta Azul')).toBeInTheDocument();
    });
    fireEvent.click(screen.getByText('Camiseta Azul').closest('button')!);
    fireEvent.click(screen.getByRole('button', { name: 'Finalizar venda' }));
    await waitFor(() => {
      expect(screen.getByText(/Finalizar venda —/)).toBeInTheDocument();
    });
  }

  it('abre modal com pagamento pré-preenchido com o total exato (RN-PDV-003)', async () => {
    await renderWithItemInCart();

    expect(screen.getByText(/Total pago:/)).toBeInTheDocument();
    expect(screen.queryByText(/Faltam/)).not.toBeInTheDocument();
    expect(screen.getByRole('button', { name: 'Confirmar venda' })).toBeEnabled();
  });

  it('bloqueia confirmação quando a soma dos pagamentos é menor que o total', async () => {
    await renderWithItemInCart();

    const dialog = screen.getByRole('dialog');
    const amountInput = within(dialog).getByPlaceholderText('0,00');
    fireEvent.change(amountInput, { target: { value: '40,00' } });

    await waitFor(() => {
      expect(screen.getByText(/Faltam/)).toBeInTheDocument();
    });
    expect(screen.getByRole('button', { name: 'Confirmar venda' })).toBeDisabled();
  });

  it('confirma a venda, limpa o carrinho e envia o payload correto', async () => {
    let body: Record<string, unknown> | null = null;
    server.use(
      http.post(`${BASE}/api/sales`, async ({ request }) => {
        body = (await request.json()) as Record<string, unknown>;
        return HttpResponse.json({ success: true, data: { number: 'VD-0001' } });
      })
    );

    await renderWithItemInCart();
    fireEvent.click(screen.getByRole('button', { name: 'Confirmar venda' }));

    await waitFor(() => {
      expect(screen.getByText(/Selecione produtos no catálogo/)).toBeInTheDocument();
    });
    expect(body).not.toBeNull();
    expect(body!.items).toEqual([{ productVariantId: 'var-1', quantity: 1 }]);
    expect(body!.payments).toEqual([{ method: 'Cash', amount: 50 }]);
  });
});

// ── Histórico de vendas ──────────────────────────────────────────────────────

describe('PdvPage — histórico de vendas', () => {
  it('lista vendas da sessão com número e total', async () => {
    usePdvHandlers({ sales: [makeSale()] });
    renderPdvPage();

    await waitFor(() => {
      expect(screen.getByText('VD-0001')).toBeInTheDocument();
    });
    expect(screen.getByText('Consumidor Final')).toBeInTheDocument();
    expect(screen.getByText('Concluída')).toBeInTheDocument();
  });

  it('exibe botões "Recibo" e "Cancelar" apenas para vendas concluídas', async () => {
    usePdvHandlers({
      sales: [
        makeSale(),
        makeSale({ id: 'sale-2', number: 'VD-0002', status: 'Cancelled' }),
      ],
    });
    renderPdvPage();

    await waitFor(() => {
      expect(screen.getByText('VD-0002')).toBeInTheDocument();
    });
    // Apenas a venda Completed tem ações
    expect(screen.getAllByRole('button', { name: /Recibo/ })).toHaveLength(1);
    expect(screen.getAllByRole('button', { name: /^Cancelar$/ })).toHaveLength(1);
    expect(screen.getByText('Cancelada')).toBeInTheDocument();
  });

  it('abre diálogo de confirmação ao cancelar venda', async () => {
    usePdvHandlers({ sales: [makeSale()] });
    renderPdvPage();

    await waitFor(() => {
      expect(screen.getByText('VD-0001')).toBeInTheDocument();
    });

    fireEvent.click(screen.getByRole('button', { name: /^Cancelar$/ }));

    await waitFor(() => {
      expect(screen.getByText(/Cancelar venda/)).toBeInTheDocument();
    });
  });
});
