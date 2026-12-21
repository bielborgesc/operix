import { describe, it, expect, beforeEach, vi } from 'vitest';
import { render, screen, waitFor, fireEvent, within } from '@testing-library/react';
import { MemoryRouter } from 'react-router-dom';
import { QueryClient, QueryClientProvider } from '@tanstack/react-query';
import { http, HttpResponse } from 'msw';
import EstoquePage from '@/pages/EstoquePage';
import { useCompanyStore } from '@/stores/companyStore';
import { server } from './server';
import type { CompanyRole, Product, ProductVariant } from '@/types';

const BASE = 'http://localhost:5239';

const toast = vi.hoisted(() => ({ success: vi.fn(), error: vi.fn() }));
vi.mock('sonner', () => ({ toast }));

const variant = (over: Partial<ProductVariant> = {}): ProductVariant => ({
  id: 'var-1', productId: 'prod-1', sku: 'CAM-P', priceOverride: null, stockQuantity: 10, minStockAlert: 0, isActive: true,
  attributeValues: [{ attributeValueId: 'av-1', attributeName: 'Tamanho', value: 'P' }], ...over,
});

const product = (over: Partial<Product> = {}): Product => ({
  id: 'prod-1', name: 'Camiseta', description: null, basePrice: 50, costPrice: null, categoryId: null, categoryName: null,
  isActive: true, variants: [variant()], createdAt: '2026-12-01T10:00:00', ...over,
});

function mockProducts(products: Product[], categories: { id: string; name: string }[] = []) {
  server.use(
    http.get(`${BASE}/api/product-categories`, () => HttpResponse.json({ success: true, data: categories })),
    http.get(`${BASE}/api/products`, () =>
      HttpResponse.json({ success: true, data: { items: products, totalCount: products.length, page: 1, pageSize: 20, totalPages: 1 } })),
  );
}

function renderEstoque(role: CompanyRole = 'Owner') {
  useCompanyStore.setState({
    company: { id: 'co-1', name: 'Loja Teste', segment: 'Varejo', phone: '11999990000', createdAt: '2026-01-01T00:00:00', role, businessType: 'Both' },
    companyId: 'co-1',
  });
  const qc = new QueryClient({ defaultOptions: { queries: { retry: false } } });
  return render(
    <MemoryRouter>
      <QueryClientProvider client={qc}><EstoquePage /></QueryClientProvider>
    </MemoryRouter>,
  );
}

async function expandProduct() {
  fireEvent.click(await screen.findByRole('button', { name: 'Ver variantes' }));
}

beforeEach(() => {
  toast.success.mockClear();
  toast.error.mockClear();
});

