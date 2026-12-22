import { describe, it, expect, beforeEach } from 'vitest';
import { render, screen, fireEvent, waitFor } from '@testing-library/react';
import { MemoryRouter, Route, Routes } from 'react-router-dom';
import { http, HttpResponse } from 'msw';
import ResetPasswordPage from '@/pages/ResetPasswordPage';
import AcceptInvitePage from '@/pages/AcceptInvitePage';
import { AppProvider } from '@/lib/app-context';
import { useAuthStore } from '@/stores/authStore';
import { useCompanyStore } from '@/stores/companyStore';
import { server } from './server';
import { PASSWORD_HINT, PASSWORD_MIN_LENGTH } from '@/lib/password';

const BASE = 'http://localhost:5239';

function renderAt(path: string, page: React.ReactNode) {
  return render(
    <MemoryRouter initialEntries={[path]}>
      <AppProvider>
        <Routes>
          <Route path="/reset-password" element={page} />
          <Route path="/invite" element={page} />
          <Route path="/login" element={<p>tela de login</p>} />
          <Route path="/dashboard" element={<p>painel</p>} />
        </Routes>
      </AppProvider>
    </MemoryRouter>,
  );
}

function signIn() {
  useAuthStore.setState({ userId: 'user-1', userName: 'João', userEmail: 'joao@example.com', accessToken: 'token', isAuthenticated: true });
}

beforeEach(() => {
  useAuthStore.setState({ userId: null, userName: null, userEmail: null, accessToken: null, isAuthenticated: false });
  useCompanyStore.setState({ company: null, companyId: null });
});

describe('ResetPasswordPage', () => {
  it('avisa quando o link não tem token', () => {
    renderAt('/reset-password', <ResetPasswordPage />);
    expect(screen.getByText('Link inválido')).toBeInTheDocument();
  });

  it('envia o token do link com a nova senha e volta ao login', async () => {
    let body: unknown;
    server.use(http.post(`${BASE}/api/auth/reset-password`, async ({ request }) => {
      body = await request.json();
      return HttpResponse.json({ success: true });
    }));

    renderAt('/reset-password?token=abc123', <ResetPasswordPage />);
    fireEvent.change(screen.getByLabelText('Nova senha'), { target: { value: 'novaSenha1' } });
    fireEvent.change(screen.getByLabelText('Confirmar nova senha'), { target: { value: 'novaSenha1' } });
    fireEvent.click(screen.getByRole('button', { name: 'Salvar nova senha' }));

    await waitFor(() => expect(screen.getByText('tela de login')).toBeInTheDocument());
    expect(body).toEqual({ token: 'abc123', newPassword: 'novaSenha1' });
  });

  it('mostra a regra de senha atual, não a antiga de 6 caracteres', () => {
    renderAt('/reset-password?token=abc123', <ResetPasswordPage />);
    expect(screen.getByLabelText('Nova senha')).toHaveAttribute('placeholder', PASSWORD_HINT);

    fireEvent.change(screen.getByLabelText('Nova senha'), { target: { value: 'abc123' } });
    fireEvent.click(screen.getByRole('button', { name: 'Salvar nova senha' }));

    expect(screen.getByRole('alert')).toHaveTextContent(`pelo menos ${PASSWORD_MIN_LENGTH} caracteres`);
    expect(document.body).not.toHaveTextContent(/6 caracteres/);
  });

  it('não envia quando as senhas são diferentes', () => {
    renderAt('/reset-password?token=abc123', <ResetPasswordPage />);
    fireEvent.change(screen.getByLabelText('Nova senha'), { target: { value: 'novaSenha1' } });
    fireEvent.change(screen.getByLabelText('Confirmar nova senha'), { target: { value: 'outra' } });
    fireEvent.click(screen.getByRole('button', { name: 'Salvar nova senha' }));
    expect(screen.getByRole('alert')).toHaveTextContent('As senhas não coincidem.');
  });
});

describe('AcceptInvitePage', () => {
  it('sem login, leva para entrar ou criar conta e volta ao convite', () => {
    renderAt('/invite?token=tok', <AcceptInvitePage />);
    expect(screen.getByRole('link', { name: 'Entrar' })).toHaveAttribute('href', '/login?next=%2Finvite%3Ftoken%3Dtok');
    expect(screen.getByRole('link', { name: 'Criar conta' })).toHaveAttribute('href', '/cadastro?next=%2Finvite%3Ftoken%3Dtok');
  });

  it('aceita o convite enviando o token e abre o painel', async () => {
    let body: unknown;
    server.use(http.post(`${BASE}/api/companies/invites/accept`, async ({ request }) => {
      body = await request.json();
      return HttpResponse.json({ success: true });
    }));
    signIn();
    renderAt('/invite?token=tok', <AcceptInvitePage />);

    fireEvent.click(screen.getByRole('button', { name: 'Aceitar convite' }));

    await waitFor(() => expect(screen.getByText('painel')).toBeInTheDocument());
    expect(body).toEqual({ token: 'tok' });
  });

  it('explica quando o convite é para outro e-mail (403)', async () => {
    server.use(http.post(`${BASE}/api/companies/invites/accept`, () => new HttpResponse(null, { status: 403 })));
    signIn();
    renderAt('/invite?token=tok', <AcceptInvitePage />);

    fireEvent.click(screen.getByRole('button', { name: 'Aceitar convite' }));

    expect(await screen.findByText(/foi enviado para outro e-mail/)).toBeInTheDocument();
    expect(screen.getByRole('button', { name: 'Entrar com outra conta' })).toBeInTheDocument();
  });
});
