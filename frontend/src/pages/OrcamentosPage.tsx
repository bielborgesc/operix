import { useState, useEffect, useRef } from 'react';
import { Search, Plus, Eye, Pencil, Trash2, X, FileDown, Copy } from 'lucide-react';
import { motion, AnimatePresence } from 'framer-motion';
import { useQuery, useMutation, useQueryClient } from '@tanstack/react-query';
import { useCompanyStore } from '@/stores/companyStore';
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
import { cn, formatCurrency, getStatusLabel, limitCents, parseMoneyPtBR, parsePtBR, roundTo } from '@/lib/utils';
import { toast } from 'sonner';
import { useSingleSubmit } from '@/hooks/useSingleSubmit';
import { dateInputFromToday, formatDateOnly, isBeforeToday } from '@/lib/date';
import MoneyInput from '@/components/MoneyInput';
import api from '@/lib/axios';
import { getApiErrorMessage } from '@/lib/api-error';
import type { Quote, QuoteStatus, QuoteItemType, DiscountType, PaymentType, PagedResponse, CompanySettings } from '@/types';
import ClientCombobox, { type SelectedClient } from '@/components/ClientCombobox';

// ── Status transitions ────────────────────────────────────────────────────────
const NEXT_STATUSES: Record<QuoteStatus, QuoteStatus[]> = {
  Draft: ['Sent'],
  Sent: ['Approved', 'Rejected'],
  Approved: [],
  Rejected: [],
  Expired: [],
};

const TRANSITION_LABELS: Partial<Record<QuoteStatus, string>> = {
  Sent: 'Marcar como enviado',
  Approved: 'Aprovar',
  Rejected: 'Recusar',
};

// Approving or rejecting cannot be undone, so it asks for confirmation first.
const TERMINAL_CONFIRMATIONS: Partial<Record<QuoteStatus, { title: string; description: string; confirmLabel: string; tone: 'default' | 'destructive' }>> = {
  Approved: {
    title: 'Aprovar o orçamento?',
    description: 'O orçamento fica fechado para edição. Se a criação automática de OS estiver ligada em Configurações, uma OS será criada.',
    confirmLabel: 'Aprovar',
    tone: 'default',
  },
  Rejected: {
    title: 'Recusar o orçamento?',
    description: 'O orçamento fica marcado como recusado e não pode mais ser aprovado.',
    confirmLabel: 'Recusar',
    tone: 'destructive',
  },
};

// ── Types ─────────────────────────────────────────────────────────────────────
interface ItemForm {
  type: QuoteItemType;
  description: string;
  quantity: string;
  unitPrice: string;
}

interface QuoteForm {
  clientId: string;
  clientName: string;
  description: string;
  clientNotes: string;
  internalNotes: string;
  discount: string;
  discountType: DiscountType;
  validUntil: string;
  paymentType: PaymentType;
  installmentCount: number | null;
  items: ItemForm[];
}

// Encode payment option as a single string value for the Select widget
// Format: "Cash" or "Installment-N" (e.g. "Installment-3")
function encodePaymentOption(paymentType: PaymentType, installmentCount: number | null): string {
  if (paymentType === 'Cash') return 'Cash';
  return `Installment-${installmentCount ?? 2}`;
}

function decodePaymentOption(value: string): { paymentType: PaymentType; installmentCount: number | null } {
  if (value === 'Cash') return { paymentType: 'Cash', installmentCount: null };
  const parts = value.split('-');
  return { paymentType: 'Installment', installmentCount: parseInt(parts[1], 10) };
}

const emptyForm = (): QuoteForm => ({
  clientId: '', clientName: '', description: '', clientNotes: '', internalNotes: '',
  discount: '0', discountType: 'Percentage', validUntil: '',
  paymentType: 'Cash', installmentCount: null,
  items: [],
});

// Shows a stored number in pt-BR form fields ("10.5" → "10,5") without forcing two decimals.
function toPtBRString(n: number): string {
  return n.toLocaleString('pt-BR', { maximumFractionDigits: 4 });
}

