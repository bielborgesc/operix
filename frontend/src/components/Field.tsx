import type { ReactNode } from 'react';
import { Label } from '@/components/ui/label';

interface FieldProps {
  /** id of the input; the error gets `${id}-error`, to be used in the input's aria-describedby. */
  id: string;
  label: string;
  error?: string;
  hint?: string;
  className?: string;
  children: ReactNode;
}

/** Label, input and the problem with it, right below the input. */
export default function Field({ id, label, error, hint, className, children }: FieldProps) {
  return (
    <div className={className}>
      <Label htmlFor={id}>{label}</Label>
      <div className="mt-1">{children}</div>
      {error ? (
        <p id={`${id}-error`} role="alert" className="mt-1 text-xs text-destructive">{error}</p>
      ) : hint ? (
        <p className="mt-1 text-xs text-muted-foreground">{hint}</p>
      ) : null}
    </div>
  );
}
