import { useEffect, useState } from 'react';
import { useMutation, useQuery } from '@tanstack/react-query';
import { toast } from 'sonner';
import QueryError from '@/components/QueryError';
import MoneyInput from '@/components/MoneyInput';
import { Button } from '@/components/ui/button';
import { Label } from '@/components/ui/label';
import { Skeleton } from '@/components/ui/skeleton';
import { Dialog, DialogContent, DialogDescription, DialogHeader, DialogTitle } from '@/components/ui/dialog';
import api from '@/lib/axios';
import { getApiErrorMessage } from '@/lib/api-error';
import { cn, formatCurrency, parseMoneyPtBR } from '@/lib/utils';
import { usePermissions } from '@/hooks/use-permissions';
import { useSingleSubmit } from '@/hooks/useSingleSubmit';
import type { CashRegisterReport, CashRegisterSession } from '@/types';

function ReportRow({ label, value, className }: { label: string; value: string; className?: string }) {
  return (
    <div className={cn('flex justify-between gap-4', className)}>
      <span className="text-muted-foreground">{label}</span>
      <span>{value}</span>
    </div>
  );
}

function CashReportSummary({ report }: { report: CashRegisterReport }) {
  return (
    <div className="rounded-lg border bg-muted/30 p-4 space-y-2 text-sm">
      <ReportRow
        label={`Vendas (${report.saleCount})`}
        value={formatCurrency(report.totalSales)}
        className="font-semibold [&>span:first-child]:text-foreground"
      />
      <ReportRow label="Dinheiro" value={formatCurrency(report.totalByCash)} />
      <ReportRow label="Cartão" value={formatCurrency(report.totalByCard)} />
      <ReportRow label="Pix" value={formatCurrency(report.totalByPix)} />
      <ReportRow label="Sangrias" value={`− ${formatCurrency(report.totalWithdrawals)}`} className="border-t pt-2" />
      <ReportRow label="Suprimentos" value={`+ ${formatCurrency(report.totalDeposits)}`} />
      <ReportRow
        label="Dinheiro esperado na gaveta"
        value={formatCurrency(report.expectedCashBalance)}
        className="border-t pt-2 font-semibold [&>span:first-child]:text-foreground"
      />
    </div>
  );
}

function CashDifference({ report, declared }: { report: CashRegisterReport; declared: string }) {
  if (declared === '') return null;
  const difference = parseMoneyPtBR(declared) - report.expectedCashBalance;

  return (
    <p
      role="status"
      className={cn(
        'rounded-lg px-4 py-3 text-sm font-medium flex justify-between border',
        difference === 0 ? 'bg-success/10 border-success/30' : difference > 0 ? 'bg-primary/10 border-primary/30' : 'bg-destructive/10 border-destructive/30',
      )}
    >
      <span>Diferença</span>
      <span>
        {difference > 0 ? '+' : ''}{formatCurrency(difference)}
        {difference > 0 ? ' (sobra)' : difference < 0 ? ' (falta)' : ''}
      </span>
    </p>
  );
}

export default function CloseCashDialog({ open, session, onClose, onClosed }: {
  open: boolean;
  session: CashRegisterSession;
  onClose: () => void;
  onClosed: () => void;
}) {
  // Technicians close the register by counting the drawer, without seeing the totals.
  const { canManageCash } = usePermissions();
  const [declared, setDeclared] = useState('');

  const reportQuery = useQuery({
    queryKey: ['cash-register-report', session.id],
    queryFn: async () => {
      const res = await api.get<{ data: CashRegisterReport }>(`/api/cash-register/${session.id}/report`);
      return res.data.data;
    },
    enabled: open && canManageCash,
  });

  useEffect(() => { if (open) setDeclared(''); }, [open]);

  const closeMutation = useMutation({
    mutationFn: () => api.post('/api/cash-register/close', { closingAmount: parseMoneyPtBR(declared) }),
    onSuccess: () => {
      toast.success('Caixa fechado.');
      onClosed();
    },
    onError: (e) => toast.error(getApiErrorMessage(e, 'Erro ao fechar o caixa.')),
  });
  const submitOnce = useSingleSubmit(closeMutation.isPending);

  const renderBody = () => {
    if (canManageCash && reportQuery.isLoading) {
      return <div className="space-y-2">{[1, 2, 3, 4].map((i) => <Skeleton key={i} className="h-7 w-full" />)}</div>;
    }
    if (canManageCash && reportQuery.isError) {
      return <QueryError error={reportQuery.error} onRetry={() => reportQuery.refetch()} what="o resumo do caixa" />;
    }
    return (
      <form className="space-y-4" onSubmit={(e) => { e.preventDefault(); submitOnce(() => closeMutation.mutateAsync()); }}>
        {reportQuery.data && <CashReportSummary report={reportQuery.data} />}

        <div>
          <Label htmlFor="close-declared">Dinheiro contado na gaveta</Label>
          <MoneyInput id="close-declared" value={declared} onChange={(e) => setDeclared(e.target.value)} className="mt-1" autoFocus />
        </div>

        {reportQuery.data && <CashDifference report={reportQuery.data} declared={declared} />}

        <div className="flex justify-end gap-2">
          <Button type="button" variant="outline" onClick={onClose}>Voltar</Button>
          <Button
            type="submit"
            disabled={closeMutation.isPending || declared === ''}
            className="bg-destructive text-destructive-foreground hover:bg-destructive/90"
          >
            {closeMutation.isPending ? 'Fechando...' : 'Fechar caixa'}
          </Button>
        </div>
      </form>
    );
  };

  return (
    <Dialog open={open} onOpenChange={(isOpen) => { if (!isOpen) onClose(); }}>
      <DialogContent className="max-w-lg max-h-[90vh] overflow-y-auto">
        <DialogHeader>
          <DialogTitle>Fechar caixa</DialogTitle>
          <DialogDescription>
            {canManageCash ? 'Confira os valores e conte o dinheiro da gaveta.' : 'Conte o dinheiro da gaveta e informe o valor.'}
            {' '}Depois de fechado, o caixa não reabre e as vendas dele não podem mais ser canceladas.
          </DialogDescription>
        </DialogHeader>
        {renderBody()}
      </DialogContent>
    </Dialog>
  );
}
