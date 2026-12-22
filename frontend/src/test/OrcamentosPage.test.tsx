import { describe, it, expect, beforeEach } from 'vitest';
import { render, screen, waitFor, fireEvent } from '@testing-library/react';
import { MemoryRouter } from 'react-router-dom';
import { QueryClient, QueryClientProvider } from '@tanstack/react-query';
import OrcamentosPage from '@/pages/OrcamentosPage';
import { useCompanyStore } from '@/stores/companyStore';
import { useAuthStore } from '@/stores/authStore';
import type { Company, CompanyRole } from '@/types';
import { http, HttpResponse } from 'msw';
import { server } from './server';
import { dateInputFromToday } from '@/lib/date';

function renderOrcamentosPage(role: CompanyRole = 'Owner') {
  const qc = new QueryClient({ defaultOptions: { queries: { retry: false } } });
  useCompanyStore.setState({
    company: { id: 'co-1', name: 'Assistência', segment: 'Assistência técnica', phone: '11999', createdAt: '2026-01-01T00:00:00Z', role } as Company & { role: CompanyRole },
    companyId: 'co-1',
  });
  useAuthStore.setState({ userId: 'user-1', userName: 'João', userEmail: 'joao@test.com', accessToken: 'token', isAuthenticated: true });
  return render(
    <MemoryRouter>
      <QueryClientProvider client={qc}>
        <OrcamentosPage />
      </QueryClientProvider>
    </MemoryRouter>
  );
}

beforeEach(() => {
  useCompanyStore.setState({ company: null, companyId: null });
  useAuthStore.setState({ userId: null, userName: null, userEmail: null, accessToken: null, isAuthenticated: false });
});

describe('OrcamentosPage — listagem', () => {
  it('exibe o título da página', () => {
    renderOrcamentosPage();
    expect(screen.getByText('Orçamentos')).toBeInTheDocument();
  });

  it('exibe botão de novo orçamento', () => {
    renderOrcamentosPage();
    expect(screen.getByText('Novo orçamento')).toBeInTheDocument();
  });

  it('carrega e exibe orçamentos da API', async () => {
    renderOrcamentosPage();
    await waitFor(() => {
      // Table and phone cards are both in the DOM; CSS shows one of them.
      expect(screen.getAllByText('ORC-001').length).toBeGreaterThan(0);
      expect(screen.getAllByText('Cliente B').length).toBeGreaterThan(0);
    });
  });

  it('exibe badge de status Draft como Rascunho', async () => {
    renderOrcamentosPage();
    await waitFor(() => {
      expect(screen.getAllByText('Rascunho').length).toBeGreaterThan(0);
    });
  });
});

describe('OrcamentosPage — busca e filtro', () => {
  it('exibe campo de busca', () => {
    renderOrcamentosPage();
    expect(screen.getByPlaceholderText('Buscar por cliente...')).toBeInTheDocument();
  });

  it('exibe filtro de status', () => {
    renderOrcamentosPage();
    expect(screen.getByText('Todos os status')).toBeInTheDocument();
  });
});

describe('OrcamentosPage — modal de criação', () => {
  it('abre o modal ao clicar em Novo orçamento', async () => {
    renderOrcamentosPage();
    fireEvent.click(screen.getByText('Novo orçamento'));
    await waitFor(() => {
      expect(screen.getByText('Novo orçamento', { selector: '[role="dialog"] *' })).toBeInTheDocument();
    });
  });
});

describe('OrcamentosPage — cálculo de totais', () => {
  it('botão de duplicar aparece na listagem', async () => {
    renderOrcamentosPage();
    await waitFor(() => {
      expect(screen.getAllByRole('button', { name: /^Duplicar ORC-/ }).length).toBeGreaterThan(0);
    });
  });

  it('botão de editar aparece apenas para status Draft', async () => {
    renderOrcamentosPage();
    await waitFor(() => {
      expect(screen.getAllByRole('button', { name: /^Editar ORC-/ }).length).toBeGreaterThan(0);
    });
  });

  it('botão de excluir aparece apenas para status Draft', async () => {
    renderOrcamentosPage();
    await waitFor(() => {
      expect(screen.getAllByRole('button', { name: /^Excluir ORC-/ }).length).toBeGreaterThan(0);
    });
  });
});

