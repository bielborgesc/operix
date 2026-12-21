import { ArrowDownCircle, ArrowUpCircle, ChevronDown, LockKeyhole, Wallet } from 'lucide-react';
import { Button } from '@/components/ui/button';
import {
  DropdownMenu, DropdownMenuContent, DropdownMenuItem, DropdownMenuLabel, DropdownMenuSeparator, DropdownMenuTrigger,
} from '@/components/ui/dropdown-menu';
import type { CashMovementType } from '@/types';

interface CashActionsProps {
  canManageCash: boolean;
  /** "Caixa aberto em ... com ..."; the phone menu shows it because the page subtitle is hidden there. */
  sessionSummary: string;
  onMovement: (type: CashMovementType) => void;
  onClose: () => void;
}

/** Cash register actions: three buttons on wide screens, one "Caixa" menu on the phone. */
export default function CashActions({ canManageCash, sessionSummary, onMovement, onClose }: CashActionsProps) {
  return (
    <>
      <div className="hidden gap-2 sm:flex">
        {canManageCash && (
          <>
            <Button variant="outline" size="sm" onClick={() => onMovement('Withdrawal')}>
              <ArrowDownCircle size={14} className="mr-1.5" aria-hidden /> Sangria
            </Button>
            <Button variant="outline" size="sm" onClick={() => onMovement('Deposit')}>
              <ArrowUpCircle size={14} className="mr-1.5" aria-hidden /> Suprimento
            </Button>
          </>
        )}
        <Button variant="outline" size="sm" className="text-destructive" onClick={onClose}>
          <LockKeyhole size={14} className="mr-1.5" aria-hidden /> Fechar caixa
        </Button>
      </div>

      <DropdownMenu>
        <DropdownMenuTrigger asChild>
          <Button variant="outline" className="shrink-0 sm:hidden">
            <Wallet size={16} className="mr-1.5" aria-hidden /> Caixa <ChevronDown size={14} className="ml-1" aria-hidden />
          </Button>
        </DropdownMenuTrigger>
        <DropdownMenuContent align="end" className="w-64">
          <DropdownMenuLabel className="text-xs font-normal text-muted-foreground">{sessionSummary}</DropdownMenuLabel>
          <DropdownMenuSeparator />
          {canManageCash && (
            <>
              <DropdownMenuItem onSelect={() => onMovement('Withdrawal')}>
                <ArrowDownCircle size={14} aria-hidden /> Sangria
              </DropdownMenuItem>
              <DropdownMenuItem onSelect={() => onMovement('Deposit')}>
                <ArrowUpCircle size={14} aria-hidden /> Suprimento
              </DropdownMenuItem>
            </>
          )}
          <DropdownMenuItem onSelect={onClose} className="text-destructive focus:text-destructive">
            <LockKeyhole size={14} aria-hidden /> Fechar caixa
          </DropdownMenuItem>
        </DropdownMenuContent>
      </DropdownMenu>
    </>
  );
}
