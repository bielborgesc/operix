import { describe, it, expect } from 'vitest';
import { formatDateOnly, formatDayMonth, monthToDateRange, parseApiTimestamp } from '@/lib/date';

describe('formatDateOnly', () => {
  it('usa só a parte da data, sem passar pelo fuso', () => {
    expect(formatDateOnly('2026-12-01T00:00:00Z')).toBe('01/12/2026');
    expect(formatDateOnly('2027-03-16T00:00:00')).toBe('16/03/2027');
    expect(formatDateOnly('2027-03-16')).toBe('16/03/2027');
  });

  it('mostra traço quando não há data', () => {
    expect(formatDateOnly(undefined)).toBe('—');
    expect(formatDateOnly('')).toBe('—');
  });
});

describe('formatDayMonth', () => {
  it('formata o dia do fluxo de caixa sem voltar um dia', () => {
    expect(formatDayMonth('2026-12-01T00:00:00Z')).toBe('01/12');
  });
});

describe('parseApiTimestamp', () => {
  it('trata horário sem sufixo como UTC', () => {
    expect(parseApiTimestamp('2026-12-16T23:35:29').toISOString()).toBe('2026-12-16T23:35:29.000Z');
  });

  it('respeita o sufixo quando existe', () => {
    expect(parseApiTimestamp('2026-12-16T23:35:29Z').toISOString()).toBe('2026-12-16T23:35:29.000Z');
    expect(parseApiTimestamp('2026-12-16T20:35:29-03:00').toISOString()).toBe('2026-12-16T23:35:29.000Z');
  });
});

describe('monthToDateRange', () => {
  it('devolve o primeiro dia do mês e do mês seguinte', () => {
    expect(monthToDateRange('2026-04')).toEqual({ startDate: '2026-04-01', endDate: '2026-05-01' });
  });

  it('vira o ano em dezembro', () => {
    expect(monthToDateRange('2026-12')).toEqual({ startDate: '2026-12-01', endDate: '2027-01-01' });
  });
});
