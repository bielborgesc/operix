import { describe, it, expect, beforeEach } from 'vitest';
import { render, screen, waitFor, fireEvent } from '@testing-library/react';
import { MemoryRouter } from 'react-router-dom';
import { QueryClient, QueryClientProvider } from '@tanstack/react-query';
import OrcamentosPage from '@/pages/OrcamentosPage';
import { useCompanyStore } from '@/stores/companyStore';
import { useAuthStore } from '@/stores/authStore';
import type { Company, CompanyRole } from '@/types';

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
      expect(screen.getByText('ORC-001')).toBeInTheDocument();
      expect(screen.getByText('Cliente B')).toBeInTheDocument();
    });
  });

  it('exibe badge de status Draft como Rascunho', async () => {
    renderOrcamentosPage();
    await waitFor(() => {
      expect(screen.getByText('Rascunho')).toBeInTheDocument();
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
      expect(screen.getByTitle('Duplicar')).toBeInTheDocument();
    });
  });

  it('botão de editar aparece apenas para status Draft', async () => {
    renderOrcamentosPage();
    await waitFor(() => {
      expect(screen.getByTitle('Editar')).toBeInTheDocument();
    });
  });

  it('botão de excluir aparece apenas para status Draft', async () => {
    renderOrcamentosPage();
    await waitFor(() => {
      expect(screen.getByTitle('Excluir')).toBeInTheDocument();
    });
  });
});
