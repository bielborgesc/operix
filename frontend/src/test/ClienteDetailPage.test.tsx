import { describe, it, expect, beforeEach } from 'vitest';
import { render, screen, waitFor, fireEvent } from '@testing-library/react';
import { MemoryRouter, Route, Routes } from 'react-router-dom';
import { QueryClient, QueryClientProvider } from '@tanstack/react-query';
import ClienteDetailPage from '@/pages/ClienteDetailPage';
import { useCompanyStore } from '@/stores/companyStore';
import { useAuthStore } from '@/stores/authStore';
import type { Company, CompanyRole } from '@/types';

function renderClientePage(id = 'cl-1') {
  const qc = new QueryClient({ defaultOptions: { queries: { retry: false } } });
  useCompanyStore.setState({
    company: { id: 'co-1', name: 'Assistência', segment: 'Assistência técnica', phone: '11999', createdAt: '2026-01-01T00:00:00Z', role: 'Owner' } as Company & { role: CompanyRole },
    companyId: 'co-1',
  });
  useAuthStore.setState({ userId: 'user-1', userName: 'João', userEmail: 'joao@test.com', accessToken: 'token', isAuthenticated: true });
  return render(
    <MemoryRouter initialEntries={[`/clientes/${id}`]}>
      <QueryClientProvider client={qc}>
        <Routes>
          <Route path="/clientes/:id" element={<ClienteDetailPage />} />
        </Routes>
      </QueryClientProvider>
    </MemoryRouter>
  );
}

beforeEach(() => {
  useCompanyStore.setState({ company: null, companyId: null });
  useAuthStore.setState({ userId: null, userName: null, userEmail: null, accessToken: null, isAuthenticated: false });
});

describe('ClienteDetailPage — exibição', () => {
  it('exibe o nome do cliente após carregar', async () => {
    renderClientePage();
    await waitFor(() => {
      expect(screen.getByText('João Silva')).toBeInTheDocument();
    });
  });

  it('exibe o telefone do cliente', async () => {
    renderClientePage();
    await waitFor(() => {
      expect(screen.getByText('(11) 99999-9999')).toBeInTheDocument();
    });
  });

  it('exibe link para voltar aos clientes', async () => {
    renderClientePage();
    await waitFor(() => {
      expect(screen.getByText('Voltar para clientes')).toBeInTheDocument();
    });
  });

  it('exibe as abas de OS e Financeiro', async () => {
    renderClientePage();
    await waitFor(() => {
      expect(screen.getByText('Ordens de Serviço')).toBeInTheDocument();
      expect(screen.getByText('Histórico financeiro')).toBeInTheDocument();
    });
  });
});

describe('ClienteDetailPage — botão Editar (Bug 1)', () => {
  it('botão Editar está presente na página', async () => {
    renderClientePage();
    await waitFor(() => {
      expect(screen.getByText('Editar')).toBeInTheDocument();
    });
  });

  it('clicar em Editar abre o modal de edição (não navega)', async () => {
    renderClientePage();
    await waitFor(() => screen.getByText('Editar'));

    fireEvent.click(screen.getByText('Editar'));

    await waitFor(() => {
      expect(screen.getByText('Editar cliente')).toBeInTheDocument();
    });
  });

  it('modal vem pré-preenchido com o nome do cliente', async () => {
    renderClientePage();
    await waitFor(() => screen.getByText('Editar'));

    fireEvent.click(screen.getByText('Editar'));

    await waitFor(() => {
      const inputs = screen.getAllByDisplayValue('João Silva');
      expect(inputs.length).toBeGreaterThanOrEqual(1);
    });
  });

  it('modal vem pré-preenchido com o telefone do cliente', async () => {
    renderClientePage();
    await waitFor(() => screen.getByText('Editar'));

    fireEvent.click(screen.getByText('Editar'));

    await waitFor(() => {
      const inputs = screen.getAllByDisplayValue('11999999999');
      expect(inputs.length).toBeGreaterThanOrEqual(1);
    });
  });

  it('botão "Salvar alterações" existe no modal', async () => {
    renderClientePage();
    await waitFor(() => screen.getByText('Editar'));

    fireEvent.click(screen.getByText('Editar'));

    await waitFor(() => {
      expect(screen.getByText('Salvar alterações')).toBeInTheDocument();
    });
  });
});
