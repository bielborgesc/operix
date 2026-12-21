import type { LucideIcon } from 'lucide-react';
import { cn } from '@/lib/utils';

interface IconButtonProps {
  icon: LucideIcon;
  /** Read by screen readers and shown as a tooltip. */
  label: string;
  onClick: () => void;
  tone?: 'default' | 'destructive' | 'success';
  disabled?: boolean;
}

/** Button with only an icon. The label is required so it is never silent for screen readers. */
export default function IconButton({ icon: Icon, label, onClick, tone = 'default', disabled }: IconButtonProps) {
  return (
    <button
      type="button"
      aria-label={label}
      title={label}
      disabled={disabled}
      onClick={(e) => { e.stopPropagation(); onClick(); }}
      className={cn(
        'inline-flex h-10 w-10 items-center justify-center rounded-md transition-colors hover:bg-muted focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-ring disabled:pointer-events-none disabled:opacity-50',
        tone === 'destructive' ? 'text-destructive' : tone === 'success' ? 'text-success' : 'text-muted-foreground hover:text-foreground',
      )}
    >
      <Icon size={16} aria-hidden />
    </button>
  );
}
