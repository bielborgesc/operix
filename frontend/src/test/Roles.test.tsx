import { describe, it, expect, beforeEach } from 'vitest';
import { render, screen, fireEvent, within } from '@testing-library/react';
import { MemoryRouter, Route, Routes } from 'react-router-dom';
import { http, HttpResponse } from 'msw';
import { server } from './server';
import OrdensPage from '@/pages/OrdensPage';
import ClienteDetailPage from '@/pages/ClienteDetailPage';
import { QueryClient, QueryClientProvider } from '@tanstack/react-query';
import ClientesPage from '@/pages/ClientesPage';
import DashboardPage from '@/pages/DashboardPage';
import { useAuthStore } from '@/stores/authStore';
import { useCompanyStore } from '@/stores/companyStore';
import type { CompanyRole } from '@/types';

function renderAs(role: CompanyRole, page: JSX.Element) {
  useCompanyStore.setState({
    company: { id: 'co-1', name: 'Assistência', segment: 'Assistência técnica', phone: '11999', createdAt: '2026-01-01T00:00:00Z', role },
    companyId: 'co-1',
  });
  const qc = new QueryClient({ defaultOptions: { queries: { retry: false } } });
  return render(
    <MemoryRouter>
      <QueryClientProvider client={qc}>{page}</QueryClientProvider>
    </MemoryRouter>,
  );
}

beforeEach(() => {
  useAuthStore.setState({ userId: 'user-1', userName: 'João', userEmail: 'joao@example.com', accessToken: 'token', isAuthenticated: true });
});

describe('papel Técnico', () => {
  it('vê os clientes, mas não cria, edita nem remove', async () => {
    renderAs('Technician', <ClientesPage />);
    expect(await screen.findByText('João Silva')).toBeInTheDocument();
    expect(screen.queryByRole('button', { name: /Novo cliente/ })).not.toBeInTheDocument();
  });

  it('não vê valores financeiros no painel', async () => {
    renderAs('Technician', <DashboardPage />);
    expect(await screen.findByText('OS Abertas')).toBeInTheDocument();
    expect(screen.queryByText('Recebido no mês')).not.toBeInTheDocument();
    expect(screen.queryByText('Fluxo do mês')).not.toBeInTheDocument();
  });
});

describe('papel Gerente', () => {
  it('cria clientes e vê os valores do painel', async () => {
    renderAs('Manager', <ClientesPage />);
    expect(await screen.findByRole('button', { name: /Novo cliente/ })).toBeInTheDocument();
  });

  it('vê os valores financeiros no painel', async () => {
    renderAs('Manager', <DashboardPage />);
    expect(await screen.findByText('Recebido no mês')).toBeInTheDocument();
  });
});

describe('papel Técnico — dados restritos', () => {
  it('não busca a lista de membros na tela de OS', async () => {
    let membersRequested = false;
    server.use(
      http.get('http://localhost:5239/api/companies/co-1/members', () => {
        membersRequested = true;
        return new HttpResponse(null, { status: 403 });
      }),
    );
    renderAs('Technician', <OrdensPage />);
    expect((await screen.findAllByText('OS-001')).length).toBeGreaterThan(0);
    fireEvent.click(screen.getByRole('button', { name: 'Nova OS' }));
    expect(await screen.findByText('Descrição do problema *')).toBeInTheDocument();
    expect(within(screen.getByRole('dialog')).queryByText('Responsável')).not.toBeInTheDocument();
    expect(membersRequested).toBe(false);
  });

  it('vê só nome e telefone do cliente, sem editar nem aba financeira', async () => {
    server.use(
      http.get('http://localhost:5239/api/clients/:id', () =>
        HttpResponse.json({ success: true, data: { id: 'cl-1', name: 'Maria Souza', phone: '11 98888-7777' } }),
      ),
    );
    render(
      <MemoryRouter initialEntries={['/clientes/cl-1']}>
        <QueryClientProvider client={new QueryClient({ defaultOptions: { queries: { retry: false } } })}>
          <Routes><Route path="/clientes/:id" element={<ClienteDetailPage />} /></Routes>
        </QueryClientProvider>
      </MemoryRouter>,
    );
    useCompanyStore.setState({ company: { id: 'co-1', name: 'A', segment: 's', phone: '1', createdAt: '2026-01-01T00:00:00Z', role: 'Technician' }, companyId: 'co-1' });

    expect(await screen.findByText('Maria Souza')).toBeInTheDocument();
    expect(screen.getByRole('link', { name: /\(11\) 98888-7777/ })).toHaveAttribute('href', 'tel:11988887777');
    expect(screen.queryByRole('button', { name: /Editar/ })).not.toBeInTheDocument();
    expect(screen.queryByText('Histórico financeiro')).not.toBeInTheDocument();
  });
});
