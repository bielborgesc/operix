import { useState, useEffect } from 'react';
import { Search, Eye, Pencil, Trash2, X, Plus } from 'lucide-react';
import { usePermissions } from '@/hooks/use-permissions';
import { useSingleSubmit } from '@/hooks/useSingleSubmit';
import { motion, AnimatePresence } from 'framer-motion';
import { useQuery, useMutation, useQueryClient } from '@tanstack/react-query';
import PageHeader from '@/components/PageHeader';
import QueryError from '@/components/QueryError';
import StatusBadge from '@/components/StatusBadge';
import ConfirmDialog from '@/components/ConfirmDialog';
import EmptyState from '@/components/EmptyState';
import { Button } from '@/components/ui/button';
import { Input } from '@/components/ui/input';
import { Label } from '@/components/ui/label';
import { Textarea } from '@/components/ui/textarea';
import { Select, SelectContent, SelectItem, SelectTrigger, SelectValue } from '@/components/ui/select';
import { Dialog, DialogContent, DialogHeader, DialogTitle } from '@/components/ui/dialog';
import { cn, formatCurrency, formatPtBR, getStatusLabel, parseMoneyPtBR } from '@/lib/utils';
import { currentMonthValue, formatDateOnly, formatTimestamp, formatTimestampDate, monthToDateRange } from '@/lib/date';
import MoneyInput from '@/components/MoneyInput';
import MonthNav from '@/components/shared/MonthNav';
import { toast } from 'sonner';
import api from '@/lib/axios';
import { getApiErrorMessage } from '@/lib/api-error';
import { useCompanyStore } from '@/stores/companyStore';
import type { ServiceOrder, ServiceOrderStatus, PagedResponse, Member } from '@/types';
import ClientCombobox, { type SelectedClient } from '@/components/ClientCombobox';

// ── Status transitions ────────────────────────────────────────────────────────
const NEXT_STATUSES: Record<ServiceOrderStatus, ServiceOrderStatus[]> = {
  Open: ['InProgress', 'Cancelled'],
  InProgress: ['WaitingParts', 'Completed', 'Cancelled'],
  WaitingParts: ['InProgress', 'Cancelled'],
  Completed: [],
  Cancelled: [],
};

// Button text for each transition: actions, not the resulting status.
function transitionLabel(from: ServiceOrderStatus, to: ServiceOrderStatus): string {
  switch (to) {
    case 'InProgress': return from === 'WaitingParts' ? 'Retomar' : 'Iniciar';
    case 'WaitingParts': return 'Aguardar peças';
    case 'Completed': return 'Concluir';
    case 'Cancelled': return 'Cancelar OS';
    default: return getStatusLabel(to);
  }
}

// Transitions that cannot be undone ask for confirmation first.
const TERMINAL_CONFIRMATIONS: Partial<Record<ServiceOrderStatus, { title: string; description: string; confirmLabel: string; tone: 'default' | 'destructive' }>> = {
  Completed: {
    title: 'Concluir a OS?',
    description: 'A OS fica fechada para edição e o valor entra no Financeiro como conta a receber. Não dá para desfazer.',
    confirmLabel: 'Concluir',
    tone: 'default',
  },
  Cancelled: {
    title: 'Cancelar a OS?',
    description: 'A OS fica cancelada e não pode ser reaberta.',
    confirmLabel: 'Cancelar OS',
    tone: 'destructive',
  },
};

// ── Types ─────────────────────────────────────────────────────────────────────
interface ServiceItemForm { name: string; price: string; }
interface ServicePartForm { description: string; value: string; }

interface OSForm {
  clientId: string;
  clientName: string;
  assignedToId: string;
  description: string;
  internalNotes: string;
  expectedDate: string;
  services: ServiceItemForm[];
  parts: ServicePartForm[];
}