describe('EstoquePage', () => {
  it('cria produto com preço em reais e recusa preço zero', async () => {
    mockProducts([]);
    let body: unknown;
    server.use(http.post(`${BASE}/api/products`, async ({ request }) => {
      body = await request.json();
      return HttpResponse.json({ success: true, data: product() }, { status: 201 });
    }));
    renderEstoque();

    fireEvent.click(await screen.findByRole('button', { name: /Novo produto/ }));
    const dialog = await screen.findByRole('dialog');
    fireEvent.change(within(dialog).getByLabelText('Nome'), { target: { value: 'Camiseta' } });
    fireEvent.change(within(dialog).getByLabelText('Preço de venda'), { target: { value: '0' } });
    fireEvent.click(within(dialog).getByRole('button', { name: 'Salvar' }));
    expect(toast.error).toHaveBeenCalledWith('O preço de venda deve ser maior que zero.');

    fireEvent.change(within(dialog).getByLabelText('Preço de venda'), { target: { value: '1.234,50' } });
    fireEvent.click(within(dialog).getByRole('button', { name: 'Salvar' }));

    await waitFor(() => expect(body).toMatchObject({ name: 'Camiseta', basePrice: 1234.5, costPrice: null }));
  });

  it('editar variante não envia estoque; o estoque muda só pelo ajuste', async () => {
    mockProducts([product()]);
    let body: Record<string, unknown> = {};
    server.use(http.put(`${BASE}/api/products/prod-1/variants/var-1`, async ({ request }) => {
      body = (await request.json()) as Record<string, unknown>;
      return HttpResponse.json({ success: true, data: variant() });
    }));
    renderEstoque();
    await expandProduct();

    fireEvent.click(screen.getAllByRole('button', { name: 'Editar variante Camiseta P' })[0]);
    const dialog = await screen.findByRole('dialog');
    expect(within(dialog).queryByLabelText('Estoque inicial')).not.toBeInTheDocument();
    expect(within(dialog).getByRole('button', { name: 'Ajustar estoque' })).toBeInTheDocument();
    fireEvent.click(within(dialog).getByRole('button', { name: 'Salvar' }));

    await waitFor(() => expect(body).toHaveProperty('sku', 'CAM-P'));
    expect(body).not.toHaveProperty('stockQuantity');
  });

  it('ajusta estoque com motivo e não deixa ficar negativo', async () => {
    mockProducts([product({ variants: [variant({ stockQuantity: 2 })] })]);
    let body: unknown;
    server.use(http.post(`${BASE}/api/products/prod-1/variants/var-1/stock-adjust`, async ({ request }) => {
      body = await request.json();
      return HttpResponse.json({ success: true, data: variant() });
    }));
    renderEstoque();
    await expandProduct();

    fireEvent.click(screen.getAllByRole('button', { name: 'Ajustar estoque de Camiseta P' })[0]);
    const dialog = await screen.findByRole('dialog');
    fireEvent.click(within(dialog).getByRole('radio', { name: 'Saída' }));
    fireEvent.change(within(dialog).getByLabelText('Quantidade'), { target: { value: '3' } });
    expect(within(dialog).getByRole('button', { name: 'Confirmar ajuste' })).toBeDisabled();

    fireEvent.change(within(dialog).getByLabelText('Quantidade'), { target: { value: '1,5' } });
    fireEvent.click(within(dialog).getByRole('button', { name: 'Confirmar ajuste' }));
    expect(toast.error).toHaveBeenCalledWith('Informe o motivo do ajuste.');

    fireEvent.change(within(dialog).getByLabelText('Motivo'), { target: { value: 'Peça com defeito' } });
    fireEvent.click(within(dialog).getByRole('button', { name: 'Confirmar ajuste' }));
    await waitFor(() => expect(body).toEqual({ type: 'Out', quantity: 1.5, reason: 'Peça com defeito' }));
  });

  it('exclui variante só depois de confirmar e bloqueia a última', async () => {
    mockProducts([product({ variants: [variant(), variant({ id: 'var-2', attributeValues: [{ attributeValueId: 'av-2', attributeName: 'Tamanho', value: 'M' }] })] })]);
    let deleted = false;
    server.use(http.delete(`${BASE}/api/products/prod-1/variants/var-2`, () => {
      deleted = true;
      return new HttpResponse(null, { status: 204 });
    }));
    renderEstoque();
    await expandProduct();

    fireEvent.click(screen.getAllByRole('button', { name: 'Excluir variante Camiseta M' })[0]);
    const dialog = await screen.findByRole('alertdialog');
    expect(deleted).toBe(false);
    fireEvent.click(within(dialog).getByRole('button', { name: 'Excluir' }));
    await waitFor(() => expect(deleted).toBe(true));
  });

  it('a única variante não pode ser excluída', async () => {
    mockProducts([product()]);
    renderEstoque();
    await expandProduct();
    expect(screen.getAllByRole('button', { name: 'Excluir variante Camiseta P' })[0]).toBeDisabled();
  });

  it('o técnico não vê os botões de excluir', async () => {
    mockProducts([product()]);
    renderEstoque('Technician');
    await expandProduct();

    expect(screen.queryByRole('button', { name: 'Excluir Camiseta' })).not.toBeInTheDocument();
    expect(screen.queryByRole('button', { name: /Excluir variante/ })).not.toBeInTheDocument();
    expect(screen.getAllByRole('button', { name: 'Ajustar estoque de Camiseta P' })[0]).toBeInTheDocument();
  });

  it('mostra erro com "Tentar novamente" quando a lista não carrega', async () => {
    server.use(
      http.get(`${BASE}/api/product-categories`, () => HttpResponse.json({ success: true, data: [] })),
      http.get(`${BASE}/api/products`, () => HttpResponse.json({ success: false }, { status: 500 })),
    );
    renderEstoque();
    expect(await screen.findByRole('button', { name: 'Tentar novamente' })).toBeInTheDocument();
  });

  it('o técnico não vê nem envia o preço de custo', async () => {
    mockProducts([product()]);
    let body: Record<string, unknown> = {};
    server.use(http.put(`${BASE}/api/products/prod-1`, async ({ request }) => {
      body = (await request.json()) as Record<string, unknown>;
      return HttpResponse.json({ success: true, data: product() });
    }));
    renderEstoque('Technician');

    fireEvent.click(await screen.findByRole('button', { name: 'Editar Camiseta' }));
    const dialog = await screen.findByRole('dialog');
    expect(within(dialog).queryByLabelText('Preço de custo (opcional)')).not.toBeInTheDocument();
    fireEvent.click(within(dialog).getByRole('button', { name: 'Salvar' }));

    await waitFor(() => expect(body).toHaveProperty('name', 'Camiseta'));
    expect(body).not.toHaveProperty('costPrice');
  });
});

