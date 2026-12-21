import { useState, useEffect } from 'react';
import { Search, Plus } from 'lucide-react';
import { useQuery, useMutation, useQueryClient } from '@tanstack/react-query';
import { toast } from 'sonner';
import { useCompanyStore } from '@/stores/companyStore';
import { useSingleSubmit } from '@/hooks/useSingleSubmit';
import PageHeader from '@/components/PageHeader';
import QueryError from '@/components/QueryError';
import ConfirmDialog from '@/components/ConfirmDialog';
import EmptyState from '@/components/EmptyState';
import ListSkeleton from '@/components/ListSkeleton';
import Pagination from '@/components/Pagination';
import { Button } from '@/components/ui/button';
import { Input } from '@/components/ui/input';
import { Select, SelectContent, SelectItem, SelectTrigger, SelectValue } from '@/components/ui/select';
import api from '@/lib/axios';
import { getApiErrorMessage } from '@/lib/api-error';
import type { Quote, QuoteStatus, PagedResponse, CompanySettings } from '@/types';
import { TERMINAL_CONFIRMATIONS } from '@/features/orcamentos/status';
import { downloadQuotePdf } from '@/features/orcamentos/pdf';
import QuoteList from '@/features/orcamentos/components/QuoteList';
import QuoteDetailSheet from '@/features/orcamentos/components/QuoteDetailSheet';
import QuoteFormDialog from '@/features/orcamentos/components/QuoteFormDialog';

