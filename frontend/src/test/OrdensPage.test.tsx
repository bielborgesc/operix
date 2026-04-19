import { describe, it, expect, beforeEach } from 'vitest';
import { render, screen, waitFor, fireEvent } from '@testing-library/react';
import { MemoryRouter } from 'react-router-dom';
import { QueryClient, QueryClientProvider } from '@tanstack/react-query';
import OrdensPage from '@/pages/OrdensPage';
import { useCompanyStore } from '@/stores/companyStore';
import { useAuthStore } from '@/stores/authStore';
import type { Company, CompanyRole } from '@/types';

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
      expect(screen.getByText('OS-001')).toBeInTheDocument();
      expect(screen.getByText('Cliente A')).toBeInTheDocument();
    });
  });

  it('exibe badge de status correto', async () => {
    renderOrdensPage();
    await waitFor(() => {
      expect(screen.getByText('Aberta')).toBeInTheDocument();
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

describe('OrdensPage — permissões', () => {
  it('exibe botão de excluir para Owner', async () => {
    renderOrdensPage('Owner');
    await waitFor(() => {
      expect(screen.getByTitle('Excluir')).toBeInTheDocument();
    });
  });

  it('não exibe botão de excluir para Technician', async () => {
    renderOrdensPage('Technician');
    await waitFor(() => {
      expect(screen.queryByTitle('Excluir')).not.toBeInTheDocument();
    });
  });
});
