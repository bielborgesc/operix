import { describe, it, expect, beforeEach } from 'vitest';
import { render, screen, fireEvent, waitFor } from '@testing-library/react';
import { MemoryRouter } from 'react-router-dom';
import { QueryClient, QueryClientProvider } from '@tanstack/react-query';
import { http, HttpResponse } from 'msw';
import ConfiguracoesPage from '@/pages/ConfiguracoesPage';
import { AppProvider } from '@/lib/app-context';
import { useAuthStore } from '@/stores/authStore';
import { useCompanyStore } from '@/stores/companyStore';
import { server } from './server';

const BASE = 'http://localhost:5239';

function renderPage() {
  const qc = new QueryClient({ defaultOptions: { queries: { retry: false } } });
  return render(
    <MemoryRouter>
      <QueryClientProvider client={qc}>
        <AppProvider>
          <ConfiguracoesPage />
        </AppProvider>
      </QueryClientProvider>
    </MemoryRouter>,
  );
}

beforeEach(() => {
  useAuthStore.setState({ userId: 'user-1', userName: 'João', userEmail: 'joao@example.com', accessToken: 'token', isAuthenticated: true });
  useCompanyStore.setState({
    company: { id: 'co-1', name: 'Assistência do João', segment: 'Assistência técnica', phone: '11999999999', createdAt: '2026-01-01T00:00:00Z', role: 'Owner' },
    companyId: 'co-1',
  });
});

describe('ConfiguracoesPage — Minha conta', () => {
  it('carrega o telefone salvo e o mantém ao salvar; atualiza o nome no topo', async () => {
    let sent: unknown;
    server.use(
      http.get(`${BASE}/api/users/me`, () =>
        HttpResponse.json({ success: true, data: { id: 'user-1', name: 'João', email: 'joao@example.com', phone: '11 98888-7777', createdAt: '2026-01-01T00:00:00' } }),
      ),
      http.put(`${BASE}/api/users/me`, async ({ request }) => {
        sent = await request.json();
        return HttpResponse.json({ success: true, data: {} });
      }),
    );
    renderPage();
    fireEvent.click(screen.getByRole('button', { name: 'Minha conta' }));

    await waitFor(() => expect(screen.getByLabelText('Telefone')).toHaveValue('11 98888-7777'));
    fireEvent.change(screen.getByLabelText('Nome completo'), { target: { value: 'João Pedro' } });
    fireEvent.click(screen.getByRole('button', { name: 'Salvar' }));

    await waitFor(() => expect(sent).toEqual({ name: 'João Pedro', phone: '11 98888-7777' }));
    await waitFor(() => expect(useAuthStore.getState().userName).toBe('João Pedro'));
  });

  it('não oferece mais a exclusão de conta que não existia', () => {
    renderPage();
    fireEvent.click(screen.getByRole('button', { name: 'Minha conta' }));
    expect(screen.queryByText('Excluir minha conta')).not.toBeInTheDocument();
  });
});

describe('ConfiguracoesPage — Membros', () => {
  it('mostra erro com opção de tentar de novo quando a lista falha', async () => {
    server.use(http.get(`${BASE}/api/companies/co-1/members`, () => new HttpResponse(null, { status: 403 })));
    renderPage();
    fireEvent.click(screen.getByRole('button', { name: 'Membros' }));

    expect(await screen.findByText('Não foi possível carregar os membros.')).toBeInTheDocument();
    expect(screen.getByText('Você não tem acesso a esta empresa ou a esta ação.')).toBeInTheDocument();
    expect(screen.getByRole('button', { name: 'Tentar novamente' })).toBeInTheDocument();
  });
});
