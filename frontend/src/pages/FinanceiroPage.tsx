import { useState, useEffect } from 'react';
import { Plus, Pencil, Trash2, Check } from 'lucide-react';
import { useQuery, useMutation, useQueryClient } from '@tanstack/react-query';
import { useCompanyStore } from '@/stores/companyStore';
import PageHeader from '@/components/PageHeader';
import StatusBadge from '@/components/StatusBadge';
import ConfirmDialog from '@/components/ConfirmDialog';
import { Button } from '@/components/ui/button';
import { Input } from '@/components/ui/input';
import { Label } from '@/components/ui/label';
import { Textarea } from '@/components/ui/textarea';
import { Select, SelectContent, SelectItem, SelectTrigger, SelectValue } from '@/components/ui/select';
import { Dialog, DialogContent, DialogHeader, DialogTitle } from '@/components/ui/dialog';
import { cn, formatCurrency, parsePtBR, formatPtBR } from '@/lib/utils';
import { toast } from 'sonner';
import api from '@/lib/axios';
import type { FinancialEntry, FinancialEntryType, FinancialEntryStatus, PagedResponse } from '@/types';

const CATEGORIES = ['Serviços', 'Aluguel', 'Fornecedores', 'Utilidades', 'Salários', 'Impostos', 'Outros'];

interface EntryForm {
  type: FinancialEntryType;
  description: string;
  clientId: string;
  supplierName: string;
  amount: string;
  dueDate: string;
  category: string;
  notes: string;
}

const emptyForm = (type: FinancialEntryType): EntryForm => ({
  type, description: '', clientId: '', supplierName: '',
  amount: '', dueDate: '', category: '', notes: '',
});

function fromEntry(e: FinancialEntry): EntryForm {
  return {
    type: e.type, description: e.description,
    clientId: e.clientId ?? '', supplierName: e.supplierName ?? '',
    // Display backend float (e.g. 387.92) in pt-BR format (387,92) — not as raw String()
    amount: formatPtBR(e.amount),
    dueDate: e.dueDate.slice(0, 10),
    category: e.category, notes: e.notes ?? '',
  };
}

function buildMonthOptions() {
  const options: { value: string; label: string }[] = [{ value: 'all', label: 'Todos os meses' }];
  const now = new Date();
  // 3 months ahead + current + 11 months back = 15 months total
  for (let i = -3; i <= 11; i++) {
    const d = new Date(now.getFullYear(), now.getMonth() - i, 1);
    const value = `${d.getFullYear()}-${String(d.getMonth() + 1).padStart(2, '0')}`;
    const label = d.toLocaleDateString('pt-BR', { month: 'long', year: 'numeric' });
    options.push({ value, label: label.charAt(0).toUpperCase() + label.slice(1) });
  }
  return options;
}

const MONTH_OPTIONS = buildMonthOptions();

function monthToDateRange(month: string): { startDate?: string; endDate?: string } {
  if (month === 'all') return {};
  const [year, m] = month.split('-').map(Number);
  const start = new Date(year, m - 1, 1);
  const end = new Date(year, m, 1);
  return {
    startDate: start.toISOString().slice(0, 10),
    endDate: end.toISOString().slice(0, 10),
  };
}