function fromQuote(q: Quote): QuoteForm {
  return {
    clientId: q.clientId, clientName: q.clientName,
    description: q.description, clientNotes: q.clientNotes ?? '',
    internalNotes: q.internalNotes ?? '',
    discount: toPtBRString(q.discount), discountType: q.discountType,
    validUntil: q.validUntil ? q.validUntil.slice(0, 10) : '',
    paymentType: q.paymentType ?? 'Cash',
    installmentCount: q.installmentCount ?? null,
    items: q.items.map((i) => ({
      type: i.type, description: i.description,
      quantity: toPtBRString(i.quantity), unitPrice: toPtBRString(i.unitPrice),
    })),
  };
}

function calcTotals(items: ItemForm[], discount: string, discountType: DiscountType) {
  const subtotal = items.reduce((acc, i) => {
    const qty = parsePtBR(i.quantity);
    const price = parsePtBR(i.unitPrice);
    return acc + qty * price;
  }, 0);
  const disc = parsePtBR(discount);
  const discValue = discountType === 'Percentage' ? subtotal * (disc / 100) : disc;
  return { subtotal, total: Math.max(0, subtotal - discValue) };
}

/** Same limits the API enforces (422), checked while typing so the preview never shows an impossible total. */
function getDiscountProblem(discount: string, discountType: DiscountType, subtotal: number): string | null {
  const value = parsePtBR(discount);
  if (value < 0) return 'O desconto não pode ser negativo.';
  if (discountType === 'Percentage' && value > 100) return 'O desconto percentual vai até 100%.';
  if (discountType === 'Fixed' && value > subtotal) return 'O desconto não pode passar do subtotal.';
  return null;
}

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

  // The API refuses to approve an expired quote; say so before the user tries.
  const selectedIsExpired = !!selectedQuote && isBeforeToday(selectedQuote.validUntil);
  const approveBlocked = !!selectedQuote && selectedIsExpired && NEXT_STATUSES[selectedQuote.status].includes('Approved');

  const requestTransition = (id: string, status: QuoteStatus) => {
    if (TERMINAL_CONFIRMATIONS[status]) setPendingTransition({ id, status });
    else statusMutation.mutate({ id, status });
  };
  const transitionConfirmation = pendingTransition ? TERMINAL_CONFIRMATIONS[pendingTransition.status] : undefined;

  const isSaving = createMutation.isPending || updateMutation.isPending;
  const submitOnce = useSingleSubmit(isSaving);

  // ── PDF download ─────────────────────────────────────────────────────────────
  const downloadPdf = async (id: string) => {
    setPdfLoading(true);
    try {
      const res = await api.get(`/api/quotes/${id}/pdf`, { responseType: 'blob' });
      const url = URL.createObjectURL(new Blob([res.data], { type: 'application/pdf' }));
      const a = document.createElement('a');
      a.href = url;
      a.download = `orcamento-${id}.pdf`;
      a.click();
      URL.revokeObjectURL(url);
    } catch {
      toast.error('Erro ao gerar PDF');
    } finally {
      setPdfLoading(false);
    }
  };

  const openDrawer = (q: Quote) => { setSelectedQuote(q); setDrawerOpen(true); };
  const openEdit = (q: Quote, e?: React.MouseEvent) => {
    e?.stopPropagation();
    setEditQuote(q); setDuplicateFrom(null); setModalOpen(true);
  };

  const openDuplicate = (q: Quote, e?: React.MouseEvent) => {
    e?.stopPropagation();
    setEditQuote(null); setDuplicateFrom(q); setModalOpen(true);
  };

  const quotes = data?.items ?? [];
  const totalPages = data?.totalPages ?? 1;

  return (
    <div>
      <PageHeader
        title="Orçamentos"
        subtitle="Crie e envie propostas para seus clientes"
        action={
          <Button onClick={() => { setEditQuote(null); setModalOpen(true); }} className="bg-accent text-accent-foreground hover:bg-accent/90">
            <Plus size={16} className="mr-1" /> Novo orçamento
          </Button>
        }
      />

      {/* Filters */}
      <div className="flex flex-col sm:flex-row gap-3 mb-4">
        <div className="relative flex-1">
          <Search size={16} className="absolute left-3 top-1/2 -translate-y-1/2 text-muted-foreground" />
          <Input placeholder="Buscar por cliente..." value={search} onChange={(e) => setSearch(e.target.value)} className="pl-9" />
        </div>
        <Select value={statusFilter} onValueChange={(v) => { setStatusFilter(v); setPage(1); }}>
          <SelectTrigger className="w-full sm:w-48"><SelectValue placeholder="Status" /></SelectTrigger>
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

      {/* Table */}
      {isLoading ? (
        <div className="text-center py-16 text-muted-foreground text-sm">Carregando...</div>
      ) : isError ? (
        <QueryError error={error} onRetry={() => refetch()} what="os orçamentos" />
      ) : quotes.length === 0 ? (
        <EmptyState
          message={search || statusFilter !== 'all' ? 'Nenhum orçamento encontrado.' : 'Nenhum orçamento ainda. Crie o primeiro!'}
          actionLabel="+ Novo orçamento"
          onAction={() => setModalOpen(true)}
        />
      ) : (
        <div className="bg-card rounded-lg shadow-sm overflow-x-auto">
          <table className="w-full text-sm min-w-[600px]">
            <thead>
              <tr className="border-b text-left text-muted-foreground">
                <th className="p-4 font-medium">#</th>
                <th className="p-4 font-medium">Cliente</th>
                <th className="p-4 font-medium hidden md:table-cell">Descrição</th>
                <th className="p-4 font-medium">Total</th>
                <th className="p-4 font-medium">Status</th>
                <th className="p-4 font-medium hidden lg:table-cell">Válido até</th>
                <th className="p-4 font-medium">Ações</th>
              </tr>
            </thead>
            <tbody>
              {quotes.map((q, i) => (
                <tr
                  key={q.id}
                  className={cn("border-b last:border-0 hover:bg-muted/30 cursor-pointer transition-colors", i % 2 === 1 && "bg-muted/20")}
                  onClick={() => openDrawer(q)}
                >
                  <td className="p-4 font-medium">{q.number}</td>
                  <td className="p-4">{q.clientName}</td>
                  <td className="p-4 hidden md:table-cell max-w-[200px] truncate">{q.description}</td>
                  <td className="p-4 font-medium">{formatCurrency(q.total)}</td>
                  <td className="p-4"><StatusBadge status={q.status} /></td>
                  <td className="p-4 text-muted-foreground hidden lg:table-cell">
                    {formatDateOnly(q.validUntil)}
                  </td>
                  <td className="p-4">
                    <div className="flex gap-1" onClick={(e) => e.stopPropagation()}>
                      <button className="p-1.5 rounded hover:bg-muted text-muted-foreground" onClick={() => openDrawer(q)} title="Ver"><Eye size={15} /></button>
                      {(q.status === 'Draft') && (
                        <button className="p-1.5 rounded hover:bg-muted text-muted-foreground" onClick={(e) => openEdit(q, e)} title="Editar"><Pencil size={15} /></button>
                      )}
                      <button className="p-1.5 rounded hover:bg-muted text-muted-foreground" onClick={(e) => openDuplicate(q, e)} title="Duplicar"><Copy size={15} /></button>
                      <button className="p-1.5 rounded hover:bg-muted text-muted-foreground" onClick={() => downloadPdf(q.id)} title="PDF" disabled={pdfLoading}><FileDown size={15} /></button>
                      {(q.status === 'Draft') && (
                        <button className="p-1.5 rounded hover:bg-muted text-destructive" onClick={() => setDeleteId(q.id)} title="Excluir"><Trash2 size={15} /></button>
                      )}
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

      {/* ── Drawer ───────────────────────────────────────────────────────────── */}
      <AnimatePresence>
        {drawerOpen && selectedQuote && (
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
                  <p className="text-xs text-muted-foreground mb-1">{selectedQuote.number}</p>
                  <h3 className="text-base font-bold">{selectedQuote.clientName}</h3>
                  <div className="mt-1"><StatusBadge status={selectedQuote.status} /></div>
                </div>
                <button onClick={() => setDrawerOpen(false)} className="p-2 hover:bg-muted rounded"><X size={20} /></button>
              </div>

              <div className="flex-1 overflow-y-auto p-5 space-y-5">
                <DrawerSection title="Descrição">
                  <p className="text-sm text-muted-foreground">{selectedQuote.description}</p>
                </DrawerSection>

                {selectedQuote.clientNotes && (
                  <DrawerSection title="Observações ao cliente">
                    <p className="text-sm text-muted-foreground whitespace-pre-wrap">{selectedQuote.clientNotes}</p>
                  </DrawerSection>
                )}

                <DrawerSection title="Itens">
                  <div className="space-y-1">
                    {selectedQuote.items.map((item) => (
                      <div key={item.id} className="flex justify-between text-sm py-1">
                        <div>
                          <span className="font-medium">{item.description}</span>
                          <span className="text-muted-foreground ml-2 text-xs">
                            {toPtBRString(item.quantity)}× {formatCurrency(item.unitPrice)}
                          </span>
                        </div>
                        <span>{formatCurrency(item.subtotal)}</span>
                      </div>
                    ))}
                  </div>
                </DrawerSection>

                <div className="bg-muted/50 rounded-md px-4 py-3 space-y-1 text-sm">
                  <div className="flex justify-between">
                    <span className="text-muted-foreground">Subtotal</span>
                    <span>{formatCurrency(selectedQuote.subtotal)}</span>
                  </div>
                  {selectedQuote.discount > 0 && (
                    <div className="flex justify-between text-destructive">
                      <span>Desconto ({selectedQuote.discountType === 'Percentage' ? `${toPtBRString(selectedQuote.discount)}%` : 'fixo'})</span>
                      <span>
                        -{formatCurrency(
                          selectedQuote.discountType === 'Percentage'
                            ? selectedQuote.subtotal * (selectedQuote.discount / 100)
                            : selectedQuote.discount
                        )}
                      </span>
                    </div>
                  )}
                  <div className="flex justify-between font-bold border-t pt-1">
                    <span>Total</span>
                    <span>{formatCurrency(selectedQuote.total)}</span>
                  </div>
                </div>

                <DrawerSection title="Validade">
                  <p className="text-sm">
                    {formatDateOnly(selectedQuote.validUntil)}
                    {selectedIsExpired && <span className="ml-2 text-destructive font-medium">Vencido</span>}
                  </p>
                </DrawerSection>

                <DrawerSection title="Responsável">
                  <p className="text-sm">{selectedQuote.responsibleName}</p>
                </DrawerSection>

                {selectedQuote.serviceOrderId && (
                  <DrawerSection title="OS Gerada">
                    <p className="text-xs text-success">OS criada automaticamente após aprovação</p>
                  </DrawerSection>
                )}
              </div>

              <div className="p-5 border-t space-y-2">
                {approveBlocked && (
                  <p className="text-sm text-muted-foreground">
                    Este orçamento venceu. Edite a validade para poder aprovar.
                  </p>
                )}
                {NEXT_STATUSES[selectedQuote.status].length > 0 && (
                  <div className="flex gap-2">
                    {NEXT_STATUSES[selectedQuote.status].map((s) => (
                      <Button
                        key={s}
                        variant={s === 'Rejected' ? 'outline' : 'default'}
                        className={cn(
                          "flex-1",
                          s === 'Approved' && "bg-success text-white hover:bg-success/90",
                          s === 'Rejected' && "border-destructive text-destructive hover:bg-destructive/10",
                        )}
                        disabled={statusMutation.isPending || (s === 'Approved' && selectedIsExpired)}
                        onClick={() => requestTransition(selectedQuote.id, s)}
                      >
                        {TRANSITION_LABELS[s] ?? getStatusLabel(s)}
                      </Button>
                    ))}
                  </div>
                )}
                <div className="flex gap-2">
                  <Button
                    variant="outline"
                    className="flex-1"
                    disabled={pdfLoading}
                    onClick={() => downloadPdf(selectedQuote.id)}
                  >
                    <FileDown size={14} className="mr-1" /> {pdfLoading ? 'Gerando...' : 'Baixar PDF'}
                  </Button>
                  <Button variant="outline" title="Duplicar" onClick={(e) => { openDuplicate(selectedQuote, e); setDrawerOpen(false); }}>
                    <Copy size={14} />
                  </Button>
                  {selectedQuote.status === 'Draft' && (
                    <>
                      <Button variant="outline" onClick={(e) => { openEdit(selectedQuote, e); setDrawerOpen(false); }}>
                        <Pencil size={14} />
                      </Button>
                      <Button variant="outline" className="text-destructive hover:text-destructive" onClick={() => setDeleteId(selectedQuote.id)}>
                        <Trash2 size={14} />
                      </Button>
                    </>
                  )}
                </div>
              </div>
            </motion.div>
          </>
        )}
      </AnimatePresence>

      {/* ── Create / Edit Modal ──────────────────────────────────────────────── */}
      <QuoteFormModal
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

// ── Drawer section helper ─────────────────────────────────────────────────────
function DrawerSection({ title, children }: { title: string; children: React.ReactNode }) {
  return (
    <div>
      <h4 className="text-xs font-semibold text-muted-foreground uppercase tracking-wide mb-2">{title}</h4>
      {children}
    </div>
  );
}

// ── Quote Form Modal ──────────────────────────────────────────────────────────
interface QuoteFormModalProps {
  open: boolean;
  onClose: () => void;
  editQuote: Quote | null;
  duplicateFrom: Quote | null;
  /** Company defaults from Configurações; undefined while loading or when unavailable. */
  settings: CompanySettings | undefined;
  onSubmit: (body: object) => void;
  isPending: boolean;
}

const FALLBACK_VALIDITY_DAYS = 30;

function QuoteFormModal({ open, onClose, editQuote, duplicateFrom, settings, onSubmit, isPending }: QuoteFormModalProps) {
  const [form, setForm] = useState<QuoteForm>(emptyForm());

  // Read through a ref so settings arriving late never wipe what the user is typing.
  const settingsRef = useRef(settings);
  settingsRef.current = settings;

  useEffect(() => {
    if (!open) return;
    const defaults = settingsRef.current;
    const validUntil = dateInputFromToday(defaults?.quoteDefaultValidityDays ?? FALLBACK_VALIDITY_DAYS);
    if (editQuote) {
      setForm(fromQuote(editQuote));
    } else if (duplicateFrom) {
      setForm({ ...fromQuote(duplicateFrom), validUntil });
    } else {
      setForm({ ...emptyForm(), validUntil, clientNotes: defaults?.quoteDefaultClientNotes ?? '' });
    }
  }, [open, editQuote, duplicateFrom]);

  const selectedClient: SelectedClient | null = form.clientId ? { id: form.clientId, name: form.clientName } : null;
  const selectClient = (client: SelectedClient | null) =>
    setForm((f) => ({ ...f, clientId: client?.id ?? '', clientName: client?.name ?? '' }));

  const addItem = (type: QuoteItemType) =>
    setForm((f) => ({ ...f, items: [...f.items, { type, description: '', quantity: '1', unitPrice: '' }] }));

  const removeItem = (i: number) =>
    setForm((f) => ({ ...f, items: f.items.filter((_, idx) => idx !== i) }));

  const setItem = (i: number, field: keyof ItemForm, val: string) =>
    setForm((f) => ({ ...f, items: f.items.map((item, idx) => idx === i ? { ...item, [field]: val } : item) }));

  const { subtotal, total } = calcTotals(form.items, form.discount, form.discountType);
  const discountProblem = getDiscountProblem(form.discount, form.discountType, subtotal);

  const handleSubmit = () => {
    if (!form.clientId) { toast.error('Selecione um cliente'); return; }
    if (!form.description.trim()) { toast.error('Informe a descrição'); return; }
    if (form.items.length === 0) { toast.error('Adicione pelo menos um item'); return; }
    if (discountProblem) { toast.error(discountProblem); return; }
    if (isBeforeToday(form.validUntil)) { toast.error('A validade não pode estar no passado'); return; }

    onSubmit({
      clientId: form.clientId,
      description: form.description,
      clientNotes: form.clientNotes || null,
      internalNotes: form.internalNotes || null,
      discount: parseMoneyPtBR(form.discount),
      discountType: form.discountType,
      validUntil: form.validUntil || null,
      paymentType: form.paymentType,
      // The select shows 2x when an old quote has no count; send what the user sees (the API requires it).
      installmentCount: form.paymentType === 'Installment' ? (form.installmentCount ?? 2) : null,
      items: form.items
        .filter((i) => i.description)
        .map((i) => ({
          type: i.type,
          description: i.description,
          quantity: roundTo(parsePtBR(i.quantity), 4) || 1,
          unitPrice: parseMoneyPtBR(i.unitPrice),
        })),
    });
  };

  return (
    <Dialog open={open} onOpenChange={(v) => { if (!v) onClose(); }}>
      <DialogContent className="sm:max-w-2xl max-h-[90vh] overflow-y-auto">
        <DialogHeader>
          <DialogTitle>{editQuote ? 'Editar orçamento' : duplicateFrom ? 'Duplicar orçamento' : 'Novo orçamento'}</DialogTitle>
        </DialogHeader>

        <div className="space-y-4">
          {/* Client */}
          {!editQuote && (
            <div>
              <Label htmlFor="quote-client">Cliente *</Label>
              <ClientCombobox inputId="quote-client" selected={selectedClient} onSelect={selectClient} allowQuickCreate />
            </div>
          )}

          <div>
            <Label>Descrição *</Label>
            <Input placeholder="Ex: Orçamento de manutenção preventiva" value={form.description}
              onChange={(e) => setForm((f) => ({ ...f, description: e.target.value }))} className="mt-1" />
          </div>

          {/* Payment condition — placed prominently before items so users see it upfront */}
          <div className="grid grid-cols-1 sm:grid-cols-2 gap-3">
            <div>
              <Label>Condição de pagamento</Label>
              <Select
                value={encodePaymentOption(form.paymentType, form.installmentCount)}
                onValueChange={(v) => {
                  const { paymentType, installmentCount } = decodePaymentOption(v);
                  setForm((f) => ({ ...f, paymentType, installmentCount }));
                }}
              >
                <SelectTrigger className="mt-1"><SelectValue /></SelectTrigger>
                <SelectContent>
                  <SelectItem value="Cash">À vista</SelectItem>
                  <SelectItem value="Installment-2">2x</SelectItem>
                  <SelectItem value="Installment-3">3x</SelectItem>
                  <SelectItem value="Installment-4">4x</SelectItem>
                  <SelectItem value="Installment-5">5x</SelectItem>
                  <SelectItem value="Installment-6">6x</SelectItem>
                  <SelectItem value="Installment-10">10x</SelectItem>
                  <SelectItem value="Installment-12">12x</SelectItem>
                </SelectContent>
              </Select>
            </div>
            <div>
              <Label>Válido até</Label>
              <Input type="date" value={form.validUntil} min={dateInputFromToday(0)} aria-label="Válido até"
                onChange={(e) => setForm((f) => ({ ...f, validUntil: e.target.value }))} className="mt-1" />
            </div>
          </div>

          {form.paymentType === 'Installment' && form.installmentCount !== null && (
            <div className="bg-blue-50 border border-blue-200 rounded-md px-3 py-2 text-sm text-blue-700">
              Parcelas geradas automaticamente ao concluir OS ({form.installmentCount}x de{' '}
              <span className="font-semibold">{formatCurrency(total / form.installmentCount)}</span>)
            </div>
          )}

          {/* Items */}
          <div className="border rounded-lg p-4 space-y-3">
            <div className="flex items-center justify-between">
              <p className="text-sm font-semibold">Itens do orçamento</p>
              <div className="flex gap-2">
                <Button type="button" variant="outline" size="sm" onClick={() => addItem('Service')}>
                  <Plus size={13} className="mr-1" /> Serviço
                </Button>
                <Button type="button" variant="outline" size="sm" onClick={() => addItem('Part')}>
                  <Plus size={13} className="mr-1" /> Peça
                </Button>
              </div>
            </div>

            {form.items.length === 0 && (
              <p className="text-sm text-muted-foreground text-center py-4">Nenhum item ainda. Adicione serviços ou peças.</p>
            )}

            {form.items.map((item, i) => (
              <div key={i} className="flex gap-2 items-start">
                <div className="flex-1 grid grid-cols-1 sm:grid-cols-5 gap-2">
                  <div className="sm:col-span-2">
                    <Label className="text-xs">{item.type === 'Service' ? 'Serviço' : 'Peça'}</Label>
                    <Input placeholder="Descrição" value={item.description}
                      onChange={(e) => setItem(i, 'description', e.target.value)} className="mt-1 h-8 text-sm" />
                  </div>
                  <div>
                    <Label className="text-xs">Qtd</Label>
                    <Input inputMode="decimal" placeholder="1" value={item.quantity}
                      onChange={(e) => setItem(i, 'quantity', e.target.value)} className="mt-1 h-8 text-sm" />
                  </div>
                  <div>
                    <Label className="text-xs">Preço unit.</Label>
                    <MoneyInput value={item.unitPrice} aria-label={`Preço unitário do item ${i + 1}`}
                      onChange={(e) => setItem(i, 'unitPrice', e.target.value)} className="mt-1 h-8 text-sm" />
                  </div>
                  <div className="flex items-end pb-0.5">
                    <p className="text-sm font-medium text-right w-full">
                      {formatCurrency(parsePtBR(item.quantity) * parsePtBR(item.unitPrice))}
                    </p>
                  </div>
                </div>
                <button onClick={() => removeItem(i)} className="mt-6 p-1.5 text-muted-foreground hover:text-destructive shrink-0">
                  <X size={14} />
                </button>
              </div>
            ))}

            {form.items.length > 0 && (
              <div className="border-t pt-3 space-y-2">
                <div className="flex gap-3 items-end">
                  <div className="flex-1">
                    <Label className="text-xs">Desconto</Label>
                    <Input inputMode="decimal" placeholder="0" value={form.discount} aria-label="Desconto"
                      aria-invalid={!!discountProblem} aria-describedby={discountProblem ? 'quote-discount-error' : undefined}
                      onChange={(e) => setForm((f) => ({ ...f, discount: limitCents(e.target.value) }))}
                      className={cn("mt-1 h-8 text-sm", discountProblem && "border-destructive focus-visible:ring-destructive")} />
                  </div>
                  <div className="w-36">
                    <Label className="text-xs">Tipo</Label>
                    <Select value={form.discountType} onValueChange={(v) => setForm((f) => ({ ...f, discountType: v as DiscountType }))}>
                      <SelectTrigger className="mt-1 h-8 text-sm"><SelectValue /></SelectTrigger>
                      <SelectContent>
                        <SelectItem value="Percentage">% Percentual</SelectItem>
                        <SelectItem value="Fixed">R$ Fixo</SelectItem>
                      </SelectContent>
                    </Select>
                  </div>
                </div>
                {discountProblem && (
                  <p id="quote-discount-error" role="alert" className="text-xs text-destructive">{discountProblem}</p>
                )}
                <div className="bg-muted/50 rounded px-3 py-2 text-sm space-y-1">
                  <div className="flex justify-between text-muted-foreground">
                    <span>Subtotal</span><span>{formatCurrency(subtotal)}</span>
                  </div>
                  {!discountProblem && parsePtBR(form.discount) > 0 && (
                    <div className="flex justify-between text-destructive">
                      <span>Desconto</span>
                      <span>-{formatCurrency(subtotal - total)}</span>
                    </div>
                  )}
                  <div className="flex justify-between font-bold border-t pt-1">
                    <span>Total</span><span>{discountProblem ? '—' : formatCurrency(total)}</span>
                  </div>
                </div>
              </div>
            )}
          </div>

          <div>
            <Label>Observações ao cliente</Label>
            <Textarea placeholder="Texto que aparecerá no PDF do orçamento..." value={form.clientNotes}
              onChange={(e) => setForm((f) => ({ ...f, clientNotes: e.target.value }))} className="mt-1" rows={3} />
          </div>

          <div>
            <Label>Notas internas</Label>
            <Textarea placeholder="Visível apenas pela equipe..." value={form.internalNotes}
              onChange={(e) => setForm((f) => ({ ...f, internalNotes: e.target.value }))} className="mt-1" rows={2} />
          </div>

          <Button className="w-full" onClick={handleSubmit} disabled={isPending || !!discountProblem}>
            {isPending ? 'Salvando...' : editQuote ? 'Salvar alterações' : duplicateFrom ? 'Criar cópia' : 'Criar orçamento'}
          </Button>
        </div>
      </DialogContent>
    </Dialog>
  );
}
