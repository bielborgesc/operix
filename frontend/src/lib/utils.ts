import { clsx, type ClassValue } from "clsx";
import { twMerge } from "tailwind-merge";

export function cn(...inputs: ClassValue[]) {
  return twMerge(clsx(inputs));
}

export function formatCurrency(value: number): string {
  return value.toLocaleString('pt-BR', { style: 'currency', currency: 'BRL' });
}

const STATUS_LABELS: Record<string, string> = {
  // Service Order
  Open: 'Aberta',
  InProgress: 'Em andamento',
  WaitingParts: 'Aguardando peças',
  Completed: 'Concluída',
  Cancelled: 'Cancelada',
  // Financial
  Paid: 'Pago',
  Overdue: 'Vencido',
  // Quote
  Draft: 'Rascunho',
  Sent: 'Enviado',
  Approved: 'Aprovado',
  Rejected: 'Rejeitado',
  Expired: 'Expirado',
};

const STATUS_COLORS: Record<string, string> = {
  Open: 'bg-primary/10 text-primary',
  InProgress: 'bg-accent/10 text-accent',
  WaitingParts: 'bg-yellow-100 text-yellow-700',
  Completed: 'bg-success/10 text-success',
  Cancelled: 'bg-muted text-muted-foreground',
  Paid: 'bg-success/10 text-success',
  Overdue: 'bg-destructive/10 text-destructive',
  Draft: 'bg-muted text-muted-foreground',
  Sent: 'bg-primary/10 text-primary',
  Approved: 'bg-success/10 text-success',
  Rejected: 'bg-destructive/10 text-destructive',
  Expired: 'bg-muted text-muted-foreground',
};

export function getStatusLabel(status: string): string {
  return STATUS_LABELS[status] ?? status;
}

export function getStatusColor(status: string): string {
  return STATUS_COLORS[status] ?? 'bg-muted text-muted-foreground';
}
