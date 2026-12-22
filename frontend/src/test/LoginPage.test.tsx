import { describe, it, expect, beforeEach } from 'vitest';
import { render, screen, fireEvent, waitFor } from '@testing-library/react';
import { MemoryRouter, Route, Routes } from 'react-router-dom';
import LoginPage from '@/pages/LoginPage';
import { AppProvider } from '@/lib/app-context';
import { useAuthStore } from '@/stores/authStore';
import { useCompanyStore } from '@/stores/companyStore';
import { http, HttpResponse } from 'msw';
import { server } from './server';

/** The sign-in pages share one component; each view has its own address. */
function renderAuthPages(initialEntry = '/login') {
  return render(
    <MemoryRouter initialEntries={[initialEntry]}>
      <AppProvider>
        <Routes>
          <Route path="/login" element={<LoginPage view="login" />} />
          <Route path="/cadastro" element={<LoginPage view="register" />} />
          <Route path="/recuperar-senha" element={<LoginPage view="forgot" />} />
          <Route path="/comecar" element={<LoginPage view="onboarding" />} />
        </Routes>
      </AppProvider>
    </MemoryRouter>
  );
}

const renderLoginPage = () => renderAuthPages();

beforeEach(() => {
  useAuthStore.setState({ userId: null, userName: null, userEmail: null, accessToken: null, isAuthenticated: false });
  useCompanyStore.setState({ company: null, companyId: null });
});

describe('LoginPage — tela de login', () => {
  it('exibe os campos de e-mail e senha', () => {
    renderLoginPage();
    expect(screen.getByPlaceholderText('seu@email.com')).toBeInTheDocument();
    expect(screen.getByPlaceholderText('••••••••')).toBeInTheDocument();
    expect(screen.getByText('Entrar')).toBeInTheDocument();
  });

  it('exibe erro quando campos estão vazios', async () => {
    renderLoginPage();
    fireEvent.click(screen.getByText('Entrar'));
    await waitFor(() => {
      expect(screen.getByText('Informe seu e-mail')).toBeInTheDocument();
      expect(screen.getByText('Informe sua senha')).toBeInTheDocument();
    });
  });

  it('navega para tela de registro ao clicar em "Criar conta"', () => {
    renderLoginPage();
    fireEvent.click(screen.getByText('Criar conta'));
    expect(screen.getByRole('heading', { name: 'Criar conta' })).toBeInTheDocument();
  });

  it('navega para recuperação de senha ao clicar em "Esqueci minha senha"', () => {
    renderLoginPage();
    fireEvent.click(screen.getByText('Esqueci minha senha'));
    expect(screen.getByText('Recuperar senha')).toBeInTheDocument();
  });
});

describe('LoginPage — tela de registro', () => {
  it('exibe os campos de registro', () => {
    renderLoginPage();
    fireEvent.click(screen.getByText('Criar conta'));
    expect(screen.getByPlaceholderText('Seu nome')).toBeInTheDocument();
    expect(screen.getByRole('button', { name: 'Criar conta' })).toBeInTheDocument();
  });

  it('exibe erro para senha curta', async () => {
    renderLoginPage();
    fireEvent.click(screen.getByText('Criar conta'));
    fireEvent.change(screen.getByPlaceholderText('Seu nome'), { target: { value: 'Maria' } });
    fireEvent.change(screen.getByPlaceholderText('seu@email.com'), { target: { value: 'maria@test.com' } });
    fireEvent.change(screen.getByPlaceholderText('Mínimo 8 caracteres, com ao menos 1 número'), { target: { value: '123' } });
    fireEvent.click(screen.getByRole('button', { name: 'Criar conta' }));
    await waitFor(() => {
      expect(screen.getByText('A senha precisa ter pelo menos 8 caracteres.')).toBeInTheDocument();
    });
  });

  it('exibe erro quando senhas não coincidem', async () => {
    renderLoginPage();
    fireEvent.click(screen.getByText('Criar conta'));
    fireEvent.change(screen.getByPlaceholderText('Seu nome'), { target: { value: 'Maria' } });
    fireEvent.change(screen.getByPlaceholderText('seu@email.com'), { target: { value: 'maria@test.com' } });
    fireEvent.change(screen.getByPlaceholderText('Mínimo 8 caracteres, com ao menos 1 número'), { target: { value: 'senha123' } });
    fireEvent.change(screen.getByPlaceholderText('••••••••'), { target: { value: 'outrasenha' } });
    fireEvent.click(screen.getByRole('button', { name: 'Criar conta' }));
    await waitFor(() => {
      expect(screen.getByText('As senhas não conferem')).toBeInTheDocument();
    });
  });

  it('volta para login ao clicar em "Já tem conta?"', () => {
    renderLoginPage();
    fireEvent.click(screen.getByText('Criar conta'));
    fireEvent.click(screen.getByText('Entrar'));
    expect(screen.getByText('Bem-vindo de volta')).toBeInTheDocument();
  });
});