export default function FinanceiroPage() {
  const qc = useQueryClient();
  const { companyId } = useCompanyStore();
  const [tab, setTab] = useState<'Receivable' | 'Payable'>('Receivable');
  const [statusFilter, setStatusFilter] = useState<string>('all');
  const [monthFilter, setMonthFilter] = useState<string>(MONTH_OPTIONS[1].value);
  const [page, setPage] = useState(1);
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

  // ── Queries ──────────────────────────────────────────────────────────────────
  const { data, isLoading } = useQuery({
    queryKey: ['financial', companyId, tab, statusFilter, monthFilter, page],
    queryFn: async () => {
      const { startDate, endDate } = monthToDateRange(monthFilter);
      const res = await api.get<{ data: PagedResponse<FinancialEntry> }>('/api/financial', {
        params: {
          type: tab,
          status: statusFilter !== 'all' ? statusFilter : undefined,
          startDate,
          endDate,
          page, pageSize: 30,
        },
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
    onError: (e: any) => toast.error(e.response?.data?.message ?? 'Erro ao salvar'),
  });

  const updateMutation = useMutation({
    mutationFn: ({ id, body }: { id: string; body: object }) => api.put(`/api/financial/${id}`, body),
    onSuccess: () => { invalidate(); setModalOpen(false); setEditEntry(null); toast.success('Lançamento atualizado!'); },
    onError: (e: any) => toast.error(e.response?.data?.message ?? 'Erro ao salvar'),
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
    onError: (e: any) => toast.error(e.response?.data?.message ?? 'Erro'),
  });

  const deleteMutation = useMutation({
    mutationFn: (id: string) => api.delete(`/api/financial/${id}`),
    onSuccess: () => { invalidate(); setDeleteId(null); toast.success('Lançamento removido!'); },
    onError: (e: any) => toast.error(e.response?.data?.message ?? 'Erro ao remover'),
  });

  const openEdit = (e: FinancialEntry) => { setEditEntry(e); setModalOpen(true); };

  // Opens the "mark as paid" confirmation modal
  const openPayModal = (e: FinancialEntry) => {
    setPayEntry(e);
    setPayAmount(formatPtBR(e.amount));
    setPayModalOpen(true);
  };

  const handleConfirmPay = () => {
    if (!payEntry) return;
    const entered = parsePtBR(payAmount);
    if (entered <= 0) { toast.error('Informe um valor válido'); return; }
    // If the user entered the full amount (or more), send null so backend marks as Paid
    const isFullPayment = entered >= payEntry.amount;
    payMutation.mutate({ id: payEntry.id, paidAmount: isFullPayment ? null : entered });
  };

  const entries = data?.items ?? [];
  const totalPages = data?.totalPages ?? 1;

  // PartiallyPaid entries are excluded from "open": their remaining balance is already
  // in a new Open entry — including them would double-count the pending amount.
  const totalOpen = entries
    .filter((e) => e.status === 'Open' || e.status === 'Overdue')
    .reduce((s, e) => s + e.amount, 0);
  // For PartiallyPaid, count only what was actually received (paidAmount), not the full amount.
  const totalPaid = entries
    .filter((e) => e.status === 'Paid' || e.status === 'PartiallyPaid')
    .reduce((s, e) => s + (e.status === 'PartiallyPaid' ? (e.paidAmount ?? 0) : e.amount), 0);
  const totalOverdue = entries.filter((e) => e.status === 'Overdue').reduce((s, e) => s + e.amount, 0);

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
          <Button onClick={() => { setEditEntry(null); setModalOpen(true); }} className="bg-accent text-accent-foreground hover:bg-accent/90">
            <Plus size={16} className="mr-1" /> Novo lançamento
          </Button>
        }
      />

      {/* Tabs */}
      <div className="flex gap-2 mb-4">
        {(['Receivable', 'Payable'] as const).map((t) => (
          <button
            key={t}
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
      <div className="grid grid-cols-1 sm:grid-cols-3 gap-4 mb-6">
        <div className="bg-card rounded-lg p-4 border-l-4 border-l-accent shadow-sm">
          <p className="text-sm text-muted-foreground">Em aberto</p>
          <p className="text-xl font-bold mt-1">{formatCurrency(totalOpen)}</p>
        </div>
        <div className="bg-card rounded-lg p-4 border-l-4 border-l-success shadow-sm">
          <p className="text-sm text-muted-foreground">{tab === 'Receivable' ? 'Recebido' : 'Pago'}</p>
          <p className="text-xl font-bold mt-1">{formatCurrency(totalPaid)}</p>
        </div>
        <div className="bg-card rounded-lg p-4 border-l-4 border-l-destructive shadow-sm">
          <p className="text-sm text-muted-foreground">Vencidos</p>
          <p className="text-xl font-bold mt-1">{formatCurrency(totalOverdue)}</p>
        </div>
      </div>

      {/* Filters */}
      <div className="flex flex-wrap gap-2 mb-4">
        <Select value={monthFilter} onValueChange={(v) => setMonthFilter(v)}>
          <SelectTrigger className="w-48"><SelectValue /></SelectTrigger>
          <SelectContent>
            {MONTH_OPTIONS.map((o) => (
              <SelectItem key={o.value} value={o.value}>{o.label}</SelectItem>
            ))}
          </SelectContent>
        </Select>
        <Select value={statusFilter} onValueChange={(v) => { setStatusFilter(v); setPage(1); }}>
          <SelectTrigger className="w-48"><SelectValue /></SelectTrigger>
          <SelectContent>
            <SelectItem value="all">Todos os status</SelectItem>
            <SelectItem value="Open">Em aberto</SelectItem>
            <SelectItem value="Overdue">Vencidos</SelectItem>
            <SelectItem value="Paid">Pagos</SelectItem>
            <SelectItem value="PartiallyPaid">Parcial</SelectItem>
          </SelectContent>
        </Select>
      </div>

      {/* Table */}
      {isLoading ? (
        <div className="text-center py-16 text-muted-foreground text-sm">Carregando...</div>
      ) : entries.length === 0 ? (
        <div className="text-center py-16 text-muted-foreground text-sm">
          Nenhum lançamento encontrado.
        </div>
      ) : (
        <div className="bg-card rounded-lg shadow-sm overflow-x-auto">
          <table className="w-full text-sm min-w-[600px]">
            <thead>
              <tr className="border-b text-left text-muted-foreground">
                <th className="p-4 font-medium">Descrição</th>
                <th className="p-4 font-medium">{tab === 'Receivable' ? 'Cliente' : 'Fornecedor'}</th>
                <th className="p-4 font-medium hidden sm:table-cell">Categoria</th>
                <th className="p-4 font-medium">Vencimento</th>
                <th className="p-4 font-medium">Valor</th>
                <th className="p-4 font-medium">Status</th>
                <th className="p-4 font-medium">Ações</th>
              </tr>
            </thead>
            <tbody>
              {entries.map((e, i) => (
                <tr key={e.id} className={cn("border-b last:border-0 hover:bg-muted/30 transition-colors", i % 2 === 1 && "bg-muted/20")}>
                  <td className="p-4">
                    <div className="flex flex-col gap-0.5">
                      <div className="flex items-center gap-2 flex-wrap">
                        <span>{e.description}</span>
                        {e.origin !== 'Manual' && (
                          <span className="text-xs bg-muted text-muted-foreground px-1.5 py-0.5 rounded">
                            {e.origin === 'ServiceOrder' ? 'OS' : 'Orç.'}
                          </span>
                        )}
                        {/* Installment badge */}
                        {e.installmentNumber !== null && e.totalInstallments !== null && (
                          <span className="text-xs bg-gray-100 text-gray-500 px-1.5 py-0.5 rounded font-medium">
                            {e.installmentNumber}/{e.totalInstallments}
                          </span>
                        )}
                      </div>
                      {/* Subsidiary: partial amount already paid */}
                      {e.status === 'PartiallyPaid' && e.paidAmount !== null && (
                        <span className="text-xs text-purple-600">
                          Recebido: {formatCurrency(e.paidAmount)} de {formatCurrency(e.amount)}
                        </span>
                      )}
                    </div>
                  </td>
                  <td className="p-4 text-muted-foreground">{e.clientName ?? e.supplierName ?? '—'}</td>
                  <td className="p-4 text-muted-foreground hidden sm:table-cell">{e.category}</td>
                  <td className={cn("p-4", e.status === 'Overdue' && "text-destructive font-medium")}>
                    {new Date(e.dueDate).toLocaleDateString('pt-BR')}
                  </td>
                  <td className="p-4 font-medium">{formatCurrency(e.amount)}</td>
                  <td className="p-4"><StatusBadge status={e.status} /></td>
                  <td className="p-4">
                    <div className="flex gap-1">
                      {e.status !== 'Paid' && e.status !== 'PartiallyPaid' && (
                        <button
                          className="p-1.5 rounded hover:bg-muted text-success"
                          title={tab === 'Receivable' ? 'Marcar como recebido' : 'Marcar como pago'}
                          onClick={() => openPayModal(e)}
                        >
                          <Check size={15} />
                        </button>
                      )}
                      <button className="p-1.5 rounded hover:bg-muted text-muted-foreground" title="Editar" onClick={() => openEdit(e)}>
                        <Pencil size={15} />
                      </button>
                      <button className="p-1.5 rounded hover:bg-muted text-destructive" title="Excluir" onClick={() => setDeleteId(e.id)}>
                        <Trash2 size={15} />
                      </button>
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

      {/* ── Modal criar / editar ──────────────────────────────────────────────── */}
      <EntryFormModal
        open={modalOpen}
        defaultType={tab}
        editEntry={editEntry}
        onClose={() => { setModalOpen(false); setEditEntry(null); }}
        onSubmit={(body) => {
          if (editEntry) updateMutation.mutate({ id: editEntry.id, body });
          else createMutation.mutate(body);
        }}
        isPending={createMutation.isPending || updateMutation.isPending}
      />

      {/* ── Modal de pagamento parcial ────────────────────────────────────────── */}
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
              <Label>Valor (R$)</Label>
              <Input
                className="mt-1"
                placeholder="0,00"
                value={payAmount}
                onChange={(e) => setPayAmount(e.target.value)}
              />
              <p className="text-xs text-muted-foreground mt-1">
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
        description="Esta ação não pode ser desfeita."
      />
    </div>
  );
}

// ── Entry Form Modal ──────────────────────────────────────────────────────────
interface EntryFormModalProps {
  open: boolean;
  defaultType: FinancialEntryType;
  editEntry: FinancialEntry | null;
  onClose: () => void;
  onSubmit: (body: object) => void;
  isPending: boolean;
}

function EntryFormModal({ open, defaultType, editEntry, onClose, onSubmit, isPending }: EntryFormModalProps) {
  const [form, setForm] = useState<EntryForm>(emptyForm(defaultType));

  useEffect(() => {
    if (!open) return;
    if (editEntry) setForm(fromEntry(editEntry));
    else setForm(emptyForm(defaultType));
  }, [open, editEntry, defaultType]);

  const set = (field: keyof EntryForm) =>
    (e: React.ChangeEvent<HTMLInputElement | HTMLTextAreaElement>) =>
      setForm((f) => ({ ...f, [field]: e.target.value }));

  const handleSubmit = () => {
    if (!form.description.trim()) { toast.error('Informe a descrição'); return; }
    const amountParsed = parsePtBR(form.amount);
    if (!form.amount || amountParsed <= 0) { toast.error('Informe o valor'); return; }
    if (!form.dueDate) { toast.error('Informe o vencimento'); return; }
    if (!form.category) { toast.error('Selecione a categoria'); return; }

    onSubmit({
      type: form.type,
      description: form.description,
      clientId: form.clientId || null,
      supplierName: form.supplierName || null,
      // Use parsePtBR to correctly handle "387,92" → 387.92 (pt-BR decimal comma)
      amount: amountParsed,
      dueDate: form.dueDate,
      category: form.category,
      notes: form.notes || null,
    });
  };

  return (
    <Dialog open={open} onOpenChange={(v) => { if (!v) onClose(); }}>
      <DialogContent className="sm:max-w-lg">
        <DialogHeader>
          <DialogTitle>{editEntry ? 'Editar lançamento' : 'Novo lançamento'}</DialogTitle>
        </DialogHeader>
        <div className="space-y-4">
          <div>
            <Label>Tipo</Label>
            <Select
              value={form.type}
              onValueChange={(v) => setForm((f) => ({ ...f, type: v as FinancialEntryType }))}
            >
              <SelectTrigger className="mt-1"><SelectValue /></SelectTrigger>
              <SelectContent>
                <SelectItem value="Receivable">A receber</SelectItem>
                <SelectItem value="Payable">A pagar</SelectItem>
              </SelectContent>
            </Select>
          </div>

          <div>
            <Label>Descrição *</Label>
            <Input placeholder="Ex: Serviço de manutenção" value={form.description} onChange={set('description')} className="mt-1" />
          </div>

          {form.type === 'Receivable' ? (
            <div>
              <Label>Cliente (opcional)</Label>
              <Input placeholder="Nome do cliente..." value={form.clientId} onChange={set('clientId')} className="mt-1" />
              <p className="text-xs text-muted-foreground mt-1">Cole o ID do cliente ou deixe em branco para lançamento manual</p>
            </div>
          ) : (
            <div>
              <Label>Fornecedor</Label>
              <Input placeholder="Nome do fornecedor..." value={form.supplierName} onChange={set('supplierName')} className="mt-1" />
            </div>
          )}

          <div className="grid grid-cols-2 gap-3">
            <div>
              <Label>Valor (R$) *</Label>
              {/* Placeholder in pt-BR format; parsePtBR handles comma-as-decimal on submit */}
              <Input placeholder="0,00" value={form.amount} onChange={set('amount')} className="mt-1" />
            </div>
            <div>
              <Label>Vencimento *</Label>
              <Input type="date" value={form.dueDate} onChange={set('dueDate')} className="mt-1" />
            </div>
          </div>

          <div>
            <Label>Categoria *</Label>
            <Select value={form.category} onValueChange={(v) => setForm((f) => ({ ...f, category: v }))}>
              <SelectTrigger className="mt-1"><SelectValue placeholder="Selecione..." /></SelectTrigger>
              <SelectContent>
                {CATEGORIES.map((c) => <SelectItem key={c} value={c}>{c}</SelectItem>)}
              </SelectContent>
            </Select>
          </div>

          <div>
            <Label>Observações</Label>
            <Textarea placeholder="Opcional..." value={form.notes} onChange={set('notes')} className="mt-1" rows={3} />
          </div>

          <Button className="w-full" onClick={handleSubmit} disabled={isPending}>
            {isPending ? 'Salvando...' : editEntry ? 'Salvar alterações' : 'Criar lançamento'}
          </Button>
        </div>
      </DialogContent>
    </Dialog>
  );
}
