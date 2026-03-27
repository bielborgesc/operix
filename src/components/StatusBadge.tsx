import { cn } from '@/lib/utils';
import { getStatusLabel, getStatusColor } from '@/lib/dummy-data';

export default function StatusBadge({ status }: { status: string }) {
  return (
    <span className={cn("inline-flex items-center px-2.5 py-0.5 rounded-full text-xs font-medium", getStatusColor(status))}>
      {getStatusLabel(status)}
    </span>
  );
}
