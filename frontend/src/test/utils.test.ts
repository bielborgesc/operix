import { describe, it, expect } from 'vitest';
import {
  limitCents,
  parseMoneyPtBR,
  roundTo,
  formatCurrency,
  getStatusLabel,
  getStatusColor,
  validateCPF,
  validateCNPJ,
  parsePtBR,
  formatPtBR,
} from '@/lib/utils';

describe('formatCurrency', () => {
  it('formats positive value in BRL', () => {
    expect(formatCurrency(1250)).toContain('1.250');
    expect(formatCurrency(1250)).toContain('R$');
  });

  it('formats zero', () => {
    expect(formatCurrency(0)).toContain('0');
  });

  it('formats value with cents', () => {
    expect(formatCurrency(99.9)).toContain('99,90');
  });
});

describe('getStatusLabel', () => {
  it('returns portuguese label for known statuses', () => {
    expect(getStatusLabel('Open')).toBe('Aberta');
    expect(getStatusLabel('InProgress')).toBe('Em andamento');
    expect(getStatusLabel('WaitingParts')).toBe('Aguardando peças');
    expect(getStatusLabel('Completed')).toBe('Concluída');
    expect(getStatusLabel('Cancelled')).toBe('Cancelada');
    expect(getStatusLabel('Paid')).toBe('Pago');
    expect(getStatusLabel('Overdue')).toBe('Vencido');
    expect(getStatusLabel('Draft')).toBe('Rascunho');
    expect(getStatusLabel('Sent')).toBe('Enviado');
    expect(getStatusLabel('Approved')).toBe('Aprovado');
    expect(getStatusLabel('Rejected')).toBe('Rejeitado');
    expect(getStatusLabel('Expired')).toBe('Expirado');
    expect(getStatusLabel('PartiallyPaid')).toBe('Parcial');
  });

  it('returns the raw value for unknown status', () => {
    expect(getStatusLabel('UnknownStatus')).toBe('UnknownStatus');
  });
});

describe('getStatusColor', () => {
  it('returns a tailwind class string for known statuses', () => {
    expect(getStatusColor('Open')).toContain('text-primary');
    expect(getStatusColor('Completed')).toContain('text-success');
    expect(getStatusColor('Cancelled')).toContain('text-muted-foreground');
    expect(getStatusColor('Overdue')).toContain('text-destructive');
    expect(getStatusColor('PartiallyPaid')).toContain('text-purple-700');
  });

  it('returns fallback class for unknown status', () => {
    expect(getStatusColor('Unknown')).toBe('bg-muted text-muted-foreground');
  });
});

describe('parsePtBR', () => {
  it('converte vírgula decimal para float', () => {
    expect(parsePtBR('387,92')).toBe(387.92);
  });

  it('trata ponto de milhar e vírgula decimal', () => {
    expect(parsePtBR('1.387,92')).toBe(1387.92);
  });

  it('trata valor inteiro sem vírgula', () => {
    expect(parsePtBR('387')).toBe(387);
  });

  it('retorna 0 para string vazia', () => {
    expect(parsePtBR('')).toBe(0);
  });

  it('trata valores com múltiplos pontos de milhar', () => {
    expect(parsePtBR('1.000.000,50')).toBe(1000000.5);
  });

  it('retorna 0 para string inválida', () => {
    expect(parsePtBR('abc')).toBe(0);
  });

  it('aceita ponto como separador decimal (teclado numérico ou valor colado)', () => {
    expect(parsePtBR('10.5')).toBe(10.5);
    expect(parsePtBR('150.50')).toBe(150.5);
  });

  it('trata ponto seguido de grupos de três dígitos como milhar', () => {
    expect(parsePtBR('1.500')).toBe(1500);
    expect(parsePtBR('2.500.000')).toBe(2500000);
  });

  it('ignora espaços e o prefixo R$', () => {
    expect(parsePtBR(' R$ 1.234,56 ')).toBe(1234.56);
  });
});

describe('parsePtBR — desconto em orçamentos', () => {
  it('trata desconto percentual com casa decimal (ex: 10,5%)', () => {
    expect(parsePtBR('10,5')).toBe(10.5);
  });

  it('trata desconto percentual abaixo de 1% (ex: 0,5%)', () => {
    expect(parsePtBR('0,5')).toBe(0.5);
  });

  it('trata desconto fixo com separador de milhar (ex: R$ 1.500,00)', () => {
    expect(parsePtBR('1.500,00')).toBe(1500);
  });

  it('trata desconto percentual com duas casas decimais (ex: 12,75%)', () => {
    expect(parsePtBR('12,75')).toBe(12.75);
  });
});

describe('formatPtBR', () => {
  it('formata decimal com vírgula no padrão pt-BR', () => {
    // "387,92" — locale may use different grouping, but decimal separator is comma
    expect(formatPtBR(387.92)).toContain('387');
    expect(formatPtBR(387.92)).toContain('92');
    expect(formatPtBR(387.92)).toMatch(/387[,.]92/);
  });

  it('formata inteiro com duas casas decimais', () => {
    expect(formatPtBR(387)).toMatch(/387[,.]00/);
  });

  it('formata zero', () => {
    expect(formatPtBR(0)).toMatch(/0[,.]00/);
  });

  it('formata valor com milhar', () => {
    // Should include "1" and "000" somewhere (locale-dependent separators)
    const result = formatPtBR(1000);
    expect(result).toContain('1');
    expect(result).toContain('000');
  });
});

describe('validateCPF', () => {
  it('accepts a valid CPF with formatting', () => {
    expect(validateCPF('529.982.247-25')).toBe(true);
  });

  it('accepts a valid CPF without formatting', () => {
    expect(validateCPF('52998224725')).toBe(true);
  });

  it('rejects a CPF with wrong check digits', () => {
    expect(validateCPF('529.982.247-26')).toBe(false);
  });

  it('rejects all-same-digit CPFs', () => {
    expect(validateCPF('111.111.111-11')).toBe(false);
    expect(validateCPF('000.000.000-00')).toBe(false);
  });

  it('rejects CPF with wrong length', () => {
    expect(validateCPF('123')).toBe(false);
    expect(validateCPF('1234567890123')).toBe(false);
  });
});

describe('validateCNPJ', () => {
  it('accepts a valid CNPJ with formatting', () => {
    expect(validateCNPJ('11.222.333/0001-81')).toBe(true);
  });

  it('accepts a valid CNPJ without formatting', () => {
    expect(validateCNPJ('11222333000181')).toBe(true);
  });

  it('rejects a CNPJ with wrong check digits', () => {
    expect(validateCNPJ('11.222.333/0001-82')).toBe(false);
  });

  it('rejects all-same-digit CNPJs', () => {
    expect(validateCNPJ('11.111.111/1111-11')).toBe(false);
  });

  it('rejects CNPJ with wrong length', () => {
    expect(validateCNPJ('123')).toBe(false);
  });
});

describe('valores em centavos', () => {
  it('limita a digitação a duas casas depois da vírgula', () => {
    expect(limitCents('10,999')).toBe('10,99');
    expect(limitCents('1.500')).toBe('1.500');
    expect(limitCents('10,')).toBe('10,');
  });

  it('arredonda para centavos ao converter', () => {
    expect(parseMoneyPtBR('0,125')).toBe(0.13);
    expect(parseMoneyPtBR('10.5')).toBe(10.5);
    expect(parseMoneyPtBR('1.500,5')).toBe(1500.5);
    expect(roundTo(1.23456, 4)).toBe(1.2346);
  });
});