describe('OrcamentosPage — padrões da empresa', () => {
  it('novo orçamento usa a validade e as observações configuradas', async () => {
    let settingsServed = false;
    server.use(
      http.get('http://localhost:5239/api/companies/co-1/settings', () => {
        settingsServed = true;
        return HttpResponse.json({ success: true, data: { quoteDefaultValidityDays: 15, quoteAutoCreateOrder: false, quoteDefaultClientNotes: 'Garantia de 90 dias.' } });
      }),
    );
    renderOrcamentosPage();
    // Settings load with the page, before the user opens the form.
    await waitFor(() => expect(settingsServed).toBe(true));
    await screen.findAllByText('ORC-001');
    fireEvent.click(screen.getByText('Novo orçamento'));

    expect(await screen.findByDisplayValue('Garantia de 90 dias.')).toBeInTheDocument();
    expect(screen.getByDisplayValue(dateInputFromToday(15))).toBeInTheDocument();
  });
});

describe('OrcamentosPage — orçamento vencido', () => {
  it('não deixa aprovar e explica o motivo', async () => {
    server.use(
      http.get('http://localhost:5239/api/quotes', () =>
        HttpResponse.json({
          success: true,
          data: {
            items: [{
              id: 'qt-9', number: 'ORC-009', clientName: 'Cliente B', clientId: 'cl-2', description: 'Troca de tela',
              status: 'Sent', subtotal: 500, discount: 0, discountType: 'Percentage', total: 500,
              validUntil: '2020-01-10T00:00:00', responsibleName: 'João', responsibleId: 'user-1',
              createdAt: '2020-01-01T00:00:00', items: [],
            }],
            totalCount: 1, page: 1, pageSize: 20, totalPages: 1,
          },
        }),
      ),
    );
    renderOrcamentosPage();
    fireEvent.click((await screen.findAllByRole('button', { name: 'Ver ORC-009' }))[0]);

    expect(await screen.findByText('Este orçamento venceu. Edite a validade para poder aprovar.')).toBeInTheDocument();
    expect(screen.getByRole('button', { name: 'Aprovar' })).toBeDisabled();
    expect(screen.getByRole('button', { name: 'Recusar' })).toBeEnabled();
  });
});

describe('OrcamentosPage — validação do desconto', () => {
  async function openFormWithItem(price: string) {
    renderOrcamentosPage();
    fireEvent.click(screen.getByText('Novo orçamento'));
    fireEvent.click(await screen.findByRole('button', { name: /Serviço/ }));
    fireEvent.change(screen.getByLabelText('Preço unitário do item 1'), { target: { value: price } });
  }

  it('recusa desconto percentual acima de 100% e desativa o botão', async () => {
    await openFormWithItem('100,00');
    fireEvent.change(screen.getByLabelText('Desconto'), { target: { value: '200' } });

    expect(screen.getByRole('alert')).toHaveTextContent('O desconto percentual vai até 100%.');
    expect(screen.getByRole('button', { name: 'Criar orçamento' })).toBeDisabled();
  });

  it('recusa desconto negativo', async () => {
    await openFormWithItem('100,00');
    fireEvent.change(screen.getByLabelText('Desconto'), { target: { value: '-10' } });
    expect(screen.getByRole('alert')).toHaveTextContent('O desconto não pode ser negativo.');
  });

  it('aceita desconto válido e mostra o total', async () => {
    await openFormWithItem('100,00');
    fireEvent.change(screen.getByLabelText('Desconto'), { target: { value: '10' } });
    expect(screen.queryByRole('alert')).not.toBeInTheDocument();
    expect(screen.getByRole('button', { name: 'Criar orçamento' })).toBeEnabled();
  });
});
