import { describe, it, expect, vi } from 'vitest';
import { render, screen } from '@testing-library/react';
import { entryRules, orderRules, quoteRules, saleRules } from '@/lib/record-rules';
import OrderList from '@/features/ordens/components/OrderList';
import EntryList from '@/features/financeiro/components/EntryList';
import type { FinancialEntry, FinancialEntryStatus, ServiceOrder, ServiceOrderStatus } from '@/types';

const order = (status: ServiceOrderStatus): ServiceOrder => ({
  id: `os-${status}`, number: `OS-${status}`, clientId: 'c1', clientName: 'Cliente', description: 'Tela',
  discountAmount: 0, totalValue: 100, status, services: [], parts: [], statusHistory: [],
  createdAt: '2026-01-01T10:00:00', updatedAt: '2026-01-01T10:00:00',
});

const entry = (status: FinancialEntryStatus): FinancialEntry => ({
  id: `e-${status}`, type: 'Receivable', description: `Lançamento ${status}`, amount: 100, dueDate: '2026-01-10',
  category: 'Serviços', status, origin: 'Manual', paidAmount: status === 'PartiallyPaid' ? 40 : null,
  parentEntryId: null, installmentNumber: null, totalInstallments: null, createdAt: '2026-01-01T10:00:00',
});

describe('regras por status', () => {
  it('seguem o que a API aceita', () => {
    expect(orderRules.canDelete('Completed')).toBe(false);
    expect(orderRules.canDelete('Cancelled')).toBe(true);
    expect(orderRules.canEdit('Cancelled')).toBe(false);
    expect(entryRules.canEdit('Paid')).toBe(false);
    expect(entryRules.canDelete('PartiallyPaid')).toBe(false);
    expect(entryRules.canPay('Overdue')).toBe(true);
    expect(quoteRules.canDelete('Sent')).toBe(false);
    expect(saleRules.canCancel('Cancelled')).toBe(false);
  });

  it('a OS concluída não oferece editar nem excluir; a cancelada pode ser excluída', () => {
    const noop = vi.fn();
    render(<OrderList orders={[order('Completed'), order('Cancelled')]} canDelete onOpen={noop} onEdit={noop} onDelete={noop} />);
    expect(screen.queryAllByRole('button', { name: /^(Editar|Excluir) OS-Completed$/ })).toHaveLength(0);
    expect(screen.getAllByRole('button', { name: 'Excluir OS-Cancelled' }).length).toBeGreaterThan(0);
    expect(screen.queryAllByRole('button', { name: 'Editar OS-Cancelled' })).toHaveLength(0);
  });

  it('lançamento pago ou parcial não oferece editar nem excluir', () => {
    const noop = vi.fn();
    render(<EntryList entries={[entry('Paid'), entry('PartiallyPaid'), entry('Open')]} type="Receivable" onPay={noop} onEdit={noop} onDelete={noop} />);
    expect(screen.queryAllByRole('button', { name: /^(Editar|Excluir) Lançamento (Paid|PartiallyPaid)$/ })).toHaveLength(0);
    expect(screen.getAllByRole('button', { name: 'Excluir Lançamento Open' }).length).toBeGreaterThan(0);
  });
});
