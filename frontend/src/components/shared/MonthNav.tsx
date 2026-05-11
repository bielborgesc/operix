import { ChevronLeft, ChevronRight } from 'lucide-react';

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
  const now = new Date();
  const currentMonth = `${now.getFullYear()}-${String(now.getMonth() + 1).padStart(2, '0')}`;

  const [cy, cm] = currentMonth.split('-').map(Number);
  const [vy, vm] = value.split('-').map(Number);
  const diffMonths = (vy - cy) * 12 + (vm - cm);

  const canGoPrev = diffMonths > -monthsBehind;
  const canGoNext = diffMonths < monthsAhead;

  return (
    <div className="flex items-center gap-1">
      <button
        onClick={() => canGoPrev && onChange(addMonths(value, -1))}
        disabled={!canGoPrev}
        className="p-1.5 rounded hover:bg-muted disabled:opacity-30 disabled:cursor-not-allowed transition-colors"
        aria-label="Mês anterior"
      >
        <ChevronLeft size={16} />
      </button>
      <span className="text-sm font-medium w-36 text-center select-none">
        {formatLabel(value)}
      </span>
      <button
        onClick={() => canGoNext && onChange(addMonths(value, 1))}
        disabled={!canGoNext}
        className="p-1.5 rounded hover:bg-muted disabled:opacity-30 disabled:cursor-not-allowed transition-colors"
        aria-label="Próximo mês"
      >
        <ChevronRight size={16} />
      </button>
    </div>
  );
}
