import { describe, it, expect, beforeEach } from 'vitest';
import { render, screen, waitFor, fireEvent } from '@testing-library/react';
import { MemoryRouter } from 'react-router-dom';
import { QueryClient, QueryClientProvider } from '@tanstack/react-query';
import OrdensPage from '@/pages/OrdensPage';
import { useCompanyStore } from '@/stores/companyStore';
import { useAuthStore } from '@/stores/authStore';
import type { Company, CompanyRole } from '@/types';
import { http, HttpResponse } from 'msw';
import { server } from './server';

function renderOrdensPage(role: CompanyRole = 'Owner') {
  const qc = new QueryClient({ defaultOptions: { queries: { retry: false } } });
  useCompanyStore.setState({
    company: { id: 'co-1', name: 'Assistência', segment: 'Assistência técnica', phone: '11999', createdAt: '2026-01-01T00:00:00Z', role } as Company & { role: CompanyRole },
    companyId: 'co-1',
  });
  useAuthStore.setState({ userId: 'user-1', userName: 'João', userEmail: 'joao@test.com', accessToken: 'token', isAuthenticated: true });
  return render(
    <MemoryRouter>
      <QueryClientProvider client={qc}>
        <OrdensPage />
      </QueryClientProvider>
    </MemoryRouter>
  );
}

beforeEach(() => {
  useCompanyStore.setState({ company: null, companyId: null });
  useAuthStore.setState({ userId: null, userName: null, userEmail: null, accessToken: null, isAuthenticated: false });
});

describe('OrdensPage — listagem', () => {
  it('exibe o título da página', () => {
    renderOrdensPage();
    expect(screen.getByText('Ordens de Serviço')).toBeInTheDocument();
  });

  it('exibe botão de nova OS', () => {
    renderOrdensPage();
    expect(screen.getByText('Nova OS')).toBeInTheDocument();
  });

  it('carrega e exibe a lista de OS da API', async () => {
    renderOrdensPage();
    await waitFor(() => {
      // Table and phone cards are both in the DOM; CSS shows one of them.
      expect(screen.getAllByText('OS-001').length).toBeGreaterThan(0);
      expect(screen.getAllByText('Cliente A').length).toBeGreaterThan(0);
    });
  });

  it('exibe badge de status correto', async () => {
    renderOrdensPage();
    await waitFor(() => {
      expect(screen.getAllByText('Aberta').length).toBeGreaterThan(0);
    });
  });
});

describe('OrdensPage — busca', () => {
  it('exibe campo de busca', () => {
    renderOrdensPage();
    expect(screen.getByPlaceholderText('Buscar por cliente ou descrição...')).toBeInTheDocument();
  });

  it('atualiza o campo de busca ao digitar', () => {
    renderOrdensPage();
    const input = screen.getByPlaceholderText('Buscar por cliente ou descrição...') as HTMLInputElement;
    fireEvent.change(input, { target: { value: 'reparo' } });
    expect(input.value).toBe('reparo');
  });
});

describe('OrdensPage — modal de criação', () => {
  it('abre o modal ao clicar em Nova OS', async () => {
    renderOrdensPage();
    fireEvent.click(screen.getByText('Nova OS'));
    await waitFor(() => {
      expect(screen.getByText('Nova Ordem de Serviço')).toBeInTheDocument();
    });
  });
});

describe('OrdensPage — valores em pt-BR', () => {
  it('envia o preço digitado com vírgula e milhar sem perder centavos', async () => {
    let sentBody: { services: Array<{ name: string; price: number }> } | undefined;
    server.use(
      http.put('http://localhost:5239/api/service-orders/:id', async ({ request }) => {
        sentBody = (await request.json()) as typeof sentBody;
        return HttpResponse.json({ success: true, data: {} });
      }),
    );

    renderOrdensPage();
    fireEvent.click((await screen.findAllByRole('button', { name: 'Editar OS-001' }))[0]);
    fireEvent.click(await screen.findByRole('button', { name: 'Adicionar serviço' }));
    fireEvent.change(screen.getByPlaceholderText('Nome do serviço'), { target: { value: 'Troca de tela' } });
    fireEvent.change(screen.getByLabelText('Preço do serviço'), { target: { value: '1.500,50' } });
    fireEvent.click(screen.getByText('Salvar alterações'));

    await waitFor(() => expect(sentBody?.services).toEqual([{ name: 'Troca de tela', price: 1500.5 }]));
  });
});

describe('OrdensPage — permissões', () => {
  it('exibe botão de excluir para Owner', async () => {
    renderOrdensPage('Owner');
    await waitFor(() => {
      expect(screen.getAllByRole('button', { name: 'Excluir OS-001' }).length).toBeGreaterThan(0);
    });
  });

  it('não exibe botão de excluir para Technician', async () => {
    renderOrdensPage('Technician');
    await waitFor(() => {
      expect(screen.queryAllByRole('button', { name: /Excluir/ })).toHaveLength(0);
    });
  });
});

describe('OrdensPage — mudança de status', () => {
  it('pede confirmação antes de cancelar e usa verbos nos botões', async () => {
    let statusCalls = 0;
    server.use(
      http.patch('http://localhost:5239/api/service-orders/:id/status', () => {
        statusCalls += 1;
        return HttpResponse.json({ success: true, data: {} });
      }),
    );
    renderOrdensPage();
    fireEvent.click((await screen.findAllByRole('button', { name: 'Ver OS-001' }))[0]);

    expect(await screen.findByRole('button', { name: 'Iniciar' })).toBeInTheDocument();
    fireEvent.click(screen.getByRole('button', { name: 'Cancelar OS' }));

    expect(await screen.findByText('Cancelar a OS?')).toBeInTheDocument();
    expect(statusCalls).toBe(0);
    fireEvent.click(screen.getByRole('button', { name: 'Voltar' }));
    await waitFor(() => expect(screen.queryByText('Cancelar a OS?')).not.toBeInTheDocument());
    expect(statusCalls).toBe(0);
  });
});

describe('OrdensPage — desconto', () => {
  it('mostra o desconto vindo do orçamento no detalhe da OS', async () => {
    renderOrdensPage();
    fireEvent.click((await screen.findAllByRole('button', { name: 'Ver OS-001' }))[0]);
    expect(await screen.findByText('Desconto')).toBeInTheDocument();
    expect(screen.getByText(/− R\$\s50,00/)).toBeInTheDocument();
  });
});
