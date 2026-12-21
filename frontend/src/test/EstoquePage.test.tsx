import { describe, it, expect, beforeEach } from 'vitest';
import { render, screen, waitFor, fireEvent } from '@testing-library/react';
import { MemoryRouter } from 'react-router-dom';
import { QueryClient, QueryClientProvider } from '@tanstack/react-query';
import { http, HttpResponse } from 'msw';
import EstoquePage from '@/pages/EstoquePage';
import { useCompanyStore } from '@/stores/companyStore';
import { useAuthStore } from '@/stores/authStore';
import { server } from './server';
import type { Company, CompanyRole, ProductResponse, VariantResponse } from '@/types';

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
    categoryId: 'cat-1',
    categoryName: 'Vestuário',
    isActive: true,
    variants: [makeVariant()],
    createdAt: '2026-05-01T00:00:00Z',
    ...overrides,
  };
}

function useEstoqueHandlers(products: ProductResponse[] = [makeProduct()]) {
  server.use(
    http.get(`${BASE}/api/products`, () =>
      HttpResponse.json({
        success: true,
        data: { items: products, totalCount: products.length, page: 1, pageSize: 20, totalPages: 1 },
      })
    ),
    http.get(`${BASE}/api/product-categories`, () =>
      HttpResponse.json({
        success: true,
        data: [{ id: 'cat-1', name: 'Vestuário' }],
      })
    ),
  );
}

function renderEstoquePage(role: CompanyRole = 'Owner') {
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
        <EstoquePage />
      </QueryClientProvider>
    </MemoryRouter>
  );
}

beforeEach(() => {
  useCompanyStore.setState({ company: null, companyId: null });
  useAuthStore.setState({ userId: null, userName: null, userEmail: null, accessToken: null, isAuthenticated: false });
});

// ── Estrutura básica ─────────────────────────────────────────────────────────

describe('EstoquePage — estrutura básica', () => {
  it('exibe título e botão "Novo produto"', async () => {
    useEstoqueHandlers();
    renderEstoquePage();

    expect(screen.getByText('Estoque')).toBeInTheDocument();
    expect(screen.getByRole('button', { name: /Novo produto/ })).toBeInTheDocument();
  });

  it('exibe campo de busca e filtro de categorias', () => {
    useEstoqueHandlers();
    renderEstoquePage();

    expect(screen.getByPlaceholderText('Buscar por nome ou SKU...')).toBeInTheDocument();
    expect(screen.getByText('Todas as categorias')).toBeInTheDocument();
  });

  it('exibe estado vazio quando não há produtos', async () => {
    useEstoqueHandlers([]);
    renderEstoquePage();

    await waitFor(() => {
      expect(screen.getByText('Nenhum produto cadastrado ainda.')).toBeInTheDocument();
    });
  });
});

// ── Listagem ─────────────────────────────────────────────────────────────────

describe('EstoquePage — listagem de produtos', () => {
  it('exibe produto com nome, badge de categoria, preço e contagem de variantes', async () => {
    useEstoqueHandlers();
    renderEstoquePage();

    await waitFor(() => {
      expect(screen.getByText('Camiseta Azul')).toBeInTheDocument();
    });
    expect(screen.getByText('Vestuário')).toBeInTheDocument();
    expect(screen.getByText(/R\$\s*50,00/)).toBeInTheDocument();
    expect(screen.getByText('1 variante')).toBeInTheDocument();
    expect(screen.getByText(/estoque total: 10/)).toBeInTheDocument();
  });

  // RN-EST-007: alerta quando StockQuantity <= MinStockAlert e MinStockAlert > 0
  it('exibe badge "Estoque baixo" quando estoque está abaixo do mínimo', async () => {
    useEstoqueHandlers([
      makeProduct({ variants: [makeVariant({ stockQuantity: 1, minStockAlert: 5 })] }),
    ]);
    renderEstoquePage();

    await waitFor(() => {
      expect(screen.getByText('Estoque baixo')).toBeInTheDocument();
    });
  });

  // RN-EST-007: MinStockAlert = 0 nunca dispara alerta, mesmo com estoque zerado
  it('não exibe badge de alerta quando MinStockAlert é 0', async () => {
    useEstoqueHandlers([
      makeProduct({ variants: [makeVariant({ stockQuantity: 0, minStockAlert: 0 })] }),
    ]);
    renderEstoquePage();

    await waitFor(() => {
      expect(screen.getByText('Camiseta Azul')).toBeInTheDocument();
    });
    expect(screen.queryByText('Estoque baixo')).not.toBeInTheDocument();
  });

  it('exibe badge "Inativo" para produto inativo', async () => {
    useEstoqueHandlers([makeProduct({ isActive: false })]);
    renderEstoquePage();

    await waitFor(() => {
      expect(screen.getByText('Inativo')).toBeInTheDocument();
    });
  });

  it('expande a tabela de variantes com SKU, preço e estoque', async () => {
    useEstoqueHandlers();
    renderEstoquePage();

    await waitFor(() => {
      expect(screen.getByText('Camiseta Azul')).toBeInTheDocument();
    });

    fireEvent.click(screen.getByTitle('Expandir variantes'));

    await waitFor(() => {
      expect(screen.getByText('CAM-001')).toBeInTheDocument();
    });
    expect(screen.getByTitle('Ajustar estoque')).toBeInTheDocument();
    expect(screen.getByTitle('Ver movimentações')).toBeInTheDocument();
  });
});

