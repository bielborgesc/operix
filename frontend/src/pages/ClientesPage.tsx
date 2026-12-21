import { useEffect, useState } from 'react';
import { Search, Plus } from 'lucide-react';
import { useQuery, useMutation, useQueryClient } from '@tanstack/react-query';
import { toast } from 'sonner';
import { useCompanyStore } from '@/stores/companyStore';
import { usePermissions } from '@/hooks/use-permissions';
import PageHeader from '@/components/PageHeader';
import QueryError from '@/components/QueryError';
import ConfirmDialog from '@/components/ConfirmDialog';
import EmptyState from '@/components/EmptyState';
import Pagination from '@/components/Pagination';
import { Skeleton } from '@/components/ui/skeleton';
import { Button } from '@/components/ui/button';
import { Input } from '@/components/ui/input';
import api from '@/lib/axios';
import { getApiErrorMessage } from '@/lib/api-error';
import type { Client, ClientView, PagedResponse } from '@/types';
import { clientFormToRequest, type ClientForm } from '@/features/clientes/client-form';
import ClientCard from '@/features/clientes/components/ClientCard';
import ClientFormDialog from '@/features/clientes/components/ClientFormDialog';

export default function ClientesPage() {
  const { canEditClients } = usePermissions();
  const qc = useQueryClient();
  const { companyId } = useCompanyStore();
  const [search, setSearch] = useState('');
  const [debouncedSearch, setDebouncedSearch] = useState('');
  const [page, setPage] = useState(1);
  const [formOpen, setFormOpen] = useState(false);
  const [editClient, setEditClient] = useState<Client | null>(null);
  const [deleteId, setDeleteId] = useState<string | null>(null);

  useEffect(() => {
    const t = setTimeout(() => setDebouncedSearch(search), 400);
    return () => clearTimeout(t);
  }, [search]);

  const { data, isLoading, isError, error, refetch } = useQuery({
    queryKey: ['clients', companyId, debouncedSearch, page],
    queryFn: async () => {
      const res = await api.get<{ data: PagedResponse<ClientView> }>('/api/clients', {
        params: { search: debouncedSearch || undefined, page, pageSize: 20 },
      });
      return res.data.data;
    },
    placeholderData: (prev) => prev,
  });

  const saveMutation = useMutation({
    mutationFn: (form: ClientForm) => editClient
      ? api.put(`/api/clients/${editClient.id}`, clientFormToRequest(form))
      : api.post('/api/clients', clientFormToRequest(form)),
    onSuccess: () => {
      qc.invalidateQueries({ queryKey: ['clients'] });
      setFormOpen(false);
      toast.success(editClient ? 'Cliente atualizado!' : 'Cliente cadastrado!');
    },
  });

  const deleteMutation = useMutation({
    mutationFn: (id: string) => api.delete(`/api/clients/${id}`),
    onSuccess: () => { qc.invalidateQueries({ queryKey: ['clients'] }); setDeleteId(null); toast.success('Cliente removido!'); },
    onError: (e) => { setDeleteId(null); toast.error(getApiErrorMessage(e, 'Erro ao remover')); },
  });

  const openCreate = () => { setEditClient(null); setFormOpen(true); };
  const openEdit = (client: Client) => { setEditClient(client); setFormOpen(true); };

  const clients = data?.items ?? [];
  const totalPages = data?.totalPages ?? 1;

  return (
    <div>
      <PageHeader
        title="Clientes"
        subtitle={canEditClients ? 'Sua carteira de clientes em um só lugar' : 'Clientes das suas ordens de serviço'}
        action={canEditClients && (
          <Button onClick={openCreate} className="shrink-0 bg-accent text-accent-foreground hover:bg-accent/90">
            <Plus size={16} className="mr-1" aria-hidden /> Novo cliente
          </Button>
        )}
      />

      <div className="relative mb-6 max-w-md">
        <Search size={16} className="absolute left-3 top-1/2 -translate-y-1/2 text-muted-foreground" aria-hidden />
        <Input type="search" aria-label="Buscar cliente" placeholder="Buscar cliente..." value={search}
          onChange={(e) => { setSearch(e.target.value); setPage(1); }} className="pl-9" />
      </div>

      {isLoading ? (
        <ClientGridSkeleton />
      ) : isError ? (
        <QueryError error={error} onRetry={() => refetch()} what="os clientes" />
      ) : clients.length === 0 ? (
        search ? (
          <EmptyState message="Nenhum cliente encontrado para essa busca." actionLabel="Limpar busca" onAction={() => setSearch('')} />
        ) : canEditClients ? (
          <EmptyState message="Nenhum cliente cadastrado ainda." actionLabel="Novo cliente" onAction={openCreate} />
        ) : (
          <EmptyState message="Os clientes das suas ordens de serviço aparecem aqui." />
        )
      ) : (
        <ul className="grid grid-cols-1 gap-4 sm:grid-cols-2 lg:grid-cols-3">
          {clients.map((client) => (
            <ClientCard key={client.id} client={client} canEdit={canEditClients} onEdit={openEdit} onDelete={(c) => setDeleteId(c.id)} />
          ))}
        </ul>
      )}

      <Pagination page={page} totalPages={totalPages} onPageChange={setPage} />

      <ClientFormDialog open={formOpen} onOpenChange={setFormOpen} client={editClient} onSave={(form) => saveMutation.mutateAsync(form)} />

      <ConfirmDialog
        open={!!deleteId}
        onClose={() => setDeleteId(null)}
        onConfirm={() => deleteMutation.mutate(deleteId!)}
        title="Remover cliente?"
        description="O cadastro será apagado e não dá para desfazer. Clientes com OS em aberto não podem ser removidos."
        confirmLabel="Remover"
      />
    </div>
  );
}

function ClientGridSkeleton() {
  return (
    <div role="status" aria-label="Carregando" className="grid grid-cols-1 gap-4 sm:grid-cols-2 lg:grid-cols-3">
      {Array.from({ length: 6 }, (_, i) => (
        <div key={i} className="space-y-3 rounded-lg bg-card p-5 shadow-sm">
          <div className="flex items-center gap-3">
            <Skeleton className="h-10 w-10 rounded-full" />
            <div className="flex-1 space-y-2"><Skeleton className="h-4 w-2/3" /><Skeleton className="h-3 w-1/2" /></div>
          </div>
          <Skeleton className="h-3 w-1/3" />
        </div>
      ))}
    </div>
  );
}
