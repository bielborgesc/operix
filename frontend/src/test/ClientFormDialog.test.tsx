import { describe, it, expect, vi } from 'vitest';
import { render, screen, fireEvent, waitFor } from '@testing-library/react';
import { AxiosError, AxiosHeaders } from 'axios';
import ClientFormDialog from '@/features/clientes/components/ClientFormDialog';

function apiValidationError(errors: string[]) {
  const headers = new AxiosHeaders();
  return new AxiosError('Bad Request', '400', { headers }, null, {
    status: 400, statusText: 'Bad Request', headers, config: { headers }, data: { message: 'Dados inválidos.', errors },
  });
}

function renderDialog(onSave = vi.fn().mockResolvedValue(undefined)) {
  render(<ClientFormDialog open onOpenChange={() => {}} client={null} onSave={onSave} />);
  return onSave;
}

describe('ClientFormDialog', () => {
  it('mostra o erro ao lado do campo e não envia', async () => {
    const onSave = renderDialog();
    fireEvent.change(screen.getByLabelText('E-mail'), { target: { value: 'maria@' } });
    fireEvent.click(screen.getByRole('button', { name: 'Cadastrar cliente' }));

    expect(await screen.findByText('Informe o nome do cliente.')).toBeInTheDocument();
    expect(screen.getByText('Digite um e-mail válido.')).toBeInTheDocument();
    expect(screen.getByLabelText('Nome completo *')).toHaveAttribute('aria-invalid', 'true');
    expect(onSave).not.toHaveBeenCalled();
  });

  it('aplica as máscaras de telefone, CPF e CEP enquanto digita', () => {
    renderDialog();
    fireEvent.change(screen.getByLabelText('Telefone'), { target: { value: '11988887777' } });
    fireEvent.change(screen.getByLabelText('CPF'), { target: { value: '12345678909' } });
    fireEvent.change(screen.getByLabelText('CEP'), { target: { value: '01310100' } });

    expect(screen.getByLabelText('Telefone')).toHaveValue('(11) 98888-7777');
    expect(screen.getByLabelText('CPF')).toHaveValue('123.456.789-09');
    expect(screen.getByLabelText('CEP')).toHaveValue('01310-100');
  });

  it('coloca o erro 400 da API no campo certo', async () => {
    const onSave = vi.fn().mockRejectedValue(apiValidationError(['Email: The Email field is not a valid e-mail address.']));
    renderDialog(onSave);
    fireEvent.change(screen.getByLabelText('Nome completo *'), { target: { value: 'Maria' } });
    fireEvent.click(screen.getByRole('button', { name: 'Cadastrar cliente' }));

    await waitFor(() => expect(onSave).toHaveBeenCalled());
    expect(await screen.findByText('O campo E-mail não tem um e-mail válido.')).toBeInTheDocument();
    expect(screen.getByLabelText('E-mail')).toHaveAttribute('aria-invalid', 'true');
  });
});