// ── Modal de produto ─────────────────────────────────────────────────────────

describe('EstoquePage — modal de produto', () => {
  it('abre modal "Novo produto" ao clicar no botão', async () => {
    useEstoqueHandlers();
    renderEstoquePage();

    fireEvent.click(screen.getByRole('button', { name: /Novo produto/ }));

    await waitFor(() => {
      expect(screen.getByText('Novo produto', { selector: 'h2' })).toBeInTheDocument();
    });
    expect(screen.getByPlaceholderText('Ex: Camiseta')).toBeInTheDocument();
  });

  it('abre modal de edição com dados do produto', async () => {
    useEstoqueHandlers();
    renderEstoquePage();

    await waitFor(() => {
      expect(screen.getByText('Camiseta Azul')).toBeInTheDocument();
    });

    fireEvent.click(screen.getByTitle('Editar produto'));

    await waitFor(() => {
      expect(screen.getByText('Editar produto', { selector: 'h2' })).toBeInTheDocument();
    });
    expect((screen.getByPlaceholderText('Ex: Camiseta') as HTMLInputElement).value)
      .toBe('Camiseta Azul');
  });
});

// ── Ajuste de estoque ────────────────────────────────────────────────────────

describe('EstoquePage — ajuste de estoque', () => {
  async function openAdjustModal() {
    useEstoqueHandlers();
    renderEstoquePage();
    await waitFor(() => {
      expect(screen.getByText('Camiseta Azul')).toBeInTheDocument();
    });
    fireEvent.click(screen.getByTitle('Expandir variantes'));
    await waitFor(() => {
      expect(screen.getByTitle('Ajustar estoque')).toBeInTheDocument();
    });
    fireEvent.click(screen.getByTitle('Ajustar estoque'));
    await waitFor(() => {
      expect(screen.getByText('Ajustar estoque', { selector: 'h2' })).toBeInTheDocument();
    });
  }

  it('exibe opções Entrada/Saída e campos obrigatórios', async () => {
    await openAdjustModal();

    expect(screen.getByLabelText('Entrada')).toBeInTheDocument();
    expect(screen.getByLabelText('Saída')).toBeInTheDocument();
    expect(screen.getByLabelText('Quantidade *')).toBeInTheDocument();
    expect(screen.getByLabelText('Motivo *')).toBeInTheDocument();
    expect(screen.getByText('Mínimo 5 caracteres')).toBeInTheDocument();
  });

  it('mostra preview "Estoque atual → Novo estoque" ao digitar quantidade', async () => {
    await openAdjustModal();

    fireEvent.change(screen.getByLabelText('Quantidade *'), { target: { value: '5' } });

    await waitFor(() => {
      expect(screen.getByText(/Estoque atual:/)).toBeInTheDocument();
      expect(screen.getByText(/Novo estoque:/)).toBeInTheDocument();
    });
  });

  it('envia ajuste de estoque para a API (RN-EST-003)', async () => {
    let body: Record<string, unknown> | null = null;
    server.use(
      http.post(`${BASE}/api/products/:id/variants/:variantId/stock-adjust`, async ({ request }) => {
        body = (await request.json()) as Record<string, unknown>;
        return HttpResponse.json({ success: true, message: 'ok', data: null });
      })
    );

    await openAdjustModal();

    fireEvent.change(screen.getByLabelText('Quantidade *'), { target: { value: '5' } });
    fireEvent.change(screen.getByLabelText('Motivo *'), {
      target: { value: 'Recebimento de fornecedor' },
    });
    fireEvent.click(screen.getByRole('button', { name: /Confirmar/ }));

    await waitFor(() => {
      expect(body).not.toBeNull();
    });
    expect(body!.quantity).toBe(5);
    expect(body!.type).toBe('In');
    expect(body!.reason).toBe('Recebimento de fornecedor');
  });
});
