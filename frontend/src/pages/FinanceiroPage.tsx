import { useState, useEffect } from 'react';
import { Plus, Search } from 'lucide-react';
import { useQuery, useMutation, useQueryClient } from '@tanstack/react-query';
import { useCompanyStore } from '@/stores/companyStore';
import PageHeader from '@/components/PageHeader';
import QueryError from '@/components/QueryError';
import EmptyState from '@/components/EmptyState';
import ListSkeleton from '@/components/ListSkeleton';
import Pagination from '@/components/Pagination';
import ConfirmDialog from '@/components/ConfirmDialog';
import { Button } from '@/components/ui/button';
import { Input } from '@/components/ui/input';
import { Label } from '@/components/ui/label';
import { Select, SelectContent, SelectItem, SelectTrigger, SelectValue } from '@/components/ui/select';
import { Dialog, DialogContent, DialogHeader, DialogTitle } from '@/components/ui/dialog';
import { cn, formatCurrency, parseMoneyPtBR, parsePtBR, formatPtBR } from '@/lib/utils';
import { currentMonthValue, monthToDateRange } from '@/lib/date';
import MonthNav from '@/components/shared/MonthNav';
import { toast } from 'sonner';
import { useSingleSubmit } from '@/hooks/useSingleSubmit';
import MoneyInput from '@/components/MoneyInput';
import api from '@/lib/axios';
import { getApiErrorMessage } from '@/lib/api-error';
import type { FinancialEntry, FinancialEntryType, FinancialSummary, PagedResponse } from '@/types';
import EntryList from '@/features/financeiro/components/EntryList';
import EntryFormDialog from '@/features/financeiro/components/EntryFormDialog';