describe('EstoquePage — categorias', () => {
  it('cria e renomeia categoria', async () => {
    mockProducts([], [{ id: 'cat-1', name: 'Roupas' }]);
    const calls: string[] = [];
    server.use(
      http.post(`${BASE}/api/product-categories`, async ({ request }) => {
        calls.push(`POST ${JSON.stringify(await request.json())}`);
        return HttpResponse.json({ success: true, data: { id: 'cat-2', name: 'Acessórios' } }, { status: 201 });
      }),
      http.put(`${BASE}/api/product-categories/cat-1`, async ({ request }) => {
        calls.push(`PUT ${JSON.stringify(await request.json())}`);
        return HttpResponse.json({ success: true, data: { id: 'cat-1', name: 'Vestuário' } });
      }),
    );
    renderEstoque();

    fireEvent.click(await screen.findByRole('button', { name: /Categorias/ }));
    const dialog = await screen.findByRole('dialog');
    fireEvent.change(within(dialog).getByLabelText('Nome da nova categoria'), { target: { value: ' Acessórios ' } });
    fireEvent.click(within(dialog).getByRole('button', { name: /Criar/ }));
    await waitFor(() => expect(calls).toContain('POST {"name":"Acessórios"}'));

    fireEvent.click(within(dialog).getByRole('button', { name: 'Renomear Roupas' }));
    fireEvent.change(within(dialog).getByLabelText('Novo nome de Roupas'), { target: { value: 'Vestuário' } });
    fireEvent.click(within(dialog).getByRole('button', { name: 'Salvar nome' }));
    await waitFor(() => expect(calls).toContain('PUT {"name":"Vestuário"}'));
  });

  it('mostra na tela o 422 de categoria em uso, depois de confirmar', async () => {
    mockProducts([], [{ id: 'cat-1', name: 'Roupas' }]);
    server.use(http.delete(`${BASE}/api/product-categories/cat-1`, () =>
      HttpResponse.json({ success: false, message: 'Não é possível excluir: 3 produtos usam esta categoria.' }, { status: 422 })));
    renderEstoque('Manager');

    fireEvent.click(await screen.findByRole('button', { name: /Categorias/ }));
    const dialog = await screen.findByRole('dialog');
    fireEvent.click(within(dialog).getByRole('button', { name: 'Excluir Roupas' }));
    const confirm = await screen.findByRole('alertdialog');
    fireEvent.click(within(confirm).getByRole('button', { name: 'Excluir' }));

    expect(await within(dialog).findByRole('alert')).toHaveTextContent('Não é possível excluir: 3 produtos usam esta categoria.');
  });

  it('o técnico cria e renomeia, mas não exclui categorias', async () => {
    mockProducts([], [{ id: 'cat-1', name: 'Roupas' }]);
    renderEstoque('Technician');

    fireEvent.click(await screen.findByRole('button', { name: /Categorias/ }));
    const dialog = await screen.findByRole('dialog');
    expect(within(dialog).getByRole('button', { name: 'Renomear Roupas' })).toBeInTheDocument();
    expect(within(dialog).queryByRole('button', { name: 'Excluir Roupas' })).not.toBeInTheDocument();
  });
});
