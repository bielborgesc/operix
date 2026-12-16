import { AlertCircle } from 'lucide-react';
import { Button } from '@/components/ui/button';
import { getApiErrorMessage } from '@/lib/api-error';

interface QueryErrorProps {
  error: unknown;
  onRetry: () => void;
  /** What failed to load, e.g. "as ordens de serviço". */
  what: string;
}

/** Shown in place of a list or page when loading it failed, so a failure never looks like "nothing here". */
export default function QueryError({ error, onRetry, what }: QueryErrorProps) {
  return (
    <div role="alert" className="flex flex-col items-center justify-center py-16 text-center gap-3">
      <AlertCircle size={28} className="text-destructive" />
      <div>
        <p className="font-medium text-foreground">Não foi possível carregar {what}.</p>
        <p className="text-sm text-muted-foreground mt-1">{getApiErrorMessage(error)}</p>
      </div>
      <Button variant="outline" size="sm" onClick={onRetry}>Tentar novamente</Button>
    </div>
  );
}
