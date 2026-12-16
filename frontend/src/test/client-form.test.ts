import { describe, it, expect } from 'vitest';
import { clientFormToRequest, emptyClientForm, validateClientForm } from '@/lib/client-form';

describe('validateClientForm', () => {
  it('só exige o nome; telefone é opcional', () => {
    expect(validateClientForm({ ...emptyClientForm(), name: 'Maria' })).toBeNull();
    expect(validateClientForm(emptyClientForm())).toBe('Informe o nome do cliente');
  });

  it('valida CPF e CNPJ quando informados', () => {
    expect(validateClientForm({ ...emptyClientForm(), name: 'Maria', document: '111.111.111-11' })).toBe('CPF inválido');
    expect(validateClientForm({ ...emptyClientForm(), name: 'Loja', type: 'Company', document: '11.111.111/1111-11' })).toBe('CNPJ inválido');
  });
});

describe('clientFormToRequest', () => {
  it('envia campos opcionais vazios como null', () => {
    const body = clientFormToRequest({ ...emptyClientForm(), name: '  Maria  ', phone: '   ' });
    expect(body.name).toBe('Maria');
    expect(body.phone).toBeNull();
    expect(body.email).toBeNull();
  });
});
