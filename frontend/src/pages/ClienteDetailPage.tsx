import { useParams, Link } from 'react-router-dom';
import { ArrowLeft, Pencil, MapPin, Phone, Mail, FileText, Loader2 } from 'lucide-react';
import { useState, useCallback } from 'react';
import { useQuery, useMutation, useQueryClient } from '@tanstack/react-query';
import StatusBadge from '@/components/StatusBadge';
import { Button } from '@/components/ui/button';
import { Input } from '@/components/ui/input';
import { Label } from '@/components/ui/label';
import { Textarea } from '@/components/ui/textarea';
import { Select, SelectContent, SelectItem, SelectTrigger, SelectValue } from '@/components/ui/select';
import { Dialog, DialogContent, DialogHeader, DialogTitle } from '@/components/ui/dialog';
import { toast } from 'sonner';
import { useSingleSubmit } from '@/hooks/useSingleSubmit';
import { cn, formatCurrency, getInitials, validateCPF, validateCNPJ } from '@/lib/utils';
import api from '@/lib/axios';
import QueryError from '@/components/QueryError';
import { getApiErrorMessage, getApiErrorStatus } from '@/lib/api-error';
import { formatDateOnly, formatTimestampDate } from '@/lib/date';
import type { Client, ClientType, PagedResponse, ServiceOrder, FinancialEntry } from '@/types';

const avatarColors = ['bg-primary', 'bg-accent', 'bg-success', 'bg-destructive', 'bg-muted-foreground'];

interface ClientForm {
  name: string; type: 'Individual' | 'Company'; document: string;
  phone: string; email: string; zipCode: string; street: string;
  number: string; complement: string; neighborhood: string; city: string; state: string; notes: string;
}

function fromClient(c: Client): ClientForm {
  return {
    name: c.name, type: c.type, document: c.document ?? '', phone: c.phone, email: c.email ?? '',
    zipCode: c.address?.zipCode ?? '', street: c.address?.street ?? '', number: c.address?.number ?? '',
    complement: c.address?.complement ?? '', neighborhood: c.address?.neighborhood ?? '',
    city: c.address?.city ?? '', state: c.address?.state ?? '', notes: c.notes ?? '',
  };
}

