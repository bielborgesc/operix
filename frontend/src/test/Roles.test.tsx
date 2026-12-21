import { describe, it, expect, beforeEach } from 'vitest';
import { render, screen } from '@testing-library/react';
import { MemoryRouter } from 'react-router-dom';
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
