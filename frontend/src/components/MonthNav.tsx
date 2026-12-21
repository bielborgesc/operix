import { ChevronLeft, ChevronRight } from 'lucide-react';
import { currentMonthValue } from '@/lib/date';

interface MonthNavProps {
  value: string; // "YYYY-MM"
  onChange: (value: string) => void;
  monthsAhead?: number; // max months into the future (default: 3)
  monthsBehind?: number; // max months into the past (default: 11)
}

function addMonths(yearMonth: string, delta: number): string {
  const [y, m] = yearMonth.split('-').map(Number);
  const d = new Date(y, m - 1 + delta, 1);
  return `${d.getFullYear()}-${String(d.getMonth() + 1).padStart(2, '0')}`;
}

function formatLabel(yearMonth: string): string {
  const [y, m] = yearMonth.split('-').map(Number);
  const label = new Date(y, m - 1, 1).toLocaleDateString('pt-BR', { month: 'long', year: 'numeric' });
  return label.charAt(0).toUpperCase() + label.slice(1);
}

export default function MonthNav({ value, onChange, monthsAhead = 3, monthsBehind = 11 }: MonthNavProps) {
  const currentMonth = currentMonthValue();

  const [cy, cm] = currentMonth.split('-').map(Number);
  const [vy, vm] = value.split('-').map(Number);
  const diffMonths = (vy - cy) * 12 + (vm - cm);

  const canGoPrev = diffMonths > -monthsBehind;
  const canGoNext = diffMonths < monthsAhead;

  return (
    <div className="flex items-center justify-between gap-1 sm:justify-center">
      <button
        onClick={() => canGoPrev && onChange(addMonths(value, -1))}
        disabled={!canGoPrev}
        type="button"
        className="inline-flex h-10 w-10 items-center justify-center rounded-md transition-colors hover:bg-muted focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-ring disabled:cursor-not-allowed disabled:opacity-30"
        aria-label="Mês anterior"
      >
        <ChevronLeft size={16} aria-hidden />
      </button>
      <span className="w-36 select-none text-center text-sm font-medium" aria-live="polite">
        {formatLabel(value)}
      </span>
      <button
        onClick={() => canGoNext && onChange(addMonths(value, 1))}
        disabled={!canGoNext}
        type="button"
        className="inline-flex h-10 w-10 items-center justify-center rounded-md transition-colors hover:bg-muted focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-ring disabled:cursor-not-allowed disabled:opacity-30"
        aria-label="Próximo mês"
      >
        <ChevronRight size={16} aria-hidden />
      </button>
    </div>
  );
}
