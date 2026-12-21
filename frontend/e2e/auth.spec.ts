import { test, expect } from '@playwright/test';
import { mockSession } from './helpers';

test.describe('Autenticação', () => {
  test.beforeEach(async ({ page }) => {
    await mockSession(page);
    await page.goto('/login');
  });

  test('exibe a tela de login', async ({ page }) => {
    await expect(page.getByText('Bem-vindo de volta')).toBeVisible();
    await expect(page.getByPlaceholder('seu@email.com')).toBeVisible();
    await expect(page.getByPlaceholder('••••••••')).toBeVisible();
    await expect(page.getByRole('button', { name: 'Entrar' })).toBeVisible();
  });

  test('exibe erros de validação com campos vazios', async ({ page }) => {
    await page.getByRole('button', { name: 'Entrar' }).click();
    await expect(page.getByText('Informe seu e-mail')).toBeVisible();
    await expect(page.getByText('Informe sua senha')).toBeVisible();
  });

  test('navega para tela de registro', async ({ page }) => {
    await page.getByRole('button', { name: 'Criar conta' }).click();
    await expect(page.getByRole('heading', { name: 'Criar conta' })).toBeVisible();
    await expect(page.getByPlaceholder('Seu nome')).toBeVisible();
  });

  test('navega para recuperação de senha', async ({ page }) => {
    await page.getByText('Esqueci minha senha').click();
    await expect(page.getByText('Recuperar senha')).toBeVisible();
    await expect(page.getByRole('button', { name: 'Enviar link' })).toBeVisible();
  });

  test('volta para login a partir da recuperação de senha', async ({ page }) => {
    await page.getByText('Esqueci minha senha').click();
    await page.getByText('Voltar ao login').click();
    await expect(page.getByText('Bem-vindo de volta')).toBeVisible();
  });

  test('exibe erros de validação no registro', async ({ page }) => {
    await page.getByRole('button', { name: 'Criar conta' }).click();
    await page.getByPlaceholder('Seu nome').fill('Maria');
    await page.getByPlaceholder('seu@email.com').fill('maria@test.com');
    await page.getByPlaceholder('Mínimo 8 caracteres, com ao menos 1 número').fill('123');
    await page.getByRole('button', { name: 'Criar conta' }).click();
    await expect(page.getByText('A senha precisa ter pelo menos 8 caracteres.')).toBeVisible();
  });

  test('exibe tela de confirmação após solicitar recuperação de senha', async ({ page }) => {
    await page.route('**/api/auth/forgot-password', async (route) => {
      await route.fulfill({ status: 200, body: JSON.stringify({ success: true }) });
    });
    await page.getByText('Esqueci minha senha').click();
    await page.getByPlaceholder('seu@email.com').fill('joao@example.com');
    await page.getByRole('button', { name: 'Enviar link' }).click();
    await expect(page.getByText('Pedido recebido')).toBeVisible();
  });
});
