import { describe, it, expect, beforeEach } from 'vitest';
import { render, screen, waitFor, fireEvent } from '@testing-library/react';
import { MemoryRouter } from 'react-router-dom';
import { QueryClient, QueryClientProvider } from '@tanstack/react-query';
import { http, HttpResponse } from 'msw';
import FinanceiroPage from '@/pages/FinanceiroPage';
import { useCompanyStore } from '@/stores/companyStore';
import { useAuthStore } from '@/stores/authStore';
import { server } from './server';
import type { Company, CompanyRole, FinancialEntry } from '@/types';

const BASE = 'http://localhost:5239';

function makeEntry(overrides: Partial<FinancialEntry> = {}): FinancialEntry {
  return {
    id: 'fe-1',
    type: 'Receivable',
    description: 'Serviço de reparo',
    amount: 387.92,
    dueDate: '2026-05-10T00:00:00Z',
    category: 'Serviços',
    status: 'Open',
    origin: 'Manual',
    paidAmount: null,
    parentEntryId: null,
    installmentNumber: null,
    totalInstallments: null,
    createdAt: '2026-05-01T00:00:00Z',
    ...overrides,
  };
}

function renderFinanceiroPage(role: CompanyRole = 'Owner') {
  const qc = new QueryClient({ defaultOptions: { queries: { retry: false } } });
  useCompanyStore.setState({
    company: {
      id: 'co-1', name: 'Assistência', segment: 'Assistência técnica',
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
        <FinanceiroPage />
      </QueryClientProvider>
    </MemoryRouter>
  );
}

beforeEach(() => {
  useCompanyStore.setState({ company: null, companyId: null });
  useAuthStore.setState({ userId: null, userName: null, userEmail: null, accessToken: null, isAuthenticated: false });
});

// ── Basic listing ────────────────────────────────────────────────────────────

describe('FinanceiroPage — estrutura básica', () => {
  it('exibe o título da página', () => {
    renderFinanceiroPage();
    expect(screen.getByText('Financeiro')).toBeInTheDocument();
  });

  it('exibe abas Contas a Receber e Contas a Pagar', () => {
    renderFinanceiroPage();
    expect(screen.getByText('Contas a Receber')).toBeInTheDocument();
    expect(screen.getByText('Contas a Pagar')).toBeInTheDocument();
  });

  it('exibe botão de novo lançamento', () => {
    renderFinanceiroPage();
    expect(screen.getByText('Novo lançamento')).toBeInTheDocument();
  });

  it('exibe filtro de status', () => {
    renderFinanceiroPage();
    expect(screen.getByText('Todos os status')).toBeInTheDocument();
  });
});

describe('FinanceiroPage — resumo', () => {
  it('mostra os totais do período vindos do backend, não a soma da página', async () => {
    let summaryParams: URLSearchParams | undefined;
    server.use(
      http.get(`${BASE}/api/financial/summary`, ({ request }) => {
        summaryParams = new URL(request.url).searchParams;
        return HttpResponse.json({ success: true, data: { openAmount: 1500.5, receivedAmount: 200, overdueAmount: 75.25 } });
      }),
    );

    renderFinanceiroPage();

    await waitFor(() => expect(screen.getByText(/1\.500,50/)).toBeInTheDocument());
    expect(screen.getByText(/200,00/)).toBeInTheDocument();
    expect(screen.getByText(/75,25/)).toBeInTheDocument();
    expect(summaryParams?.get('type')).toBe('Receivable');
    expect(summaryParams?.get('startDate')).toMatch(/^\d{4}-\d{2}-01$/);
  });

  it('mostra traço quando o resumo falha', async () => {
    server.use(http.get(`${BASE}/api/financial/summary`, () => new HttpResponse(null, { status: 500 })));
    renderFinanceiroPage();
    await waitFor(() => expect(screen.getAllByText('—').length).toBeGreaterThanOrEqual(3));
  });
});

// ── PartiallyPaid badge ──────────────────────────────────────────────────────

describe('FinanceiroPage — badge PartiallyPaid', () => {
  it('exibe badge "Parcial" em roxo para lançamento PartiallyPaid', async () => {
    const entry = makeEntry({ status: 'PartiallyPaid', paidAmount: 100, amount: 387.92 });
    server.use(
      http.get(`${BASE}/api/financial`, () =>
        HttpResponse.json({
          success: true,
          data: { items: [entry], totalCount: 1, page: 1, pageSize: 30, totalPages: 1 },
        })
      )
    );

    renderFinanceiroPage();

    await waitFor(() => {
      expect(screen.getAllByText('Parcial')[0]).toBeInTheDocument();
    });

    // The status cell uses the purple PartiallyPaid classes
    const badge = screen.getAllByText('Parcial')[0];
    expect(badge.className).toMatch(/purple/);
  });

  it('exibe subtexto "Recebido: R$ X de R$ Y" para lançamento PartiallyPaid', async () => {
    const entry = makeEntry({ status: 'PartiallyPaid', paidAmount: 100, amount: 387.92 });
    server.use(
      http.get(`${BASE}/api/financial`, () =>
        HttpResponse.json({
          success: true,
          data: { items: [entry], totalCount: 1, page: 1, pageSize: 30, totalPages: 1 },
        })
      )
    );

    renderFinanceiroPage();

    await waitFor(() => {
      expect(screen.getAllByText(/Recebido:/)[0]).toBeInTheDocument();
    });
  });
});

// ── Installment badge X/Y ────────────────────────────────────────────────────

describe('FinanceiroPage — badge de parcelas', () => {
  it('exibe badge "1/3" para lançamento com installmentNumber=1 e totalInstallments=3', async () => {
    const entry = makeEntry({ installmentNumber: 1, totalInstallments: 3 });
    server.use(
      http.get(`${BASE}/api/financial`, () =>
        HttpResponse.json({
          success: true,
          data: { items: [entry], totalCount: 1, page: 1, pageSize: 30, totalPages: 1 },
        })
      )
    );

    renderFinanceiroPage();

    await waitFor(() => {
      expect(screen.getAllByText('1/3')[0]).toBeInTheDocument();
    });
  });

  it('não exibe badge de parcela quando installmentNumber é null', async () => {
    const entry = makeEntry({ installmentNumber: null, totalInstallments: null });
    server.use(
      http.get(`${BASE}/api/financial`, () =>
        HttpResponse.json({
          success: true,
          data: { items: [entry], totalCount: 1, page: 1, pageSize: 30, totalPages: 1 },
        })
      )
    );

    renderFinanceiroPage();

    await waitFor(() => {
      expect(screen.getAllByText('Serviço de reparo')[0]).toBeInTheDocument();
    });

    // No "N/M" text should appear
    expect(screen.queryByText(/^\d+\/\d+$/)).not.toBeInTheDocument();
  });
});

// ── Partial payment modal ──────────────────────────────────────────────────

describe('FinanceiroPage — modal de pagamento', () => {
  it('abre o modal ao clicar em "Marcar como recebido"', async () => {
    const entry = makeEntry({ status: 'Open' });
    server.use(
      http.get(`${BASE}/api/financial`, () =>
        HttpResponse.json({
          success: true,
          data: { items: [entry], totalCount: 1, page: 1, pageSize: 30, totalPages: 1 },
        })
      )
    );

    renderFinanceiroPage();

    await waitFor(() => {
      expect(screen.getAllByTitle(/^Marcar como recebido/)[0]).toBeInTheDocument();
    });

    fireEvent.click(screen.getAllByTitle(/^Marcar como recebido/)[0]);

    await waitFor(() => {
      expect(screen.getByText('Registrar recebimento')).toBeInTheDocument();
    });
  });

  it('pré-preenche o modal com o valor total do lançamento em pt-BR', async () => {
    const entry = makeEntry({ status: 'Open', amount: 387.92 });
    server.use(
      http.get(`${BASE}/api/financial`, () =>
        HttpResponse.json({
          success: true,
          data: { items: [entry], totalCount: 1, page: 1, pageSize: 30, totalPages: 1 },
        })
      )
    );

    renderFinanceiroPage();

    await waitFor(() => {
      expect(screen.getAllByTitle(/^Marcar como recebido/)[0]).toBeInTheDocument();
    });

    fireEvent.click(screen.getAllByTitle(/^Marcar como recebido/)[0]);

    await waitFor(() => {
      const input = screen.getByPlaceholderText('0,00') as HTMLInputElement;
      // Prefilled value contains "387" and "92" (pt-BR format "387,92")
      expect(input.value).toContain('387');
      expect(input.value).toContain('92');
    });
  });

  it('exibe aviso de saldo quando valor digitado < total', async () => {
    const entry = makeEntry({ status: 'Open', amount: 387.92 });
    server.use(
      http.get(`${BASE}/api/financial`, () =>
        HttpResponse.json({
          success: true,
          data: { items: [entry], totalCount: 1, page: 1, pageSize: 30, totalPages: 1 },
        })
      )
    );

    renderFinanceiroPage();

    await waitFor(() => {
      expect(screen.getAllByTitle(/^Marcar como recebido/)[0]).toBeInTheDocument();
    });

    fireEvent.click(screen.getAllByTitle(/^Marcar como recebido/)[0]);

    await waitFor(() => {
      expect(screen.getByPlaceholderText('0,00')).toBeInTheDocument();
    });

    // Type a partial amount
    const input = screen.getByPlaceholderText('0,00');
    fireEvent.change(input, { target: { value: '100,00' } });

    await waitFor(() => {
      expect(screen.getByText(/saldo restante/i)).toBeInTheDocument();
    });
  });

  it('não exibe botão de pagar para lançamento já Paid', async () => {
    const entry = makeEntry({ status: 'Paid' });
    server.use(
      http.get(`${BASE}/api/financial`, () =>
        HttpResponse.json({
          success: true,
          data: { items: [entry], totalCount: 1, page: 1, pageSize: 30, totalPages: 1 },
        })
      )
    );

    renderFinanceiroPage();

    await waitFor(() => {
      expect(screen.getAllByText('Serviço de reparo')[0]).toBeInTheDocument();
    });

    expect(screen.queryAllByTitle(/^Marcar como recebido/)).toHaveLength(0);
  });
});

describe('FinanceiroPage — busca', () => {
  it('envia o texto buscado para a lista e para os totais', async () => {
    const searched: (string | null)[] = [];
    server.use(
      http.get('http://localhost:5239/api/financial', ({ request }) => {
        searched.push(new URL(request.url).searchParams.get('search'));
        return HttpResponse.json({ success: true, data: { items: [], totalCount: 0, page: 1, pageSize: 30, totalPages: 0 } });
      }),
    );
    renderFinanceiroPage();
    fireEvent.change(screen.getByRole('searchbox', { name: 'Buscar lançamentos' }), { target: { value: 'aluguel' } });

    await waitFor(() => expect(searched).toContain('aluguel'), { timeout: 2000 });
    expect(await screen.findByText('Nenhum lançamento encontrado para "aluguel".')).toBeInTheDocument();
  });
});

// ── Cancelled (receivable of a cancelled sale) ───────────────────────────────

describe('FinanceiroPage — lançamento cancelado', () => {
  it('mostra "Cancelado" neutro, a origem "Venda" e nenhuma ação', async () => {
    const entry = makeEntry({ status: 'Cancelled', origin: 'Sale', description: 'Venda VD-0001' });
    server.use(
      http.get(`${BASE}/api/financial`, () =>
        HttpResponse.json({ success: true, data: { items: [entry], totalCount: 1, page: 1, pageSize: 30, totalPages: 1 } })),
    );

    renderFinanceiroPage();

    const badge = (await screen.findAllByText('Cancelado'))[0];
    expect(badge.className).toMatch(/muted/);
    expect(screen.getAllByText('Venda').length).toBeGreaterThan(0);
    expect(screen.queryAllByTitle(/^Marcar como recebido/)).toHaveLength(0);
    expect(screen.queryAllByTitle(/^Editar/)).toHaveLength(0);
    expect(screen.queryAllByTitle(/^Excluir/)).toHaveLength(0);
  });
});