export default function FinanceiroPage() {
  const qc = useQueryClient();
  const { companyId } = useCompanyStore();
  const [tab, setTab] = useState<FinancialEntryType>('Receivable');
  const [statusFilter, setStatusFilter] = useState<string>('all');
  const [monthFilter, setMonthFilter] = useState<string>(currentMonthValue);
  const [page, setPage] = useState(1);
  const [search, setSearch] = useState('');
  const [debouncedSearch, setDebouncedSearch] = useState('');
  const [modalOpen, setModalOpen] = useState(false);
  const [editEntry, setEditEntry] = useState<FinancialEntry | null>(null);
  const [deleteId, setDeleteId] = useState<string | null>(null);

  // Payment modal state
  const [payEntry, setPayEntry] = useState<FinancialEntry | null>(null);
  const [payModalOpen, setPayModalOpen] = useState(false);
  const [payAmount, setPayAmount] = useState('');

  // Reset page when tab or month changes
  useEffect(() => { setPage(1); setStatusFilter('all'); }, [tab]);
  useEffect(() => { setPage(1); }, [monthFilter]);
  useEffect(() => {
    const t = setTimeout(() => { setDebouncedSearch(search.trim()); setPage(1); }, 400);
    return () => clearTimeout(t);
  }, [search]);

  // ── Queries ──────────────────────────────────────────────────────────────────
  const { data, isLoading, isError, error, refetch } = useQuery({
    queryKey: ['financial', companyId, tab, statusFilter, monthFilter, debouncedSearch, page],
    queryFn: async () => {
      const { startDate, endDate } = monthToDateRange(monthFilter);
      const res = await api.get<{ data: PagedResponse<FinancialEntry> }>('/api/financial', {
        params: {
          type: tab,
          status: statusFilter !== 'all' ? statusFilter : undefined,
          startDate,
          endDate,
          search: debouncedSearch || undefined,
          page, pageSize: 30,
        },
      });
      return res.data.data;
    },
    placeholderData: (prev) => prev,
  });

  const { data: summary, isError: summaryFailed } = useQuery({
    queryKey: ['financial', 'summary', companyId, tab, statusFilter, monthFilter, debouncedSearch],
    queryFn: async () => {
      const { startDate, endDate } = monthToDateRange(monthFilter);
      const res = await api.get<{ data: FinancialSummary }>('/api/financial/summary', {
        params: { type: tab, status: statusFilter !== 'all' ? statusFilter : undefined, startDate, endDate, search: debouncedSearch || undefined },
      });
      return res.data.data;
    },
    placeholderData: (prev) => prev,
  });

  // ── Mutations ─────────────────────────────────────────────────────────────────
  const invalidate = () => qc.invalidateQueries({ queryKey: ['financial'] });

  const createMutation = useMutation({
    mutationFn: (body: object) => api.post('/api/financial', body),
    onSuccess: () => { invalidate(); setModalOpen(false); setEditEntry(null); toast.success('Lançamento criado!'); },
    onError: (e) => toast.error(getApiErrorMessage(e, 'Erro ao salvar')),
  });

  const updateMutation = useMutation({
    mutationFn: ({ id, body }: { id: string; body: object }) => api.put(`/api/financial/${id}`, body),
    onSuccess: () => { invalidate(); setModalOpen(false); setEditEntry(null); toast.success('Lançamento atualizado!'); },
    onError: (e) => toast.error(getApiErrorMessage(e, 'Erro ao salvar')),
  });

  const payMutation = useMutation({
    mutationFn: ({ id, paidAmount }: { id: string; paidAmount: number | null }) =>
      api.patch(`/api/financial/${id}/pay`, paidAmount !== null ? { paidAmount } : {}),
    onSuccess: () => {
      invalidate();
      setPayModalOpen(false);
      setPayEntry(null);
      toast.success('Lançamento atualizado!');
    },
    onError: (e) => toast.error(getApiErrorMessage(e, 'Erro')),
  });

  const deleteMutation = useMutation({
    mutationFn: (id: string) => api.delete(`/api/financial/${id}`),
    onSuccess: () => { invalidate(); setDeleteId(null); toast.success('Lançamento removido!'); },
    onError: (e) => toast.error(getApiErrorMessage(e, 'Erro ao remover')),
  });

  const isSaving = createMutation.isPending || updateMutation.isPending;
  const submitOnce = useSingleSubmit(isSaving);
  const payOnce = useSingleSubmit(payMutation.isPending);

  const openEdit = (e: FinancialEntry) => { setEditEntry(e); setModalOpen(true); };
  const clearFilters = () => { setSearch(''); setDebouncedSearch(''); setStatusFilter('all'); setPage(1); };

  // Opens the "mark as paid" confirmation modal
  const openPayModal = (e: FinancialEntry) => {
    setPayEntry(e);
    setPayAmount(formatPtBR(e.amount));
    setPayModalOpen(true);
  };

  const handleConfirmPay = () => {
    if (!payEntry) return;
    const entered = parseMoneyPtBR(payAmount);
    if (entered <= 0) { toast.error('Informe um valor válido'); return; }
    // If the user entered the full amount (or more), send null so backend marks as Paid
    const isFullPayment = entered >= payEntry.amount;
    const paidAmount = isFullPayment ? null : entered;
    payOnce(() => payMutation.mutate({ id: payEntry.id, paidAmount }));
  };

  const entries = data?.items ?? [];
  const totalPages = data?.totalPages ?? 1;

  // Totals come from the backend so they cover the whole period, not just this page.
  const summaryValue = (value: number | undefined) =>
    summaryFailed ? '—' : value === undefined ? '...' : formatCurrency(value);

  // Derived values for partial payment preview
  const payAmountParsed = parsePtBR(payAmount);
  const payRemainder = payEntry ? Math.max(0, payEntry.amount - payAmountParsed) : 0;
  const isPartialInput = payEntry !== null && payAmountParsed > 0 && payAmountParsed < payEntry.amount;

  return (
    <div>
      <PageHeader
        title="Financeiro"
        subtitle="Acompanhe entradas e saídas do seu negócio"
        action={
          <Button onClick={() => { setEditEntry(null); setModalOpen(true); }} className="shrink-0 bg-accent text-accent-foreground hover:bg-accent/90">
            <Plus size={16} className="mr-1" aria-hidden /> Novo lançamento
          </Button>
        }
      />

      {/* Tabs */}
      <div role="tablist" aria-label="Tipo de conta" className="flex gap-2 mb-4">
        {(['Receivable', 'Payable'] as const).map((t) => (
          <button
            key={t}
            type="button"
            role="tab"
            aria-selected={tab === t}
            onClick={() => setTab(t)}
            className={cn(
              "px-4 py-2 rounded-md text-sm font-medium transition-colors",
              tab === t ? "bg-primary text-primary-foreground" : "bg-muted text-muted-foreground hover:bg-muted/80",
            )}
          >
            {t === 'Receivable' ? 'Contas a Receber' : 'Contas a Pagar'}
          </button>
        ))}
      </div>

      {/* Summary cards */}
      <div className="mb-6 grid grid-cols-1 gap-2 sm:grid-cols-3 sm:gap-4">
        <div className="flex min-w-0 items-baseline justify-between gap-3 rounded-lg bg-card px-4 py-3 shadow-sm sm:block sm:p-4 border-l-4 border-l-accent ">
          <p className="truncate text-sm text-muted-foreground">Em aberto</p>
          <p className="truncate text-base font-bold tabular-nums sm:mt-1 sm:text-xl">{summaryValue(summary?.openAmount)}</p>
        </div>
        <div className="flex min-w-0 items-baseline justify-between gap-3 rounded-lg bg-card px-4 py-3 shadow-sm sm:block sm:p-4 border-l-4 border-l-success ">
          <p className="truncate text-sm text-muted-foreground">{tab === 'Receivable' ? 'Recebido' : 'Pago'}</p>
          <p className="truncate text-base font-bold tabular-nums sm:mt-1 sm:text-xl">{summaryValue(summary?.receivedAmount)}</p>
        </div>
        <div className="flex min-w-0 items-baseline justify-between gap-3 rounded-lg bg-card px-4 py-3 shadow-sm sm:block sm:p-4 border-l-4 border-l-destructive ">
          <p className="truncate text-sm text-muted-foreground">Vencidos</p>
          <p className="truncate text-base font-bold tabular-nums sm:mt-1 sm:text-xl">{summaryValue(summary?.overdueAmount)}</p>
        </div>
      </div>

      {/* Filters */}
      <div className="mb-4 flex flex-col flex-wrap gap-3 sm:flex-row sm:items-center">
        <div className="relative min-w-[200px] flex-1">
          <Search size={16} className="absolute left-3 top-1/2 -translate-y-1/2 text-muted-foreground" aria-hidden />
          <Input
            type="search"
            aria-label="Buscar lançamentos"
            placeholder={tab === 'Receivable' ? 'Buscar por descrição ou cliente...' : 'Buscar por descrição ou fornecedor...'}
            value={search}
            onChange={(e) => setSearch(e.target.value)}
            className="pl-9"
          />
        </div>
        <MonthNav value={monthFilter} onChange={(v) => { setMonthFilter(v); setPage(1); }} />
        <Select value={statusFilter} onValueChange={(v) => { setStatusFilter(v); setPage(1); }}>
          <SelectTrigger className="w-full sm:w-48" aria-label="Filtrar por status"><SelectValue /></SelectTrigger>
          <SelectContent>
            <SelectItem value="all">Todos os status</SelectItem>
            <SelectItem value="Open">Em aberto</SelectItem>
            <SelectItem value="Overdue">Vencidos</SelectItem>
            <SelectItem value="Paid">Pagos</SelectItem>
            <SelectItem value="PartiallyPaid">Parcial</SelectItem>
            <SelectItem value="Cancelled">Cancelados</SelectItem>
          </SelectContent>
        </Select>
      </div>

      {isLoading ? (
        <ListSkeleton />
      ) : isError ? (
        <QueryError error={error} onRetry={() => refetch()} what="os lançamentos" />
      ) : entries.length === 0 ? (
        debouncedSearch || statusFilter !== 'all' ? (
          <EmptyState
            message={debouncedSearch ? `Nenhum lançamento encontrado para "${debouncedSearch}".` : 'Nenhum lançamento encontrado para os filtros aplicados.'}
            actionLabel="Limpar filtros"
            onAction={clearFilters}
          />
        ) : (
          <EmptyState message="Nenhum lançamento neste mês." actionLabel="Novo lançamento" onAction={() => { setEditEntry(null); setModalOpen(true); }} />
        )
      ) : (
        <EntryList entries={entries} type={tab} onPay={openPayModal} onEdit={openEdit} onDelete={(e) => setDeleteId(e.id)} />
      )}

      <Pagination page={page} totalPages={totalPages} onPageChange={setPage} />

      {/* ── Create / edit modal ──────────────────────────────────────────────── */}
      <EntryFormDialog
        open={modalOpen}
        defaultType={tab}
        editEntry={editEntry}
        onClose={() => { setModalOpen(false); setEditEntry(null); }}
        onSubmit={(body) => submitOnce(() => {
          if (editEntry) updateMutation.mutate({ id: editEntry.id, body });
          else createMutation.mutate(body);
        })}
        isPending={isSaving}
      />

      {/* ── Payment modal ────────────────────────────────────────── */}
      <Dialog open={payModalOpen} onOpenChange={(v) => { if (!v) { setPayModalOpen(false); setPayEntry(null); } }}>
        <DialogContent className="sm:max-w-sm">
          <DialogHeader>
            <DialogTitle>
              {tab === 'Receivable' ? 'Registrar recebimento' : 'Registrar pagamento'}
            </DialogTitle>
          </DialogHeader>
          <div className="space-y-4">
            <p className="text-sm text-muted-foreground">Quanto foi {tab === 'Receivable' ? 'recebido' : 'pago'}?</p>
            <div>
              <Label htmlFor="pay-amount">Valor (R$)</Label>
              <MoneyInput
                id="pay-amount"
                aria-describedby="pay-amount-hint"
                className="mt-1"
                value={payAmount}
                onChange={(e) => setPayAmount(e.target.value)}
              />
              <p id="pay-amount-hint" className="text-xs text-muted-foreground mt-1">
                Informe o valor {tab === 'Receivable' ? 'recebido' : 'pago'}. Se for menor que o total, o saldo será gerado automaticamente.
              </p>
            </div>

            {/* Partial payment warning */}
            {isPartialInput && (
              <div className="bg-orange-50 border border-orange-200 rounded-md px-3 py-2 text-sm text-orange-700">
                Um novo lançamento de{' '}
                <span className="font-semibold">{formatCurrency(payRemainder)}</span>{' '}
                será criado com o saldo restante.
              </div>
            )}

            <div className="flex gap-2">
              <Button variant="outline" className="flex-1" onClick={() => { setPayModalOpen(false); setPayEntry(null); }}>
                Cancelar
              </Button>
              <Button
                className="flex-1"
                onClick={handleConfirmPay}
                disabled={payMutation.isPending || parsePtBR(payAmount) <= 0}
              >
                {payMutation.isPending ? 'Salvando...' : 'Confirmar'}
              </Button>
            </div>
          </div>
        </DialogContent>
      </Dialog>

      <ConfirmDialog
        open={!!deleteId}
        onClose={() => setDeleteId(null)}
        onConfirm={() => deleteMutation.mutate(deleteId!)}
        title="Excluir lançamento?"
        description="O lançamento será apagado. Não dá para desfazer."
        confirmLabel="Excluir"
      />
    </div>
  );
}
