import { describe, it, expect } from 'vitest';
import { AxiosError, AxiosHeaders } from 'axios';
import { describeValidationError, getApiErrorMessage } from '@/lib/api-error';

function apiError(status: number, data: object = {}, headers: Record<string, string> = {}) {
  const config = { headers: new AxiosHeaders() };
  return new AxiosError('fail', 'ERR', config, null, { status, statusText: '', headers, config, data });
}

describe('getApiErrorMessage', () => {
  it('mostra o primeiro erro de validação em português', () => {
    const error = apiError(400, { message: 'Dados inválidos.', errors: ['Items[0].UnitPrice: The field UnitPrice must be between 0 and 999999999.99.', 'Name: The Name field is required.'] });
    expect(getApiErrorMessage(error)).toBe('O valor do campo Preço unitário está fora do limite.');
  });

  it('avisa que a tela foi atualizada em um conflito', () => {
    expect(getApiErrorMessage(apiError(409, { message: 'Já existe um registro com esses dados.' })))
      .toBe('Já existe um registro com esses dados. Os dados da tela foram atualizados.');
  });

  it('explica o limite de tentativas', () => {
    expect(getApiErrorMessage(apiError(429))).toBe('Muitas tentativas. Aguarde alguns minutos e tente de novo.');
  });

  it('usa o Retry-After para dizer quanto esperar', () => {
    expect(getApiErrorMessage(apiError(429, {}, { 'retry-after': '40' }))).toBe('Muitas tentativas. Tente de novo em 40 segundos.');
    expect(getApiErrorMessage(apiError(429, {}, { 'retry-after': '150' }))).toBe('Muitas tentativas. Tente de novo em 3 minutos.');
  });

  it('mostra a mensagem de corpo grande demais (413)', () => {
    expect(getApiErrorMessage(apiError(413, { message: 'Requisição grande demais.' }))).toBe('Requisição grande demais.');
  });

  it('usa a mensagem do backend em regras de negócio (422)', () => {
    expect(getApiErrorMessage(apiError(422, { message: 'Cliente com histórico não pode ser removido.' }), 'Erro'))
      .toBe('Cliente com histórico não pode ser removido.');
  });
});

describe('describeValidationError', () => {
  it('traduz campo obrigatório e tamanho', () => {
    expect(describeValidationError('Name: The Name field is required.')).toBe('Preencha o campo Nome.');
    expect(describeValidationError('$.email: The field Email must be a string with a maximum length of 254.')).toBe('O campo E-mail está muito longo.');
  });

  it('cai numa mensagem genérica para campos desconhecidos', () => {
    expect(describeValidationError('$: The JSON value could not be converted.')).toBe('Alguns dados estão inválidos. Revise o formulário.');
  });
});
