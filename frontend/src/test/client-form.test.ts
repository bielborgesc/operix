import { describe, it, expect } from 'vitest';
import { clientFormSchema, clientFormToRequest, emptyClientForm, type ClientForm } from '@/features/clientes/client-form';

/** First message the schema gives, or null when the form can be saved. */
function firstProblem(form: ClientForm): string | null {
  const result = clientFormSchema.safeParse(form);
  return result.success ? null : result.error.issues[0].message;
}

describe('clientFormSchema', () => {
  it('só exige o nome; telefone é opcional', () => {
    expect(firstProblem({ ...emptyClientForm(), name: 'Maria' })).toBeNull();
    expect(firstProblem(emptyClientForm())).toBe('Informe o nome do cliente.');
  });

  it('valida CPF e CNPJ quando informados', () => {
    expect(firstProblem({ ...emptyClientForm(), name: 'Maria', document: '111.111.111-11' })).toBe('CPF inválido.');
    expect(firstProblem({ ...emptyClientForm(), name: 'Loja', type: 'Company', document: '11.111.111/1111-11' })).toBe('CNPJ inválido.');
  });
});

describe('clientFormSchema — e-mail e CEP', () => {
  it('aceita vazio e recusa formato errado', () => {
    expect(firstProblem({ ...emptyClientForm(), name: 'Maria', email: 'maria@' })).toBe('Digite um e-mail válido.');
    expect(firstProblem({ ...emptyClientForm(), name: 'Maria', email: 'maria@example.com', zipCode: '01310-100' })).toBeNull();
    expect(firstProblem({ ...emptyClientForm(), name: 'Maria', zipCode: '0131' })).toBe('O CEP tem 8 números.');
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
