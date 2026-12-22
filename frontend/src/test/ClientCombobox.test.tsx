import { describe, it, expect, vi } from 'vitest';
import { render, screen, fireEvent } from '@testing-library/react';
import ClientCombobox from '@/components/ClientCombobox';

describe('ClientCombobox', () => {
  it('busca pelo nome e devolve o id do cliente escolhido', async () => {
    const onSelect = vi.fn();
    render(<ClientCombobox inputId="client" selected={null} onSelect={onSelect} />);

    fireEvent.change(screen.getByPlaceholderText('Buscar cliente pelo nome...'), { target: { value: 'Jo' } });
    fireEvent.click(await screen.findByText('João Silva'));

    expect(onSelect).toHaveBeenCalledWith({ id: 'cl-1', name: 'João Silva' });
  });

  it('mostra o cliente selecionado', () => {
    render(<ClientCombobox inputId="client" selected={{ id: 'cl-1', name: 'João Silva' }} onSelect={vi.fn()} />);
    expect(screen.getByDisplayValue('João Silva')).toBeInTheDocument();
    expect(screen.getByText(/João Silva selecionado/)).toBeInTheDocument();
  });

  it('limpa a seleção quando o usuário volta a digitar', () => {
    const onSelect = vi.fn();
    render(<ClientCombobox inputId="client" selected={{ id: 'cl-1', name: 'João Silva' }} onSelect={onSelect} />);
    fireEvent.change(screen.getByDisplayValue('João Silva'), { target: { value: 'Maria' } });
    expect(onSelect).toHaveBeenCalledWith(null);
  });
});
