import { describe, it, expect, beforeEach } from 'vitest';
import { render, screen, fireEvent, waitFor } from '@testing-library/react';
import { MemoryRouter } from 'react-router-dom';
import LoginPage from '@/pages/LoginPage';
import { AppProvider } from '@/lib/app-context';
import { useAuthStore } from '@/stores/authStore';
import { useCompanyStore } from '@/stores/companyStore';

function renderLoginPage() {
  return render(
    <MemoryRouter>
      <AppProvider>
        <LoginPage />
      </AppProvider>
    </MemoryRouter>
  );
}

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

  it('navega para tela de registro ao clicar em "Teste grátis"', () => {
    renderLoginPage();
    fireEvent.click(screen.getByText('Teste grátis por 10 dias'));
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
    fireEvent.click(screen.getByText('Teste grátis por 10 dias'));
    expect(screen.getByPlaceholderText('Seu nome')).toBeInTheDocument();
    expect(screen.getByRole('button', { name: 'Criar conta' })).toBeInTheDocument();
  });

  it('exibe erro para senha curta', async () => {
    renderLoginPage();
    fireEvent.click(screen.getByText('Teste grátis por 10 dias'));
    fireEvent.change(screen.getByPlaceholderText('Seu nome'), { target: { value: 'Maria' } });
    fireEvent.change(screen.getByPlaceholderText('seu@email.com'), { target: { value: 'maria@test.com' } });
    fireEvent.change(screen.getByPlaceholderText('Mínimo 6 caracteres'), { target: { value: '123' } });
    fireEvent.click(screen.getByRole('button', { name: 'Criar conta' }));
    await waitFor(() => {
      expect(screen.getByText('Mínimo 6 caracteres')).toBeInTheDocument();
    });
  });

  it('exibe erro quando senhas não coincidem', async () => {
    renderLoginPage();
    fireEvent.click(screen.getByText('Teste grátis por 10 dias'));
    fireEvent.change(screen.getByPlaceholderText('Seu nome'), { target: { value: 'Maria' } });
    fireEvent.change(screen.getByPlaceholderText('seu@email.com'), { target: { value: 'maria@test.com' } });
    fireEvent.change(screen.getByPlaceholderText('Mínimo 6 caracteres'), { target: { value: 'senha123' } });
    fireEvent.change(screen.getByPlaceholderText('••••••••'), { target: { value: 'outrasenha' } });
    fireEvent.click(screen.getByRole('button', { name: 'Criar conta' }));
    await waitFor(() => {
      expect(screen.getByText('As senhas não conferem')).toBeInTheDocument();
    });
  });

  it('volta para login ao clicar em "Já tem conta?"', () => {
    renderLoginPage();
    fireEvent.click(screen.getByText('Teste grátis por 10 dias'));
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
      expect(screen.getByText('E-mail enviado')).toBeInTheDocument();
    });
  });
});