describe('LoginPage — recuperação de senha', () => {
  it('exibe o formulário de recuperação', () => {
    renderLoginPage();
    fireEvent.click(screen.getByText('Esqueci minha senha'));
    expect(screen.getByText('Recuperar senha')).toBeInTheDocument();
    expect(screen.getByText('Enviar link')).toBeInTheDocument();
  });

  it('volta para login ao clicar em "Voltar ao login"', () => {
    renderLoginPage();
    fireEvent.click(screen.getByText('Esqueci minha senha'));
    fireEvent.click(screen.getByText('Voltar ao login'));
    expect(screen.getByText('Bem-vindo de volta')).toBeInTheDocument();
  });

  it('envia e-mail e exibe tela de confirmação', async () => {
    renderLoginPage();
    fireEvent.click(screen.getByText('Esqueci minha senha'));
    fireEvent.change(screen.getByPlaceholderText('seu@email.com'), { target: { value: 'joao@example.com' } });
    fireEvent.click(screen.getByText('Enviar link'));
    await waitFor(() => {
      expect(screen.getByText('Pedido recebido')).toBeInTheDocument();
    });
  });
});

describe('LoginPage — onboarding', () => {
  function renderOnboarding() {
    useAuthStore.setState({ userId: 'user-2', userName: 'Maria', userEmail: 'maria@example.com', accessToken: 'token-xyz', isAuthenticated: true });
    // Old "?view=" links still land on the right page.
    return renderAuthPages('/login?view=onboarding');
  }

  async function fillCompany() {
    fireEvent.change(screen.getByLabelText('Nome da empresa'), { target: { value: 'Oficina Teste' } });
    fireEvent.change(screen.getByLabelText('Telefone'), { target: { value: '11 90000-0000' } });
    fireEvent.keyDown(screen.getByLabelText('Segmento'), { key: 'Enter' });
    fireEvent.click(await screen.findByRole('option', { name: 'Manutenção' }));
  }

  it('não cria a empresa de novo ao voltar e avançar', async () => {
    const calls: string[] = [];
    server.use(
      http.post('http://localhost:5239/api/companies', () => {
        calls.push('POST');
        return HttpResponse.json({ success: true, data: { id: 'co-new' } });
      }),
      http.put('http://localhost:5239/api/companies/co-new', () => {
        calls.push('PUT');
        return HttpResponse.json({ success: true, data: { id: 'co-new' } });
      }),
    );
    renderOnboarding();
    await fillCompany();

    fireEvent.click(screen.getByRole('button', { name: /Próximo/ }));
    await screen.findByText('Convide sua equipe');
    fireEvent.click(screen.getByRole('button', { name: /Voltar/ }));
    fireEvent.click(await screen.findByRole('button', { name: /Próximo/ }));
    await screen.findByText('Convide sua equipe');

    expect(calls).toEqual(['POST', 'PUT']);
  });

  it('"Pular por enquanto" não envia os convites da lista', async () => {
    let invitesSent = 0;
    server.use(
      http.post('http://localhost:5239/api/companies', () => HttpResponse.json({ success: true, data: { id: 'co-new' } })),
      http.post('http://localhost:5239/api/companies/co-new/members/invite', () => {
        invitesSent += 1;
        return HttpResponse.json({ success: true });
      }),
    );
    renderOnboarding();
    await fillCompany();
    fireEvent.click(screen.getByRole('button', { name: /Próximo/ }));
    await screen.findByText('Convide sua equipe');

    fireEvent.change(screen.getByLabelText('E-mail do convidado'), { target: { value: 'tecnico@example.com' } });
    fireEvent.click(screen.getByRole('button', { name: 'Adicionar à lista' }));
    fireEvent.click(screen.getByRole('button', { name: 'Pular por enquanto' }));

    expect(await screen.findByText('Tudo certo!')).toBeInTheDocument();
    expect(invitesSent).toBe(0);
  });
});
