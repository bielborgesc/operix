import type { QuoteStatus } from '@/types';

// ── Status transitions ────────────────────────────────────────────────────────
export const NEXT_STATUSES: Record<QuoteStatus, QuoteStatus[]> = {
  Draft: ['Sent'],
  Sent: ['Approved', 'Rejected'],
  Approved: [],
  Rejected: [],
  Expired: [],
};

export const TRANSITION_LABELS: Partial<Record<QuoteStatus, string>> = {
  Sent: 'Marcar como enviado',
  Approved: 'Aprovar',
  Rejected: 'Recusar',
};

// Approving or rejecting cannot be undone, so it asks for confirmation first.
export const TERMINAL_CONFIRMATIONS: Partial<Record<QuoteStatus, { title: string; description: string; confirmLabel: string; tone: 'default' | 'destructive' }>> = {
  Approved: {
    title: 'Aprovar o orçamento?',
    description: 'O orçamento fica fechado para edição. Se a criação automática de OS estiver ligada em Configurações, uma OS será criada.',
    confirmLabel: 'Aprovar',
    tone: 'default',
  },
  Rejected: {
    title: 'Recusar o orçamento?',
    description: 'O orçamento fica marcado como recusado e não pode mais ser aprovado.',
    confirmLabel: 'Recusar',
    tone: 'destructive',
  },
};
