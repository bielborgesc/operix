import { useState, useEffect } from 'react';
import { useSearchParams } from 'react-router-dom';
import { Search, Plus } from 'lucide-react';
import { useQuery, useMutation, useQueryClient } from '@tanstack/react-query';
import { toast } from 'sonner';
import { usePermissions } from '@/hooks/use-permissions';
import { useSingleSubmit } from '@/hooks/useSingleSubmit';
import PageHeader from '@/components/PageHeader';
import QueryError from '@/components/QueryError';
import ConfirmDialog from '@/components/ConfirmDialog';
import EmptyState from '@/components/EmptyState';
import ListSkeleton from '@/components/ListSkeleton';
import Pagination from '@/components/Pagination';
import MonthNav from '@/components/shared/MonthNav';
import { Input } from '@/components/ui/input';
import { Button } from '@/components/ui/button';
import { Select, SelectContent, SelectItem, SelectTrigger, SelectValue } from '@/components/ui/select';
import { currentMonthValue, monthToDateRange } from '@/lib/date';
import api from '@/lib/axios';
import { getApiErrorMessage } from '@/lib/api-error';
import { useCompanyStore } from '@/stores/companyStore';
import type { ServiceOrder, ServiceOrderStatus, PagedResponse, Member } from '@/types';
import { TERMINAL_CONFIRMATIONS } from '@/features/ordens/status';
import OrderList from '@/features/ordens/components/OrderList';
import OrderDetailSheet from '@/features/ordens/components/OrderDetailSheet';
import OrderFormDialog from '@/features/ordens/components/OrderFormDialog';

