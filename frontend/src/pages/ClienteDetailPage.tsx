import { useParams, Link } from 'react-router-dom';
import { ArrowLeft, Pencil, MapPin, Phone, Mail, FileText } from 'lucide-react';
import { useState } from 'react';
import { useQuery, useMutation, useQueryClient } from '@tanstack/react-query';
import { toast } from 'sonner';
import StatusBadge from '@/components/StatusBadge';
import QueryError from '@/components/QueryError';
import Avatar from '@/components/Avatar';
import ListSkeleton from '@/components/ListSkeleton';
import { Skeleton } from '@/components/ui/skeleton';
import { Button } from '@/components/ui/button';
import { usePermissions } from '@/hooks/usePermissions';
import { cn, formatCurrency, getFinancialStatusLabel } from '@/lib/utils';
import api from '@/lib/axios';
import { getApiErrorStatus } from '@/lib/api-error';
import { formatDateOnly, formatTimestampDate } from '@/lib/date';
import type { ClientView, PagedResponse, ServiceOrder, FinancialEntry } from '@/types';
import { clientFormToRequest, isFullClient, type ClientForm } from '@/features/clientes/client-form';
import ClientFormDialog from '@/features/clientes/components/ClientFormDialog';
import { formatDocument, maskPhone } from '@/lib/masks';

export default function ClienteDetailPage() {
  const { canEditClients, canViewFinancial } = usePermissions();
  // Technicians get 403 on financial data, so they only see the service orders tab.
  const visibleTabs = canViewFinancial ? (['os', 'financeiro'] as const) : (['os'] as const);
  const { id } = useParams<{ id: string }>();
  const qc = useQueryClient();
  const [tab, setTab] = useState<'os' | 'financeiro'>('os');
  const [editOpen, setEditOpen] = useState(false);

  const { data: client, isLoading, isError, error, refetch } = useQuery({
    queryKey: ['client', id],
    queryFn: async () => {
      const res = await api.get<{ data: ClientView }>(`/api/clients/${id}`);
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
    enabled: !!id && tab === 'financeiro' && canViewFinancial,
  });

  const updateMutation = useMutation({
    mutationFn: (body: ClientForm) => api.put(`/api/clients/${id}`, clientFormToRequest(body)),
    onSuccess: () => {
      qc.invalidateQueries({ queryKey: ['client', id] });
      qc.invalidateQueries({ queryKey: ['clients'] });
      setEditOpen(false);
      toast.success('Cliente atualizado!');
    },
  });

  if (isLoading) {
    return (
      <div role="status" aria-label="Carregando" className="space-y-6">
        <Skeleton className="h-4 w-40" />
        <div className="flex items-center gap-4 rounded-lg bg-card p-6 shadow-sm">
          <Skeleton className="h-14 w-14 rounded-full" />
          <div className="flex-1 space-y-2"><Skeleton className="h-5 w-1/3" /><Skeleton className="h-4 w-1/2" /></div>
        </div>
        <ListSkeleton rows={3} />
      </div>
    );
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

  const fullClient = isFullClient(client) ? client : null;
  const addressLine = [fullClient?.address?.street, fullClient?.address?.number, fullClient?.address?.city, fullClient?.address?.state]
    .filter(Boolean).join(', ');

  const orders = ordersQuery.data ?? [];
  const financial = financialQuery.data ?? [];
  const activeTabQuery = tab === 'os' ? ordersQuery : financialQuery;

  return (
    <div>
      <Link to="/clientes" className="inline-flex items-center gap-1 text-sm text-muted-foreground hover:text-foreground mb-4">
        <ArrowLeft size={16} aria-hidden /> Voltar para clientes
      </Link>

      <div className="bg-card rounded-lg shadow-sm p-4 sm:p-6 mb-6 flex flex-col sm:flex-row items-start sm:items-center justify-between gap-4">
        <div className="flex min-w-0 items-center gap-4">
          <Avatar name={client.name} seed={client.id} className="w-14 h-14 shrink-0 text-lg" />
          <div className="min-w-0">
            <h1 className="text-xl font-bold text-foreground [overflow-wrap:anywhere]">{client.name}</h1>
            <div className="flex flex-wrap gap-x-4 gap-y-1 mt-1">
              {client.phone && (
                <a href={`tel:${client.phone.replace(/[^\d+]/g, '')}`} className="text-sm text-muted-foreground hover:text-foreground flex items-center gap-1"><Phone size={13} aria-hidden />{maskPhone(client.phone)}</a>
              )}
              {fullClient?.email && (
                <a href={`mailto:${fullClient.email}`} className="flex min-w-0 items-center gap-1 text-sm text-muted-foreground hover:text-foreground [overflow-wrap:anywhere]"><Mail size={13} className="shrink-0" aria-hidden />{fullClient.email}</a>
              )}
              {addressLine && (
                <span className="text-sm text-muted-foreground flex items-center gap-1"><MapPin size={13} className="shrink-0" aria-hidden />{addressLine}</span>
              )}
            </div>
            {fullClient?.document && (
              <p className="text-xs text-muted-foreground mt-1 flex items-center gap-1"><FileText size={12} aria-hidden />{formatDocument(fullClient.document)}</p>
            )}
          </div>
        </div>
        {canEditClients && fullClient && (
          <Button variant="outline" onClick={() => setEditOpen(true)}>
            <Pencil size={14} className="mr-1" aria-hidden /> Editar
          </Button>
        )}
      </div>

      {visibleTabs.length > 1 ? (
        <div role="tablist" aria-label="Histórico do cliente" className="flex gap-2 mb-4">
          {visibleTabs.map((t) => (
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
              {t === 'os' ? 'Ordens de Serviço' : 'Histórico financeiro'}
            </button>
          ))}
        </div>
      ) : (
        // A single tab is just a section title.
        <h3 className="font-semibold text-foreground mb-3">Ordens de Serviço</h3>
      )}

      <div className="bg-card rounded-lg shadow-sm overflow-x-auto">
        {activeTabQuery.isLoading ? (
          <ListSkeleton rows={3} />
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
                  <td className="p-4 font-medium tabular-nums">
                    <Link to={`/ordens?os=${o.id}`} className="text-primary underline-offset-4 hover:underline">{o.number}</Link>
                  </td>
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
                  <td className="p-4"><StatusBadge status={f.status} label={getFinancialStatusLabel(f.status)} /></td>
                </tr>
              ))}
            </tbody>
          </table>
        )}
      </div>

      {fullClient && (
        <ClientFormDialog open={editOpen} onOpenChange={setEditOpen} client={fullClient} onSave={(form) => updateMutation.mutateAsync(form)} />
      )}
    </div>
  );
}