// ── Main component ────────────────────────────────────────────────────────────
export default function OrcamentosPage() {
  const qc = useQueryClient();
  const { companyId } = useCompanyStore();
  const [search, setSearch] = useState('');
  const [debouncedSearch, setDebouncedSearch] = useState('');
  const [statusFilter, setStatusFilter] = useState<string>('all');
  const [page, setPage] = useState(1);
  const [selectedQuote, setSelectedQuote] = useState<Quote | null>(null);
  const [drawerOpen, setDrawerOpen] = useState(false);
  const [modalOpen, setModalOpen] = useState(false);
  const [editQuote, setEditQuote] = useState<Quote | null>(null);
  const [duplicateFrom, setDuplicateFrom] = useState<Quote | null>(null);
  const [deleteId, setDeleteId] = useState<string | null>(null);
  const [pendingTransition, setPendingTransition] = useState<{ id: string; status: QuoteStatus } | null>(null);
  const [pdfLoading, setPdfLoading] = useState(false);

  useEffect(() => {
    const t = setTimeout(() => { setDebouncedSearch(search); setPage(1); }, 400);
    return () => clearTimeout(t);
  }, [search]);

  // ── Queries ──────────────────────────────────────────────────────────────────
  const { data, isLoading, isError, error, refetch } = useQuery({
    queryKey: ['quotes', companyId, debouncedSearch, statusFilter, page],
    queryFn: async () => {
      const res = await api.get<{ data: PagedResponse<Quote> }>('/api/quotes', {
        params: {
          search: debouncedSearch || undefined,
          status: statusFilter !== 'all' ? statusFilter : undefined,
          page, pageSize: 20,
        },
      });
      return res.data.data;
    },
    placeholderData: (prev) => prev,
  });

  // Loaded with the page so the defaults are ready when the form opens.
  const { data: settings } = useQuery({
    queryKey: ['settings', companyId],
    queryFn: async () => {
      const res = await api.get<{ data: CompanySettings }>(`/api/companies/${companyId}/settings`);
      return res.data.data;
    },
    enabled: !!companyId,
    retry: false,
  });

  // ── Mutations ─────────────────────────────────────────────────────────────────
  const invalidate = () => qc.invalidateQueries({ queryKey: ['quotes'] });

  const createMutation = useMutation({
    mutationFn: (body: object) => api.post('/api/quotes', body),
    onSuccess: () => { invalidate(); setModalOpen(false); setEditQuote(null); toast.success('Orçamento criado!'); },
    onError: (e) => toast.error(getApiErrorMessage(e, 'Erro ao salvar')),
  });

  const updateMutation = useMutation({
    mutationFn: ({ id, body }: { id: string; body: object }) => api.put(`/api/quotes/${id}`, body),
    onSuccess: () => { invalidate(); setModalOpen(false); setEditQuote(null); toast.success('Orçamento atualizado!'); },
    onError: (e) => toast.error(getApiErrorMessage(e, 'Erro ao salvar')),
  });

  const statusMutation = useMutation({
    mutationFn: ({ id, status }: { id: string; status: QuoteStatus }) =>
      api.patch<{ data: Quote }>(`/api/quotes/${id}/status`, { status }),
    onSuccess: (res, vars) => {
      invalidate();
      if (selectedQuote?.id === vars.id) setSelectedQuote(res.data.data);
      toast.success('Status atualizado!');
    },
    onError: (e) => toast.error(getApiErrorMessage(e, 'Transição inválida')),
  });

  const deleteMutation = useMutation({
    mutationFn: (id: string) => api.delete(`/api/quotes/${id}`),
    onSuccess: () => { invalidate(); setDeleteId(null); setDrawerOpen(false); toast.success('Orçamento removido!'); },
    onError: (e) => toast.error(getApiErrorMessage(e, 'Erro ao remover')),
  });

  const requestTransition = (id: string, status: QuoteStatus) => {
    if (TERMINAL_CONFIRMATIONS[status]) setPendingTransition({ id, status });
    else statusMutation.mutate({ id, status });
  };
  const transitionConfirmation = pendingTransition ? TERMINAL_CONFIRMATIONS[pendingTransition.status] : undefined;

  const isSaving = createMutation.isPending || updateMutation.isPending;
  const submitOnce = useSingleSubmit(isSaving);

  const downloadPdf = async (quote: Quote) => {
    setPdfLoading(true);
    try {
      await downloadQuotePdf(quote);
    } catch {
      toast.error('Não foi possível gerar o PDF. Tente de novo.');
    } finally {
      setPdfLoading(false);
    }
  };

  const openDrawer = (q: Quote) => { setSelectedQuote(q); setDrawerOpen(true); };
  const openCreate = () => { setEditQuote(null); setDuplicateFrom(null); setModalOpen(true); };
  const openEdit = (q: Quote) => { setEditQuote(q); setDuplicateFrom(null); setModalOpen(true); };
  const openDuplicate = (q: Quote) => { setEditQuote(null); setDuplicateFrom(q); setModalOpen(true); };

  const hasFilters = debouncedSearch !== '' || statusFilter !== 'all';
  const clearFilters = () => { setSearch(''); setDebouncedSearch(''); setStatusFilter('all'); setPage(1); };

  const quotes = data?.items ?? [];
  const totalPages = data?.totalPages ?? 1;

  return (
    <div>
      <PageHeader
        title="Orçamentos"
        subtitle="Crie e envie propostas para seus clientes"
        action={
          <Button onClick={openCreate} className="shrink-0 bg-accent text-accent-foreground hover:bg-accent/90">
            <Plus size={16} className="mr-1" aria-hidden /> Novo orçamento
          </Button>
        }
      />

      {/* Filters */}
      <div className="flex flex-col sm:flex-row gap-3 mb-4">
        <div className="relative flex-1">
          <Search size={16} className="absolute left-3 top-1/2 -translate-y-1/2 text-muted-foreground" aria-hidden />
          <Input type="search" aria-label="Buscar orçamento" placeholder="Buscar por cliente..." value={search} onChange={(e) => setSearch(e.target.value)} className="pl-9" />
        </div>
        <Select value={statusFilter} onValueChange={(v) => { setStatusFilter(v); setPage(1); }}>
          <SelectTrigger className="w-full sm:w-48" aria-label="Filtrar por status"><SelectValue placeholder="Status" /></SelectTrigger>
          <SelectContent>
            <SelectItem value="all">Todos os status</SelectItem>
            <SelectItem value="Draft">Rascunho</SelectItem>
            <SelectItem value="Sent">Enviado</SelectItem>
            <SelectItem value="Approved">Aprovado</SelectItem>
            <SelectItem value="Rejected">Rejeitado</SelectItem>
            <SelectItem value="Expired">Expirado</SelectItem>
          </SelectContent>
        </Select>
      </div>

      {isLoading ? (
        <ListSkeleton />
      ) : isError ? (
        <QueryError error={error} onRetry={() => refetch()} what="os orçamentos" />
      ) : quotes.length === 0 ? (
        hasFilters ? (
          <EmptyState message="Nenhum orçamento encontrado para os filtros aplicados." actionLabel="Limpar filtros" onAction={clearFilters} />
        ) : (
          <EmptyState message="Nenhum orçamento ainda. Crie o primeiro!" actionLabel="Novo orçamento" onAction={openCreate} />
        )
      ) : (
        <QuoteList
          quotes={quotes}
          isDownloading={pdfLoading}
          onOpen={openDrawer}
          onEdit={openEdit}
          onDuplicate={openDuplicate}
          onDownload={downloadPdf}
          onDelete={(q) => setDeleteId(q.id)}
        />
      )}

      <Pagination page={page} totalPages={totalPages} onPageChange={setPage} />

      <QuoteDetailSheet
        quote={selectedQuote}
        open={drawerOpen}
        onOpenChange={setDrawerOpen}
        isChangingStatus={statusMutation.isPending}
        isDownloading={pdfLoading}
        onTransition={(status) => selectedQuote && requestTransition(selectedQuote.id, status)}
        onDownload={() => selectedQuote && downloadPdf(selectedQuote)}
        onDuplicate={() => { if (selectedQuote) { setDrawerOpen(false); openDuplicate(selectedQuote); } }}
        onEdit={() => { if (selectedQuote) { setDrawerOpen(false); openEdit(selectedQuote); } }}
        onDelete={() => selectedQuote && setDeleteId(selectedQuote.id)}
      />

      {/* ── Create / Edit Modal ──────────────────────────────────────────────── */}
      <QuoteFormDialog
        open={modalOpen}
        onClose={() => { setModalOpen(false); setEditQuote(null); setDuplicateFrom(null); }}
        editQuote={editQuote}
        duplicateFrom={duplicateFrom}
        settings={settings}
        onSubmit={(body) => submitOnce(() => {
          if (editQuote) updateMutation.mutate({ id: editQuote.id, body });
          else createMutation.mutate(body);
        })}
        isPending={isSaving}
      />

      <ConfirmDialog
        open={!!deleteId}
        onClose={() => setDeleteId(null)}
        onConfirm={() => deleteMutation.mutate(deleteId!)}
        title="Remover orçamento?"
        description="O rascunho será apagado. Não dá para desfazer."
        confirmLabel="Remover"
      />

      {transitionConfirmation && pendingTransition && (
        <ConfirmDialog
          open
          onClose={() => setPendingTransition(null)}
          onConfirm={() => { statusMutation.mutate(pendingTransition); setPendingTransition(null); }}
          title={transitionConfirmation.title}
          description={transitionConfirmation.description}
          confirmLabel={transitionConfirmation.confirmLabel}
          tone={transitionConfirmation.tone}
        />
      )}
    </div>
  );
}
