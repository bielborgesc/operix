import { describe, it, expect } from 'vitest';
import {
  formatCurrency,
  getStatusLabel,
  getStatusColor,
  validateCPF,
  validateCNPJ,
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
  });

  it('returns fallback class for unknown status', () => {
    expect(getStatusColor('Unknown')).toBe('bg-muted text-muted-foreground');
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
