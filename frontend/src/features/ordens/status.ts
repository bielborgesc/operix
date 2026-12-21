import { getStatusLabel } from '@/lib/utils';
import type { ServiceOrderStatus } from '@/types';

// ── Status transitions ────────────────────────────────────────────────────────
export const NEXT_STATUSES: Record<ServiceOrderStatus, ServiceOrderStatus[]> = {
  Open: ['InProgress', 'Cancelled'],
  InProgress: ['WaitingParts', 'Completed', 'Cancelled'],
  WaitingParts: ['InProgress', 'Cancelled'],
  Completed: [],
  Cancelled: [],
};

// Button text for each transition: actions, not the resulting status.
export function transitionLabel(from: ServiceOrderStatus, to: ServiceOrderStatus): string {
  switch (to) {
    case 'InProgress': return from === 'WaitingParts' ? 'Retomar' : 'Iniciar';
    case 'WaitingParts': return 'Aguardar peças';
    case 'Completed': return 'Concluir';
    case 'Cancelled': return 'Cancelar OS';
    default: return getStatusLabel(to);
  }
}

// Transitions that cannot be undone ask for confirmation first.
export const TERMINAL_CONFIRMATIONS: Partial<Record<ServiceOrderStatus, { title: string; description: string; confirmLabel: string; tone: 'default' | 'destructive' }>> = {
  Completed: {
    title: 'Concluir a OS?',
    description: 'A OS fica fechada para edição e o valor entra no Financeiro como conta a receber. Não dá para desfazer.',
    confirmLabel: 'Concluir',
    tone: 'default',
  },
  Cancelled: {
    title: 'Cancelar a OS?',
    description: 'A OS fica cancelada e não pode ser reaberta.',
    confirmLabel: 'Cancelar OS',
    tone: 'destructive',
  },
};

export const isClosed = (status: ServiceOrderStatus) => status === 'Completed' || status === 'Cancelled';