const emptyForm = (): OSForm => ({
  clientId: '', clientName: '', assignedToId: '', description: '',
  internalNotes: '', expectedDate: '', services: [], parts: [],
});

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

  const openEdit = (os: ServiceOrder, e?: React.MouseEvent) => {
    e?.stopPropagation();
    setEditOS(os);
    setNewOSOpen(true);
  };

  const orders = data?.items ?? [];
  const totalPages = data?.totalPages ?? 1;

  return (
    <div>
      <PageHeader
        title="Ordens de Serviço"
        subtitle="Gerencie todos os chamados do seu negócio"
        action={
          <Button onClick={() => { setEditOS(null); setNewOSOpen(true); }} className="bg-accent text-accent-foreground hover:bg-accent/90">
            <Plus size={16} className="mr-1" /> Nova OS
          </Button>
        }
      />

      {/* Filters */}
      <div className="flex flex-col sm:flex-row gap-3 mb-4 flex-wrap items-center">
        <div className="relative flex-1 min-w-[180px]">
          <Search size={16} className="absolute left-3 top-1/2 -translate-y-1/2 text-muted-foreground" />
          <Input placeholder="Buscar por cliente ou descrição..." value={search} onChange={(e) => setSearch(e.target.value)} className="pl-9" />
        </div>
        <MonthNav value={monthFilter} onChange={(v) => { setMonthFilter(v); setPage(1); }} />
        <Select value={statusFilter} onValueChange={(v) => { setStatusFilter(v); setPage(1); }}>
          <SelectTrigger className="w-full sm:w-48"><SelectValue placeholder="Status" /></SelectTrigger>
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

      {/* Table */}
      {isLoading ? (
        <div className="text-center py-16 text-muted-foreground text-sm">Carregando...</div>
      ) : isError ? (
        <QueryError error={error} onRetry={() => refetch()} what="as ordens de serviço" />
      ) : orders.length === 0 ? (
        <EmptyState
          message={search || statusFilter !== 'all' ? 'Nenhuma OS encontrada para os filtros aplicados.' : 'Nenhuma OS ainda. Que tal criar a primeira?'}
          actionLabel="+ Nova OS"
          onAction={() => setNewOSOpen(true)}
        />
      ) : (
        <div className="bg-card rounded-lg shadow-sm overflow-x-auto">
          <table className="w-full text-sm min-w-[600px]">
            <thead>
              <tr className="border-b text-left text-muted-foreground">
                <th className="p-4 font-medium">#OS</th>
                <th className="p-4 font-medium">Cliente</th>
                <th className="p-4 font-medium hidden md:table-cell">Descrição</th>
                <th className="p-4 font-medium hidden sm:table-cell">Responsável</th>
                <th className="p-4 font-medium">Status</th>
                <th className="p-4 font-medium hidden lg:table-cell">Data</th>
                <th className="p-4 font-medium">Ações</th>
              </tr>
            </thead>
            <tbody>
              {orders.map((os, i) => (
                <tr
                  key={os.id}
                  className={cn("border-b last:border-0 hover:bg-muted/30 cursor-pointer transition-colors", i % 2 === 1 && "bg-muted/20")}
                  onClick={() => openDrawer(os)}
                >
                  <td className="p-4 font-medium">{os.number}</td>
                  <td className="p-4">{os.clientName}</td>
                  <td className="p-4 hidden md:table-cell max-w-[200px] truncate">{os.description}</td>
                  <td className="p-4 hidden sm:table-cell">{os.assignedToName ?? '—'}</td>
                  <td className="p-4"><StatusBadge status={os.status} /></td>
                  <td className="p-4 text-muted-foreground hidden lg:table-cell">
                    {formatTimestampDate(os.createdAt)}
                  </td>
                  <td className="p-4">
                    <div className="flex gap-1" onClick={(e) => e.stopPropagation()}>
                      <button className="p-1.5 rounded hover:bg-muted text-muted-foreground" onClick={() => openDrawer(os)} title="Ver detalhes"><Eye size={15} /></button>
                      {os.status !== 'Completed' && os.status !== 'Cancelled' && (
                        <button className="p-1.5 rounded hover:bg-muted text-muted-foreground" onClick={(e) => openEdit(os, e)} title="Editar"><Pencil size={15} /></button>
                      )}
                      {canDeleteOS && <button className="p-1.5 rounded hover:bg-muted text-destructive" onClick={() => setDeleteId(os.id)} title="Excluir"><Trash2 size={15} /></button>}
                    </div>
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      )}

      {totalPages > 1 && (
        <div className="flex justify-center gap-2 mt-6">
          <Button variant="outline" size="sm" disabled={page <= 1} onClick={() => setPage((p) => p - 1)}>Anterior</Button>
          <span className="text-sm text-muted-foreground self-center">Página {page} de {totalPages}</span>
          <Button variant="outline" size="sm" disabled={page >= totalPages} onClick={() => setPage((p) => p + 1)}>Próxima</Button>
        </div>
      )}

      {/* ── Drawer ─────────────────────────────────────────────────────────── */}
      <AnimatePresence>
        {drawerOpen && selectedOS && (
          <>
            <motion.div initial={{ opacity: 0 }} animate={{ opacity: 0.3 }} exit={{ opacity: 0 }}
              className="fixed inset-0 bg-foreground z-50" onClick={() => setDrawerOpen(false)} />
            <motion.div
              initial={{ x: '100%' }} animate={{ x: 0 }} exit={{ x: '100%' }}
              transition={{ type: 'spring', damping: 30, stiffness: 300 }}
              className="fixed right-0 top-0 h-full w-full max-w-md bg-card shadow-xl z-50 flex flex-col"
            >
              <div className="p-5 border-b flex items-center justify-between">
                <div>
                  <p className="text-xs text-muted-foreground mb-1">{selectedOS.number}</p>
                  <h3 className="text-base font-bold leading-tight">{selectedOS.clientName}</h3>
                  <div className="mt-1"><StatusBadge status={selectedOS.status} /></div>
                </div>
                <button onClick={() => setDrawerOpen(false)} className="p-2 hover:bg-muted rounded shrink-0"><X size={20} /></button>
              </div>

              <div className="flex-1 overflow-y-auto p-5 space-y-5">
                <DrawerSection title="Descrição">
                  <p className="text-sm text-muted-foreground whitespace-pre-wrap">{selectedOS.description}</p>
                </DrawerSection>

                {selectedOS.internalNotes && (
                  <DrawerSection title="Notas internas">
                    <p className="text-sm text-muted-foreground whitespace-pre-wrap">{selectedOS.internalNotes}</p>
                  </DrawerSection>
                )}

                {selectedOS.assignedToName && (
                  <DrawerSection title="Responsável">
                    <p className="text-sm">{selectedOS.assignedToName}</p>
                  </DrawerSection>
                )}

                {selectedOS.expectedDate && (
                  <DrawerSection title="Previsão de entrega">
                    <p className="text-sm">{formatDateOnly(selectedOS.expectedDate)}</p>
                  </DrawerSection>
                )}

                {selectedOS.services.length > 0 && (
                  <DrawerSection title="Serviços">
                    <div className="space-y-1">
                      {selectedOS.services.map((s) => (
                        <div key={s.id} className="flex justify-between text-sm">
                          <span>{s.name}</span>
                          <span className="font-medium">{formatCurrency(s.price)}</span>
                        </div>
                      ))}
                      <div className="flex justify-between text-sm font-bold pt-2 border-t mt-2">
                        <span>Subtotal serviços</span>
                        <span>{formatCurrency(selectedOS.services.reduce((s, sv) => s + sv.price, 0))}</span>
                      </div>
                    </div>
                  </DrawerSection>
                )}

                {selectedOS.parts.length > 0 && (
                  <DrawerSection title="Peças / Materiais">
                    <div className="space-y-1">
                      {selectedOS.parts.map((p) => (
                        <div key={p.id} className="flex justify-between text-sm">
                          <span>{p.description}</span>
                          <span className="font-medium">{formatCurrency(p.value)}</span>
                        </div>
                      ))}
                    </div>
                  </DrawerSection>
                )}

                {selectedOS.discountAmount > 0 && (
                  <div className="px-4 flex justify-between text-sm text-muted-foreground">
                    <span>Desconto</span>
                    <span>− {formatCurrency(selectedOS.discountAmount)}</span>
                  </div>
                )}
                {(selectedOS.totalValue > 0 || selectedOS.discountAmount > 0) && (
                  <div className="bg-muted/50 rounded-md px-4 py-3 flex justify-between text-sm font-bold">
                    <span>Total da OS</span>
                    <span>{formatCurrency(selectedOS.totalValue)}</span>
                  </div>
                )}

                <DrawerSection title="Histórico">
                  <div className="space-y-3">
                    {selectedOS.statusHistory.map((h, i) => (
                      <div key={i} className="flex gap-3">
                        <div className="flex flex-col items-center">
                          <div className="w-2.5 h-2.5 rounded-full bg-primary mt-1 shrink-0" />
                          {i < selectedOS.statusHistory.length - 1 && <div className="w-px flex-1 bg-border mt-1" />}
                        </div>
                        <div className="pb-2">
                          <p className="text-sm font-medium">{getStatusLabel(h.status)}</p>
                          <p className="text-xs text-muted-foreground">
                            {formatTimestamp(h.changedAt)} — {h.changedBy}
                          </p>
                        </div>
                      </div>
                    ))}
                  </div>
                </DrawerSection>
              </div>

              <div className="p-5 border-t space-y-2">
                {NEXT_STATUSES[selectedOS.status].length > 0 && (
                  <div className="flex gap-2">
                    {NEXT_STATUSES[selectedOS.status].map((s) => (
                      <Button
                        key={s}
                        variant={s === 'Cancelled' ? 'outline' : s === 'Completed' ? 'default' : 'outline'}
                        className={cn("flex-1", s === 'Completed' && "bg-success text-white hover:bg-success/90")}
                        disabled={statusMutation.isPending}
                        onClick={() => requestTransition(selectedOS.id, s)}
                      >
                        {transitionLabel(selectedOS.status, s)}
                      </Button>
                    ))}
                  </div>
                )}
                {(selectedOS.status !== 'Completed' && selectedOS.status !== 'Cancelled' || canDeleteOS) && (
                  <div className="flex gap-2">
                    {selectedOS.status !== 'Completed' && selectedOS.status !== 'Cancelled' && (
                      <Button variant="outline" className="flex-1" onClick={(e) => { openEdit(selectedOS, e); setDrawerOpen(false); }}>
                        <Pencil size={14} className="mr-1" /> Editar
                      </Button>
                    )}
                    {canDeleteOS && (
                      <Button variant="outline" className="text-destructive hover:text-destructive" onClick={() => setDeleteId(selectedOS.id)}>
                        <Trash2 size={14} />
                      </Button>
                    )}
                  </div>
                )}
              </div>
            </motion.div>
          </>
        )}
      </AnimatePresence>

      {/* ── Create / Edit Modal ──────────────────────────────────────────────── */}
      <OSFormModal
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

// ── Drawer section ────────────────────────────────────────────────────────────
function DrawerSection({ title, children }: { title: string; children: React.ReactNode }) {
  return (
    <div>
      <h4 className="text-xs font-semibold text-muted-foreground uppercase tracking-wide mb-2">{title}</h4>
      {children}
    </div>
  );
}

// ── OS Form Modal ─────────────────────────────────────────────────────────────
interface OSFormModalProps {
  open: boolean;
  onClose: () => void;
  editOS: ServiceOrder | null;
  members: Member[];
  onSubmit: (body: object) => void;
  isPending: boolean;
}

function OSFormModal({ open, onClose, editOS, members, onSubmit, isPending }: OSFormModalProps) {
  const { canEditClients, role } = usePermissions();
  const isTechnician = role === 'Technician';
  // Only active members with an account can own an order; pending invites have no user yet.
  const assignableMembers = members.filter((m): m is Member & { userId: string } => m.status === 'Active' && m.userId !== null);
  const [form, setForm] = useState<OSForm>(emptyForm());
  const [services, setServices] = useState<ServiceItemForm[]>([]);
  const [parts, setParts] = useState<ServicePartForm[]>([]);

  useEffect(() => {
    if (!open) return;
    if (editOS) {
      setForm({
        clientId: editOS.clientId,
        clientName: editOS.clientName,
        assignedToId: editOS.assignedToId ?? '',
        description: editOS.description,
        internalNotes: editOS.internalNotes ?? '',
        expectedDate: editOS.expectedDate ? editOS.expectedDate.slice(0, 10) : '',
        services: [],
        parts: [],
      });
      setServices(editOS.services.map((s) => ({ name: s.name, price: formatPtBR(s.price) })));
      setParts(editOS.parts.map((p) => ({ description: p.description, value: formatPtBR(p.value) })));
    } else {
      setForm(emptyForm());
      setServices([]);
      setParts([]);
    }
  }, [open, editOS]);

  const selectedClient: SelectedClient | null = form.clientId ? { id: form.clientId, name: form.clientName } : null;
  const selectClient = (client: SelectedClient | null) =>
    setForm((f) => ({ ...f, clientId: client?.id ?? '', clientName: client?.name ?? '' }));

  const addService = () => setServices((s) => [...s, { name: '', price: '' }]);
  const removeService = (i: number) => setServices((s) => s.filter((_, idx) => idx !== i));
  const setService = (i: number, field: keyof ServiceItemForm, val: string) =>
    setServices((s) => s.map((item, idx) => idx === i ? { ...item, [field]: val } : item));

  const addPart = () => setParts((p) => [...p, { description: '', value: '' }]);
  const removePart = (i: number) => setParts((p) => p.filter((_, idx) => idx !== i));
  const setPart = (i: number, field: keyof ServicePartForm, val: string) =>
    setParts((p) => p.map((item, idx) => idx === i ? { ...item, [field]: val } : item));

  const handleSubmit = () => {
    if (!form.clientId) { toast.error('Selecione um cliente'); return; }
    if (!form.description.trim()) { toast.error('Informe a descrição do problema'); return; }

    const body = {
      clientId: form.clientId,
      assignedToId: form.assignedToId || null,
      description: form.description,
      internalNotes: form.internalNotes || null,
      expectedDate: form.expectedDate || null,
      services: services.filter((s) => s.name).map((s) => ({ name: s.name, price: parseMoneyPtBR(s.price) })),
      parts: parts.filter((p) => p.description).map((p) => ({ description: p.description, value: parseMoneyPtBR(p.value) })),
    };
    onSubmit(body);
  };

  return (
    <Dialog open={open} onOpenChange={(v) => { if (!v) onClose(); }}>
      <DialogContent className="sm:max-w-xl max-h-[90vh] overflow-y-auto">
        <DialogHeader>
          <DialogTitle>{editOS ? 'Editar OS' : 'Nova Ordem de Serviço'}</DialogTitle>
        </DialogHeader>
        <div className="space-y-4">
          {/* Client */}
          {!editOS && (
            <div>
              <Label htmlFor="os-client">Cliente *</Label>
              <ClientCombobox inputId="os-client" selected={selectedClient} onSelect={selectClient} allowQuickCreate={canEditClients}
                emptyHint={isTechnician ? 'Você vê só os clientes das suas OS. Para um cliente novo, peça a um gerente para abrir a primeira OS.' : undefined} />
            </div>
          )}

          <div>
            <Label>Descrição do problema *</Label>
            <Textarea
              placeholder="Descreva o problema relatado pelo cliente..."
              value={form.description}
              onChange={(e) => setForm((f) => ({ ...f, description: e.target.value }))}
              className="mt-1" rows={3}
            />
          </div>

          <div className="grid grid-cols-1 sm:grid-cols-2 gap-3">
            {/* Technicians are always the assignee of their own orders (backend rule). */}
            {!isTechnician && <div>
              <Label>Responsável</Label>
              <Select
                value={form.assignedToId || 'none'}
                onValueChange={(v) => setForm((f) => ({ ...f, assignedToId: v === 'none' ? '' : v }))}
              >
                <SelectTrigger className="mt-1"><SelectValue placeholder="Nenhum" /></SelectTrigger>
                <SelectContent>
                  <SelectItem value="none">Nenhum</SelectItem>
                  {assignableMembers.map((m) => (
                    <SelectItem key={m.userId} value={m.userId}>{m.userName}</SelectItem>
                  ))}
                </SelectContent>
              </Select>
            </div>}
            <div>
              <Label>Data prevista</Label>
              <Input
                type="date"
                value={form.expectedDate}
                onChange={(e) => setForm((f) => ({ ...f, expectedDate: e.target.value }))}
                className="mt-1"
              />
            </div>
          </div>

          <div>
            <Label>Notas internas</Label>
            <Textarea
              placeholder="Visível apenas pela equipe..."
              value={form.internalNotes}
              onChange={(e) => setForm((f) => ({ ...f, internalNotes: e.target.value }))}
              className="mt-1" rows={2}
            />
          </div>

          {/* Services */}
          <div className="border-t pt-4">
            <div className="flex items-center justify-between mb-3">
              <p className="text-sm font-medium">Serviços</p>
              <Button type="button" variant="outline" size="sm" onClick={addService} aria-label="Adicionar serviço"><Plus size={14} className="mr-1" />Adicionar</Button>
            </div>
            {services.map((s, i) => (
              <div key={i} className="flex gap-2 mb-2">
                <Input placeholder="Nome do serviço" value={s.name} onChange={(e) => setService(i, 'name', e.target.value)} className="flex-1" />
                <MoneyInput aria-label="Preço do serviço" value={s.price} onChange={(e) => setService(i, 'price', e.target.value)} className="w-28" />
                <button onClick={() => removeService(i)} className="p-2 text-muted-foreground hover:text-destructive"><X size={14} /></button>
              </div>
            ))}
          </div>

          {/* Parts */}
          <div className="border-t pt-4">
            <div className="flex items-center justify-between mb-3">
              <p className="text-sm font-medium">Peças / Materiais</p>
              <Button type="button" variant="outline" size="sm" onClick={addPart} aria-label="Adicionar peça"><Plus size={14} className="mr-1" />Adicionar</Button>
            </div>
            {parts.map((p, i) => (
              <div key={i} className="flex gap-2 mb-2">
                <Input placeholder="Descrição" value={p.description} onChange={(e) => setPart(i, 'description', e.target.value)} className="flex-1" />
                <MoneyInput aria-label="Valor da peça" value={p.value} onChange={(e) => setPart(i, 'value', e.target.value)} className="w-28" />
                <button onClick={() => removePart(i)} className="p-2 text-muted-foreground hover:text-destructive"><X size={14} /></button>
              </div>
            ))}
          </div>

          <Button className="w-full" onClick={handleSubmit} disabled={isPending}>
            {isPending ? 'Salvando...' : editOS ? 'Salvar alterações' : 'Criar OS'}
          </Button>
        </div>
      </DialogContent>
    </Dialog>
  );
}
