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
  PartiallyPaid: 'Parcial',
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
  WaitingParts: 'bg-yellow-100 text-yellow-800',
  Completed: 'bg-success/10 text-success',
  Cancelled: 'bg-muted text-muted-foreground',
  Paid: 'bg-success/10 text-success',
  Overdue: 'bg-destructive/10 text-destructive',
  PartiallyPaid: 'bg-purple-100 text-purple-700',
  Draft: 'bg-muted text-muted-foreground',
  Sent: 'bg-primary/10 text-primary',
  Approved: 'bg-success/10 text-success',
  Rejected: 'bg-destructive/10 text-destructive',
  Expired: 'bg-muted text-muted-foreground',
};

export function getStatusLabel(status: string): string {
  return STATUS_LABELS[status] ?? status;
}

/** Financial entries are masculine ("lançamento"): "Cancelado", not the service order's "Cancelada". */
export function getFinancialStatusLabel(status: string): string {
  return status === 'Cancelled' ? 'Cancelado' : getStatusLabel(status);
}

export function getStatusColor(status: string): string {
  return STATUS_COLORS[status] ?? 'bg-muted text-muted-foreground';
}

/**
 * Converts a number typed by the user to a JS float, accepting the pt-BR format
 * and the dot-decimal format that numeric keypads and pasted values produce.
 * "1.387,92" → 1387.92   "387,92" → 387.92   "10.5" → 10.5
 * "1.500"    → 1500 (dot followed by groups of three digits is a thousands separator)
 * ""         → 0
 */
export function parsePtBR(value: string): number {
  const text = value.trim().replace(/^R\$\s*/, '');
  if (!text) return 0;

  let normalized: string;
  if (text.includes(',')) {
    normalized = text.replace(/\./g, '').replace(',', '.');
  } else if (/^-?\d{1,3}(\.\d{3})+$/.test(text)) {
    normalized = text.replace(/\./g, '');
  } else {
    normalized = text;
  }

  const parsed = Number(normalized);
  return Number.isFinite(parsed) ? parsed : 0;
}

/** Rounds to a fixed number of decimal places (the API rejects fractions of a cent). */
export function roundTo(value: number, decimals: number): number {
  const factor = 10 ** decimals;
  return Math.round(value * factor) / factor;
}

/**
 * Stops typing after two digits past the decimal comma ("10,999" → "10,99").
 * A dot alone is ambiguous ("1.500" is fifteen hundred), so it is left alone
 * and the value is rounded to cents by `parseMoneyPtBR` instead.
 */
export function limitCents(text: string): string {
  const comma = text.lastIndexOf(',');
  if (comma === -1) return text;
  return text.slice(0, comma + 3);
}

/** Parses a pt-BR money text and rounds it to cents, the precision the API accepts. */
export function parseMoneyPtBR(value: string): number {
  return roundTo(parsePtBR(value), 2);
}

/**
 * Formats a JS number for display in pt-BR input fields.
 * 387.92 → "387,92"
 * 387    → "387,00"
 */
export function formatPtBR(value: number): string {
  return value.toLocaleString('pt-BR', { minimumFractionDigits: 2, maximumFractionDigits: 2 });
}

export function validateCPF(cpf: string): boolean {
  const d = cpf.replace(/\D/g, '');
  if (d.length !== 11 || /^(\d)\1+$/.test(d)) return false;
  let sum = 0;
  for (let i = 0; i < 9; i++) sum += +d[i] * (10 - i);
  let r = (sum * 10) % 11;
  if (r === 10 || r === 11) r = 0;
  if (r !== +d[9]) return false;
  sum = 0;
  for (let i = 0; i < 10; i++) sum += +d[i] * (11 - i);
  r = (sum * 10) % 11;
  if (r === 10 || r === 11) r = 0;
  return r === +d[10];
}

export function validateCNPJ(cnpj: string): boolean {
  const d = cnpj.replace(/\D/g, '');
  if (d.length !== 14 || /^(\d)\1+$/.test(d)) return false;
  const calc = (s: string, weights: number[]) =>
    weights.reduce((acc, w, i) => acc + +s[i] * w, 0);
  const mod = (n: number) => { const r = n % 11; return r < 2 ? 0 : 11 - r; };
  const w1 = [5, 4, 3, 2, 9, 8, 7, 6, 5, 4, 3, 2];
  const w2 = [6, 5, 4, 3, 2, 9, 8, 7, 6, 5, 4, 3, 2];
  return mod(calc(d, w1)) === +d[12] && mod(calc(d, w2)) === +d[13];
}

/** "Maria da Silva" → "MD". */
export function getInitials(name: string): string {
  return name
    .split(' ')
    .filter(Boolean)
    .slice(0, 2)
    .map((word) => word[0])
    .join('')
    .toUpperCase();
}
