import { describe, it, expect } from 'vitest';
import { maskCNPJ, maskCPF, maskPhone, maskZipCode } from '@/lib/masks';

describe('máscaras', () => {
  it('formata telefone fixo e celular enquanto digita', () => {
    expect(maskPhone('1')).toBe('(1');
    expect(maskPhone('11333')).toBe('(11) 333');
    expect(maskPhone('1133334444')).toBe('(11) 3333-4444');
    expect(maskPhone('11988887777')).toBe('(11) 98888-7777');
  });

  it('formata CPF, CNPJ e CEP e ignora o excesso', () => {
    expect(maskCPF('12345678909')).toBe('123.456.789-09');
    expect(maskCPF('1234')).toBe('123.4');
    expect(maskCNPJ('11222333000181')).toBe('11.222.333/0001-81');
    expect(maskZipCode('01310100')).toBe('01310-100');
    expect(maskZipCode('01310-1009')).toBe('01310-100');
  });

  it('apaga para vazio', () => {
    expect(maskPhone('')).toBe('');
    expect(maskCPF('')).toBe('');
  });
});