export default function ClienteDetailPage() {
  const { id } = useParams<{ id: string }>();
  const qc = useQueryClient();
  const [tab, setTab] = useState<'os' | 'financeiro'>('os');
  const [editOpen, setEditOpen] = useState(false);
  const [form, setForm] = useState<ClientForm | null>(null);
  const [cepLoading, setCepLoading] = useState(false);

  const { data: client, isLoading, isError, error, refetch } = useQuery({
    queryKey: ['client', id],
    queryFn: async () => {
      const res = await api.get<{ data: Client }>(`/api/clients/${id}`);
      return res.data.data;
    },
    enabled: !!id,
  });

  const ordersQuery = useQuery({
    queryKey: ['client-orders', id],
    queryFn: async () => {
      const res = await api.get<{ data: PagedResponse<ServiceOrder> }>('/api/service-orders', {
        params: { clientId: id, pageSize: 50 },
      });
      return res.data.data.items;
    },
    enabled: !!id && tab === 'os',
  });

  const financialQuery = useQuery({
    queryKey: ['client-financial', id],
    queryFn: async () => {
      const res = await api.get<{ data: PagedResponse<FinancialEntry> }>('/api/financial', {
        params: { clientId: id, pageSize: 50 },
      });
      return res.data.data.items;
    },
    enabled: !!id && tab === 'financeiro',
  });

  const updateMutation = useMutation({
    mutationFn: (body: ClientForm) => api.put(`/api/clients/${id}`, body),
    onSuccess: () => {
      qc.invalidateQueries({ queryKey: ['client', id] });
      qc.invalidateQueries({ queryKey: ['clients'] });
      setEditOpen(false);
      toast.success('Cliente atualizado!');
    },
    onError: (e) => toast.error(getApiErrorMessage(e, 'Erro ao salvar')),
  });

  const handleCepLookup = useCallback(async (cep: string) => {
    if (cep.replace(/\D/g, '').length !== 8) return;
    setCepLoading(true);
    try {
      const res = await api.get(`/api/clients/address/${cep.replace(/\D/g, '')}`);
      const addr = res.data.data;
      setForm((f) => f ? { ...f, street: addr.street, neighborhood: addr.neighborhood, city: addr.city, state: addr.state } : f);
    } catch { /* ignore */ } finally { setCepLoading(false); }
  }, []);

  const submitOnce = useSingleSubmit(updateMutation.isPending);

  const handleSubmit = () => {
    if (!form) return;
    if (!form.name || !form.phone) { toast.error('Nome e telefone são obrigatórios'); return; }
    if (form.document) {
      const digits = form.document.replace(/\D/g, '');
      if (form.type === 'Individual' && digits.length > 0 && !validateCPF(form.document)) { toast.error('CPF inválido'); return; }
      if (form.type === 'Company' && digits.length > 0 && !validateCNPJ(form.document)) { toast.error('CNPJ inválido'); return; }
    }
    submitOnce(() => updateMutation.mutate(form));
  };

  const set = (field: keyof ClientForm) => (e: React.ChangeEvent<HTMLInputElement | HTMLTextAreaElement>) =>
    setForm((f) => f ? { ...f, [field]: e.target.value } : f);

  if (isLoading) {
    return <div className="p-8 text-muted-foreground text-sm">Carregando...</div>;
  }

  if (isError && getApiErrorStatus(error) !== 404) {
    return <QueryError error={error} onRetry={() => refetch()} what="o cliente" />;
  }

  if (!client) {
    return (
      <div className="p-8 text-muted-foreground">
        Cliente não encontrado. <Link to="/clientes" className="text-primary hover:underline">Voltar para clientes</Link>
      </div>
    );
  }

  const colorIdx = parseInt(id?.slice(-1) ?? '0', 16) % avatarColors.length;
  const addressLine = [client.address?.street, client.address?.number, client.address?.city, client.address?.state]
    .filter(Boolean).join(', ');

  const orders = ordersQuery.data ?? [];
  const financial = financialQuery.data ?? [];
  const activeTabQuery = tab === 'os' ? ordersQuery : financialQuery;

  return (
    <div>
      <Link to="/clientes" className="inline-flex items-center gap-1 text-sm text-muted-foreground hover:text-foreground mb-4">
        <ArrowLeft size={16} /> Voltar para clientes
      </Link>

      <div className="bg-card rounded-lg shadow-sm p-4 sm:p-6 mb-6 flex flex-col sm:flex-row items-start sm:items-center justify-between gap-4">
        <div className="flex items-center gap-4">
          <div className={`w-14 h-14 rounded-full ${avatarColors[colorIdx]} flex items-center justify-center text-lg font-bold text-primary-foreground shrink-0`}>
            {getInitials(client.name)}
          </div>
          <div>
            <h2 className="text-xl font-bold text-foreground">{client.name}</h2>
            <div className="flex flex-wrap gap-x-4 gap-y-1 mt-1">
              {client.phone && (
                <span className="text-sm text-muted-foreground flex items-center gap-1"><Phone size={13} />{client.phone}</span>
              )}
              {client.email && (
                <span className="text-sm text-muted-foreground flex items-center gap-1"><Mail size={13} />{client.email}</span>
              )}
              {addressLine && (
                <span className="text-sm text-muted-foreground flex items-center gap-1"><MapPin size={13} />{addressLine}</span>
              )}
            </div>
            {client.document && (
              <p className="text-xs text-muted-foreground mt-1 flex items-center gap-1"><FileText size={12} />{client.document}</p>
            )}
          </div>
        </div>
        <Button variant="outline" onClick={() => { setForm(fromClient(client)); setEditOpen(true); }}>
          <Pencil size={14} className="mr-1" /> Editar
        </Button>
      </div>

      <div className="flex gap-2 mb-4">
        {(['os', 'financeiro'] as const).map((t) => (
          <button
            key={t}
            onClick={() => setTab(t)}
            className={cn(
              "px-4 py-2 rounded-md text-sm font-medium transition-colors",
              tab === t ? "bg-primary text-primary-foreground" : "bg-muted text-muted-foreground hover:bg-muted/80",
            )}
          >
            {t === 'os' ? 'Ordens de Serviço' : 'Histórico financeiro'}
          </button>
        ))}
      </div>

      <div className="bg-card rounded-lg shadow-sm overflow-x-auto">
        {activeTabQuery.isLoading ? (
          <p className="p-8 text-center text-sm text-muted-foreground">Carregando...</p>
        ) : activeTabQuery.isError ? (
          <QueryError
            error={activeTabQuery.error}
            onRetry={() => activeTabQuery.refetch()}
            what={tab === 'os' ? 'as ordens de serviço' : 'o histórico financeiro'}
          />
        ) : tab === 'os' ? (
          <table className="w-full text-sm min-w-[400px]">
            <thead>
              <tr className="border-b text-left text-muted-foreground">
                <th className="p-4 font-medium">#OS</th>
                <th className="p-4 font-medium">Descrição</th>
                <th className="p-4 font-medium">Status</th>
                <th className="p-4 font-medium hidden sm:table-cell">Valor</th>
                <th className="p-4 font-medium hidden md:table-cell">Data</th>
              </tr>
            </thead>
            <tbody>
              {orders.length === 0 ? (
                <tr><td colSpan={5} className="p-8 text-center text-muted-foreground">Nenhuma OS encontrada.</td></tr>
              ) : orders.map((o) => (
                <tr key={o.id} className="border-b last:border-0 hover:bg-muted/30">
                  <td className="p-4 font-medium">{o.number}</td>
                  <td className="p-4 max-w-[200px] truncate">{o.description}</td>
                  <td className="p-4"><StatusBadge status={o.status} /></td>
                  <td className="p-4 hidden sm:table-cell">{formatCurrency(o.totalValue)}</td>
                  <td className="p-4 text-muted-foreground hidden md:table-cell">
                    {formatTimestampDate(o.createdAt)}
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
        ) : (
          <table className="w-full text-sm min-w-[400px]">
            <thead>
              <tr className="border-b text-left text-muted-foreground">
                <th className="p-4 font-medium">Descrição</th>
                <th className="p-4 font-medium">Vencimento</th>
                <th className="p-4 font-medium">Valor</th>
                <th className="p-4 font-medium">Status</th>
              </tr>
            </thead>
            <tbody>
              {financial.length === 0 ? (
                <tr><td colSpan={4} className="p-8 text-center text-muted-foreground">Nenhum lançamento encontrado.</td></tr>
              ) : financial.map((f) => (
                <tr key={f.id} className="border-b last:border-0 hover:bg-muted/30">
                  <td className="p-4">{f.description}</td>
                  <td className="p-4 text-muted-foreground">{formatDateOnly(f.dueDate)}</td>
                  <td className="p-4 font-medium">{formatCurrency(f.amount)}</td>
                  <td className="p-4"><StatusBadge status={f.status} /></td>
                </tr>
              ))}
            </tbody>
          </table>
        )}
      </div>

      <Dialog open={editOpen} onOpenChange={setEditOpen}>
        <DialogContent className="sm:max-w-lg max-h-[90vh] overflow-y-auto">
          <DialogHeader><DialogTitle>Editar cliente</DialogTitle></DialogHeader>
          {form && (
            <div className="space-y-4">
              <div className="grid grid-cols-2 gap-3">
                <div className="col-span-2">
                  <Label>Nome completo *</Label>
                  <Input placeholder="Nome do cliente" value={form.name} onChange={set('name')} className="mt-1" />
                </div>
                <div>
                  <Label>Tipo</Label>
                  <Select value={form.type} onValueChange={(v) => setForm((f) => f ? { ...f, type: v as ClientType } : f)}>
                    <SelectTrigger className="mt-1"><SelectValue /></SelectTrigger>
                    <SelectContent>
                      <SelectItem value="Individual">Pessoa Física</SelectItem>
                      <SelectItem value="Company">Pessoa Jurídica</SelectItem>
                    </SelectContent>
                  </Select>
                </div>
                <div>
                  <Label>CPF/CNPJ</Label>
                  <Input placeholder="000.000.000-00" value={form.document} onChange={set('document')} className="mt-1" />
                </div>
                <div>
                  <Label>Telefone *</Label>
                  <Input placeholder="(00) 00000-0000" value={form.phone} onChange={set('phone')} className="mt-1" />
                </div>
                <div>
                  <Label>E-mail</Label>
                  <Input placeholder="email@exemplo.com" value={form.email} onChange={set('email')} className="mt-1" />
                </div>
              </div>
              <div className="border-t pt-4">
                <p className="text-sm font-medium text-foreground mb-3">Endereço</p>
                <div className="grid grid-cols-2 gap-3">
                  <div>
                    <Label>CEP</Label>
                    <Input placeholder="00000-000" value={form.zipCode} onChange={set('zipCode')}
                      onBlur={(e) => handleCepLookup(e.target.value)} className="mt-1" />
                    {cepLoading && <p className="text-xs text-muted-foreground mt-1">Buscando endereço...</p>}
                  </div>
                  <div>
                    <Label>Número</Label>
                    <Input placeholder="Nº" value={form.number} onChange={set('number')} className="mt-1" />
                  </div>
                  <div className="col-span-2">
                    <Label>Logradouro</Label>
                    <Input placeholder="Rua / Av." value={form.street} onChange={set('street')} className="mt-1" />
                  </div>
                  <div>
                    <Label>Complemento</Label>
                    <Input placeholder="Apto, bloco..." value={form.complement} onChange={set('complement')} className="mt-1" />
                  </div>
                  <div>
                    <Label>Bairro</Label>
                    <Input value={form.neighborhood} onChange={set('neighborhood')} className="mt-1" />
                  </div>
                  <div>
                    <Label>Cidade</Label>
                    <Input value={form.city} onChange={set('city')} className="mt-1" />
                  </div>
                  <div>
                    <Label>Estado</Label>
                    <Input placeholder="SP" maxLength={2} value={form.state} onChange={set('state')} className="mt-1" />
                  </div>
                </div>
              </div>
              <div>
                <Label>Observações</Label>
                <Textarea placeholder="Opcional..." value={form.notes} onChange={set('notes')} className="mt-1" rows={3} />
              </div>
              <Button className="w-full" onClick={handleSubmit} disabled={updateMutation.isPending}>
                {updateMutation.isPending ? <><Loader2 size={14} className="mr-1 animate-spin" /> Salvando...</> : 'Salvar alterações'}
              </Button>
            </div>
          )}
        </DialogContent>
      </Dialog>
    </div>
  );
}