// ── Main component ────────────────────────────────────────────────────────────
export default function OrdensPage() {
  const qc = useQueryClient();
  const { companyId } = useCompanyStore();
  const { canDeleteOS, role } = usePermissions();

  const [search, setSearch] = useState('');
  const [debouncedSearch, setDebouncedSearch] = useState('');
  const [statusFilter, setStatusFilter] = useState<string>('all');
  const [monthFilter, setMonthFilter] = useState<string>(currentMonthValue);
  const [page, setPage] = useState(1);

  const [selectedOS, setSelectedOS] = useState<ServiceOrder | null>(null);
  const [drawerOpen, setDrawerOpen] = useState(false);
  const [newOSOpen, setNewOSOpen] = useState(false);
  const [editOS, setEditOS] = useState<ServiceOrder | null>(null);
  const [deleteId, setDeleteId] = useState<string | null>(null);
  const [pendingTransition, setPendingTransition] = useState<{ id: string; status: ServiceOrderStatus } | null>(null);

  useEffect(() => {
    const t = setTimeout(() => { setDebouncedSearch(search); setPage(1); }, 400);
    return () => clearTimeout(t);
  }, [search]);

  // Links from other screens (e.g. an approved quote) open one order with ?os=<id>.
  const [searchParams, setSearchParams] = useSearchParams();
  const linkedOrderId = searchParams.get('os');
  useEffect(() => {
    if (!linkedOrderId) return;
    api.get<{ data: ServiceOrder }>(`/api/service-orders/${linkedOrderId}`)
      .then((res) => { setSelectedOS(res.data.data); setDrawerOpen(true); })
      .catch(() => toast.error('Não foi possível abrir essa OS.'))
      .finally(() => setSearchParams({}, { replace: true }));
  }, [linkedOrderId, setSearchParams]);

  // ── Queries ─────────────────────────────────────────────────────────────────
  const { data, isLoading, isError, error, refetch } = useQuery({
    queryKey: ['service-orders', debouncedSearch, statusFilter, monthFilter, page],
    queryFn: async () => {
      const { startDate, endDate } = monthToDateRange(monthFilter);
      const res = await api.get<{ data: PagedResponse<ServiceOrder> }>('/api/service-orders', {
        params: {
          search: debouncedSearch || undefined,
          status: statusFilter !== 'all' ? statusFilter : undefined,
          startDate,
          endDate,
          page, pageSize: 20,
        },
      });
      return res.data.data;
    },
    placeholderData: (prev) => prev,
  });

  const { data: members = [] } = useQuery({
    queryKey: ['members', companyId],
    queryFn: async () => {
      const res = await api.get<{ data: Member[] }>(`/api/companies/${companyId}/members`);
      return res.data.data.filter((m) => m.status === 'Active');
    },
    // Technicians get 403 here; they are always the assignee of their own orders.
    enabled: !!companyId && role !== 'Technician',
  });

  // ── Mutations ────────────────────────────────────────────────────────────────
  const invalidate = () => qc.invalidateQueries({ queryKey: ['service-orders'] });

  const createMutation = useMutation({
    mutationFn: (body: object) => api.post('/api/service-orders', body),
    onSuccess: () => { invalidate(); setNewOSOpen(false); setEditOS(null); toast.success('OS criada com sucesso!'); },
    onError: (e) => toast.error(getApiErrorMessage(e, 'Erro ao salvar')),
  });

  const updateMutation = useMutation({
    mutationFn: ({ id, body }: { id: string; body: object }) => api.put(`/api/service-orders/${id}`, body),
    onSuccess: () => {
      invalidate();
      qc.invalidateQueries({ queryKey: ['service-order', editOS?.id] });
      setNewOSOpen(false); setEditOS(null);
      toast.success('OS atualizada!');
    },
    onError: (e) => toast.error(getApiErrorMessage(e, 'Erro ao salvar')),
  });

  const statusMutation = useMutation({
    mutationFn: ({ id, status }: { id: string; status: ServiceOrderStatus }) =>
      api.patch(`/api/service-orders/${id}/status`, { status }),
    onSuccess: (_, vars) => {
      invalidate();
      qc.invalidateQueries({ queryKey: ['service-order', vars.id] });
      // Refresh drawer
      if (selectedOS?.id === vars.id) {
        api.get<{ data: ServiceOrder }>(`/api/service-orders/${vars.id}`)
          .then((r) => setSelectedOS(r.data.data));
      }
      toast.success('Status atualizado!');
    },
    onError: (e) => toast.error(getApiErrorMessage(e, 'Erro ao alterar status')),
  });

  const deleteMutation = useMutation({
    mutationFn: (id: string) => api.delete(`/api/service-orders/${id}`),
    onSuccess: () => { invalidate(); setDeleteId(null); setDrawerOpen(false); toast.success('OS excluída!'); },
    onError: (e) => toast.error(getApiErrorMessage(e, 'Erro ao excluir')),
  });

  const requestTransition = (id: string, status: ServiceOrderStatus) => {
    if (TERMINAL_CONFIRMATIONS[status]) setPendingTransition({ id, status });
    else statusMutation.mutate({ id, status });
  };
  const transitionConfirmation = pendingTransition ? TERMINAL_CONFIRMATIONS[pendingTransition.status] : undefined;

  const isSaving = createMutation.isPending || updateMutation.isPending;
  const submitOnce = useSingleSubmit(isSaving);

  // ── Helpers ──────────────────────────────────────────────────────────────────
  const openDrawer = (os: ServiceOrder) => { setSelectedOS(os); setDrawerOpen(true); };

  const openEdit = (os: ServiceOrder) => { setEditOS(os); setNewOSOpen(true); };
  const openCreate = () => { setEditOS(null); setNewOSOpen(true); };

  // The month always filters; only search and status count as filters the user can clear.
  const hasFilters = debouncedSearch !== '' || statusFilter !== 'all';
  const clearFilters = () => { setSearch(''); setDebouncedSearch(''); setStatusFilter('all'); setPage(1); };

  const orders = data?.items ?? [];
  const totalPages = data?.totalPages ?? 1;

  return (
    <div>
      <PageHeader
        title="Ordens de Serviço"
        subtitle="Gerencie todos os chamados do seu negócio"
        action={
          <Button onClick={openCreate} className="shrink-0 bg-accent text-accent-foreground hover:bg-accent/90">
            <Plus size={16} className="mr-1" aria-hidden /> Nova OS
          </Button>
        }
      />

      {/* Filters */}
      <div className="mb-4 flex flex-col flex-wrap gap-3 sm:flex-row sm:items-center">
        <div className="relative min-w-[180px] flex-1">
          <Search size={16} className="absolute left-3 top-1/2 -translate-y-1/2 text-muted-foreground" aria-hidden />
          <Input type="search" aria-label="Buscar OS" placeholder="Buscar por cliente ou descrição..." value={search} onChange={(e) => setSearch(e.target.value)} className="pl-9" />
        </div>
        <MonthNav value={monthFilter} onChange={(v) => { setMonthFilter(v); setPage(1); }} />
        <Select value={statusFilter} onValueChange={(v) => { setStatusFilter(v); setPage(1); }}>
          <SelectTrigger className="w-full sm:w-48" aria-label="Filtrar por status"><SelectValue placeholder="Status" /></SelectTrigger>
          <SelectContent>
            <SelectItem value="all">Todos os status</SelectItem>
            <SelectItem value="Open">Aberta</SelectItem>
            <SelectItem value="InProgress">Em andamento</SelectItem>
            <SelectItem value="WaitingParts">Aguardando peças</SelectItem>
            <SelectItem value="Completed">Concluída</SelectItem>
            <SelectItem value="Cancelled">Cancelada</SelectItem>
          </SelectContent>
        </Select>
      </div>

      {isLoading ? (
        <ListSkeleton />
      ) : isError ? (
        <QueryError error={error} onRetry={() => refetch()} what="as ordens de serviço" />
      ) : orders.length === 0 ? (
        hasFilters ? (
          <EmptyState message="Nenhuma OS encontrada para os filtros aplicados." actionLabel="Limpar filtros" onAction={clearFilters} />
        ) : (
          <EmptyState message="Nenhuma OS neste mês. Que tal abrir a primeira?" actionLabel="Nova OS" onAction={openCreate} />
        )
      ) : (
        <OrderList
          orders={orders}
          canDelete={canDeleteOS}
          onOpen={openDrawer}
          onEdit={openEdit}
          onDelete={(os) => setDeleteId(os.id)}
        />
      )}

      <Pagination page={page} totalPages={totalPages} onPageChange={setPage} />

      <OrderDetailSheet
        order={selectedOS}
        open={drawerOpen}
        onOpenChange={setDrawerOpen}
        canDelete={canDeleteOS}
        isChangingStatus={statusMutation.isPending}
        onTransition={(status) => selectedOS && requestTransition(selectedOS.id, status)}
        onEdit={() => { if (selectedOS) { setDrawerOpen(false); openEdit(selectedOS); } }}
        onDelete={() => selectedOS && setDeleteId(selectedOS.id)}
      />

      {/* ── Create / Edit Modal ──────────────────────────────────────────────── */}
      <OrderFormDialog
        open={newOSOpen}
        onClose={() => { setNewOSOpen(false); setEditOS(null); }}
        editOS={editOS}
        members={members}
        onSubmit={(body) => submitOnce(() => {
          if (editOS) updateMutation.mutate({ id: editOS.id, body });
          else createMutation.mutate(body);
        })}
        isPending={isSaving}
      />

      <ConfirmDialog
        open={!!deleteId}
        onClose={() => setDeleteId(null)}
        onConfirm={() => deleteMutation.mutate(deleteId!)}
        title="Excluir OS?"
        description="A OS e o histórico dela serão apagados. Não dá para desfazer."
        confirmLabel="Excluir"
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
