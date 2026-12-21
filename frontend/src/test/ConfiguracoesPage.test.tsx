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
    fireEvent.click(screen.getByRole('tab', { name: 'Minha conta' }));

    await waitFor(() => expect(screen.getByLabelText('Telefone')).toHaveValue('11 98888-7777'));
    fireEvent.change(screen.getByLabelText('Nome completo'), { target: { value: 'João Pedro' } });
    fireEvent.click(screen.getByRole('button', { name: 'Salvar' }));

    await waitFor(() => expect(sent).toEqual({ name: 'João Pedro', phone: '11 98888-7777' }));
    await waitFor(() => expect(useAuthStore.getState().userName).toBe('João Pedro'));
  });

  it('não oferece mais a exclusão de conta que não existia', () => {
    renderPage();
    fireEvent.click(screen.getByRole('tab', { name: 'Minha conta' }));
    expect(screen.queryByText('Excluir minha conta')).not.toBeInTheDocument();
  });
});

describe('ConfiguracoesPage — Membros', () => {
  it('mostra erro com opção de tentar de novo quando a lista falha', async () => {
    server.use(http.get(`${BASE}/api/companies/co-1/members`, () => new HttpResponse(null, { status: 403 })));
    renderPage();
    fireEvent.click(screen.getByRole('tab', { name: 'Membros' }));

    expect(await screen.findByText('Não foi possível carregar os membros.')).toBeInTheDocument();
    expect(screen.getByText('Você não tem acesso a esta empresa ou a esta ação.')).toBeInTheDocument();
    expect(screen.getByRole('button', { name: 'Tentar novamente' })).toBeInTheDocument();
  });
});

describe('ConfiguracoesPage — convites', () => {
  const pendingInvite = { id: 'm-2', userId: null, userName: '', userEmail: 'ana@example.com', role: 'Technician', status: 'Invited', createdAt: '2026-12-01T00:00:00' };
  const owner = { id: 'm-1', userId: 'user-1', userName: 'João', userEmail: 'joao@example.com', role: 'Owner', status: 'Active', createdAt: '2026-01-01T00:00:00' };

  it('mostra convite pendente pelo e-mail e gera um novo link', async () => {
    let regenerated = false;
    server.use(
      http.get(`${BASE}/api/companies/co-1/members`, () => HttpResponse.json({ success: true, data: [owner, pendingInvite] })),
      http.post(`${BASE}/api/companies/co-1/members/m-2/invite-link`, () => {
        regenerated = true;
        return HttpResponse.json({ success: true, data: { inviteLink: 'http://localhost:8080/invite?token=novo' } });
      }),
    );
    renderPage();
    fireEvent.click(screen.getByRole('tab', { name: 'Membros' }));

    expect(await screen.findByText('Ainda não aceitou o convite')).toBeInTheDocument();
    expect(screen.getByText('Pendente')).toBeInTheDocument();
    fireEvent.click(screen.getByRole('button', { name: 'Copiar novo link de convite para ana@example.com' }));

    expect(await screen.findByText('Novo link de convite')).toBeInTheDocument();
    expect(regenerated).toBe(true);
    expect(screen.getByLabelText('Link do convite para ana@example.com')).toHaveValue('http://localhost:8080/invite?token=novo');
    expect(screen.getByRole('button', { name: 'Copiar link' })).toBeInTheDocument();
  });

  it('mostra o link depois de criar o convite e não oferece o cargo Proprietário', async () => {
    let sent: unknown;
    let invitesSent = 0;
    server.use(
      http.get(`${BASE}/api/companies/co-1/members`, () => HttpResponse.json({ success: true, data: [owner] })),
      http.post(`${BASE}/api/companies/co-1/members/invite`, async ({ request }) => {
        sent = await request.json();
        invitesSent += 1;
        return HttpResponse.json({ success: true, message: 'Convite criado.', data: { inviteLink: 'http://localhost:8080/invite?token=abc' } });
      }),
    );
    renderPage();
    fireEvent.click(screen.getByRole('tab', { name: 'Membros' }));
    fireEvent.click(await screen.findByRole('button', { name: /Convidar membro/ }));

    fireEvent.click(screen.getByRole('combobox', { name: 'Cargo' }));
    expect(await screen.findByRole('option', { name: 'Sócio' })).toBeInTheDocument();
    expect(screen.queryByRole('option', { name: 'Proprietário' })).not.toBeInTheDocument();
    fireEvent.click(screen.getByRole('option', { name: 'Gerente' }));

    fireEvent.change(screen.getByLabelText('E-mail'), { target: { value: ' Ana@Example.com ' } });
    // A fast double click must send a single invite.
    const inviteButton = screen.getByRole('button', { name: 'Convidar' });
    fireEvent.click(inviteButton);
    fireEvent.click(inviteButton);

    expect(await screen.findByText('Convite criado')).toBeInTheDocument();
    expect(sent).toEqual({ email: 'ana@example.com', role: 'Manager' });
    expect(invitesSent).toBe(1);
    expect(screen.getByLabelText('Link do convite para ana@example.com')).toHaveValue('http://localhost:8080/invite?token=abc');
    expect(screen.getByText(/envio de convites por e-mail ainda não está configurado/)).toBeInTheDocument();
  });
});
