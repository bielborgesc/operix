import { cn, getStatusLabel, getStatusColor } from '@/lib/utils';

/** `label` overrides the default text, e.g. for financial statuses. */
export default function StatusBadge({ status, label }: { status: string; label?: string }) {
  return (
    <span className={cn("inline-flex items-center px-2.5 py-0.5 rounded-full text-xs font-medium", getStatusColor(status))}>
      {label ?? getStatusLabel(status)}
    </span>
  );
}
