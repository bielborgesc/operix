import { useState, useCallback, useEffect } from 'react';
import { Search, Plus, Pencil, Trash2 } from 'lucide-react';
import { useNavigate } from 'react-router-dom';
import { useQuery, useMutation, useQueryClient } from '@tanstack/react-query';
import PageHeader from '@/components/PageHeader';
import ConfirmDialog from '@/components/ConfirmDialog';
import { Button } from '@/components/ui/button';
import { Input } from '@/components/ui/input';
import { Label } from '@/components/ui/label';
import { Textarea } from '@/components/ui/textarea';
import { Select, SelectContent, SelectItem, SelectTrigger, SelectValue } from '@/components/ui/select';
import { Dialog, DialogContent, DialogHeader, DialogTitle } from '@/components/ui/dialog';
import { toast } from 'sonner';
import api from '@/lib/axios';
import { getInitials } from '@/lib/app-context';

function validateCPF(cpf: string) {
  const d = cpf.replace(/\D/g, '');
  if (d.length !== 11 || /^(\d)\1+$/.test(d)) return false;
  let sum = 0;
  for (let i = 0; i < 9; i++) sum += +d[i] * (10 - i);
  let r = (sum * 10) % 11;
  if (r === 10 || r === 11) r = 0;
  if (r !== +d[9]) return false;
  sum = 0;
  for (let i = 0; i < 10; i++) sum += +d[i] * (11 - i);
  r = (sum * 10) % 11;
  if (r === 10 || r === 11) r = 0;
  return r === +d[10];
}

function validateCNPJ(cnpj: string) {
  const d = cnpj.replace(/\D/g, '');
  if (d.length !== 14 || /^(\d)\1+$/.test(d)) return false;
  const calc = (s: string, weights: number[]) =>
    weights.reduce((acc, w, i) => acc + +s[i] * w, 0);
  const mod = (n: number) => { const r = n % 11; return r < 2 ? 0 : 11 - r; };
  const w1 = [5, 4, 3, 2, 9, 8, 7, 6, 5, 4, 3, 2];
  const w2 = [6, 5, 4, 3, 2, 9, 8, 7, 6, 5, 4, 3, 2];
  return mod(calc(d, w1)) === +d[12] && mod(calc(d, w2)) === +d[13];
}
import type { Client, PagedResponse } from '@/types';

const avatarColors = ['bg-primary', 'bg-accent', 'bg-success', 'bg-destructive', 'bg-muted-foreground'];

interface ClientForm {
  name: string;
  type: 'Individual' | 'Company';
  document: string;
  phone: string;
  email: string;
  zipCode: string;
  street: string;
  number: string;
  complement: string;
  neighborhood: string;
  city: string;
  state: string;
  notes: string;
}

const emptyForm = (): ClientForm => ({
  name: '', type: 'Individual', document: '', phone: '', email: '',
  zipCode: '', street: '', number: '', complement: '', neighborhood: '', city: '', state: '', notes: '',
});

function fromClient(c: Client): ClientForm {
  return {
    name: c.name, type: c.type, document: c.document ?? '', phone: c.phone, email: c.email ?? '',
    zipCode: c.address?.zipCode ?? '', street: c.address?.street ?? '', number: c.address?.number ?? '',
    complement: c.address?.complement ?? '', neighborhood: c.address?.neighborhood ?? '',
    city: c.address?.city ?? '', state: c.address?.state ?? '', notes: c.notes ?? '',
  };
}

export default function ClientesPage() {
  const navigate = useNavigate();
  const qc = useQueryClient();
  const [search, setSearch] = useState('');
  const [debouncedSearch, setDebouncedSearch] = useState('');
  const [page, setPage] = useState(1);

  useEffect(() => {
    const t = setTimeout(() => setDebouncedSearch(search), 400);
    return () => clearTimeout(t);
  }, [search]);
  const [modalOpen, setModalOpen] = useState(false);
  const [editClient, setEditClient] = useState<Client | null>(null);
  const [deleteId, setDeleteId] = useState<string | null>(null);
  const [form, setForm] = useState<ClientForm>(emptyForm());
  const [cepLoading, setCepLoading] = useState(false);

  const { data, isLoading } = useQuery({
    queryKey: ['clients', debouncedSearch, page],
    queryFn: async () => {
      const res = await api.get<{ data: PagedResponse<Client> }>('/api/clients', {
        params: { search: debouncedSearch || undefined, page, pageSize: 20 },
      });
      return res.data.data;
    },
    placeholderData: (prev) => prev,
  });

  const createMutation = useMutation({
    mutationFn: (body: ClientForm) => api.post('/api/clients', body),
    onSuccess: () => { qc.invalidateQueries({ queryKey: ['clients'] }); setModalOpen(false); toast.success('Cliente cadastrado!'); },
    onError: (e: any) => toast.error(e.response?.data?.message ?? 'Erro ao salvar'),
  });

  const updateMutation = useMutation({
    mutationFn: (body: ClientForm) => api.put(`/api/clients/${editClient!.id}`, body),
    onSuccess: () => { qc.invalidateQueries({ queryKey: ['clients'] }); setModalOpen(false); toast.success('Cliente atualizado!'); },
    onError: (e: any) => toast.error(e.response?.data?.message ?? 'Erro ao salvar'),
  });

  const deleteMutation = useMutation({
    mutationFn: (id: string) => api.delete(`/api/clients/${id}`),
    onSuccess: () => { qc.invalidateQueries({ queryKey: ['clients'] }); setDeleteId(null); toast.success('Cliente removido!'); },
    onError: (e: any) => { setDeleteId(null); toast.error(e.response?.data?.message ?? 'Erro ao remover'); },
  });

  const openCreate = () => { setEditClient(null); setForm(emptyForm()); setModalOpen(true); };
  const openEdit = (c: Client, e: React.MouseEvent) => { e.stopPropagation(); setEditClient(c); setForm(fromClient(c)); setModalOpen(true); };

  const handleCepLookup = useCallback(async (cep: string) => {
    if (cep.replace(/\D/g, '').length !== 8) return;
    setCepLoading(true);
    try {
      const res = await api.get<{ data: { zipCode: string; street: string; neighborhood: string; city: string; state: string } }>(
        `/api/clients/address/${cep.replace(/\D/g, '')}`,
      );
      const addr = res.data.data;
      setForm((f) => ({ ...f, street: addr.street, neighborhood: addr.neighborhood, city: addr.city, state: addr.state }));
    } catch {
      // CEP not found — leave fields as-is
    } finally {
      setCepLoading(false);
    }
  }, []);

  const handleSubmit = () => {
    if (!form.name || !form.phone) { toast.error('Nome e telefone são obrigatórios'); return; }
    if (form.document) {
      const digits = form.document.replace(/\D/g, '');
      if (form.type === 'Individual' && digits.length > 0 && !validateCPF(form.document)) {
        toast.error('CPF inválido'); return;
      }
      if (form.type === 'Company' && digits.length > 0 && !validateCNPJ(form.document)) {
        toast.error('CNPJ inválido'); return;
      }
    }
    editClient ? updateMutation.mutate(form) : createMutation.mutate(form);
  };

  const isSaving = createMutation.isPending || updateMutation.isPending;
  const clients = data?.items ?? [];
  const totalPages = data?.totalPages ?? 1;

  const set = (field: keyof ClientForm) => (e: React.ChangeEvent<HTMLInputElement | HTMLTextAreaElement>) =>
    setForm((f) => ({ ...f, [field]: e.target.value }));

  return (
    <div>
      <PageHeader
        title="Clientes"
        subtitle="Sua carteira de clientes em um só lugar"
        action={
          <Button onClick={openCreate} className="bg-accent text-accent-foreground hover:bg-accent/90">
            <Plus size={16} className="mr-1" /> Novo cliente
          </Button>
        }
      />

      <div className="relative mb-6 max-w-md">
        <Search size={16} className="absolute left-3 top-1/2 -translate-y-1/2 text-muted-foreground" />
        <Input placeholder="Buscar cliente..." value={search} onChange={(e) => { setSearch(e.target.value); setPage(1); }} className="pl-9" />
      </div>

      {isLoading ? (
        <div className="text-center py-16 text-muted-foreground text-sm">Carregando...</div>
      ) : clients.length === 0 ? (
        <div className="text-center py-16 text-muted-foreground text-sm">
          {search ? 'Nenhum cliente encontrado para essa busca.' : 'Nenhum cliente cadastrado ainda.'}
        </div>
      ) : (
        <div className="grid grid-cols-1 sm:grid-cols-2 lg:grid-cols-3 gap-4">
          {clients.map((c, i) => (
            <div
              key={c.id}
              onClick={() => navigate(`/clientes/${c.id}`)}
              className="bg-card rounded-lg shadow-sm p-5 cursor-pointer hover:shadow-md transition-shadow group relative"
            >
              <div className="flex items-center gap-3 mb-3">
                <div className={`w-10 h-10 rounded-full ${avatarColors[i % avatarColors.length]} flex items-center justify-center text-sm font-semibold text-primary-foreground shrink-0`}>
                  {getInitials(c.name)}
                </div>
                <div className="min-w-0">
                  <p className="font-semibold text-foreground truncate">{c.name}</p>
                  <p className="text-xs text-muted-foreground truncate">{c.email ?? '—'}</p>
                </div>
              </div>
              <p className="text-sm text-muted-foreground">{c.phone}</p>
              {c.document && (
                <p className="text-xs text-muted-foreground mt-1">{c.document}</p>
              )}
              <div className="absolute top-3 right-3 flex gap-1 opacity-0 group-hover:opacity-100 transition-opacity" onClick={(e) => e.stopPropagation()}>
                <button onClick={(e) => openEdit(c, e)} className="p-1.5 rounded hover:bg-muted text-muted-foreground hover:text-foreground">
                  <Pencil size={14} />
                </button>
                <button onClick={(e) => { e.stopPropagation(); setDeleteId(c.id); }} className="p-1.5 rounded hover:bg-muted text-muted-foreground hover:text-destructive">
                  <Trash2 size={14} />
                </button>
              </div>
            </div>
          ))}
        </div>
      )}

      {totalPages > 1 && (
        <div className="flex justify-center gap-2 mt-6">
          <Button variant="outline" size="sm" disabled={page <= 1} onClick={() => setPage((p) => p - 1)}>Anterior</Button>
          <span className="text-sm text-muted-foreground self-center">Página {page} de {totalPages}</span>
          <Button variant="outline" size="sm" disabled={page >= totalPages} onClick={() => setPage((p) => p + 1)}>Próxima</Button>
        </div>
      )}

      {/* Create / Edit modal */}
      <Dialog open={modalOpen} onOpenChange={setModalOpen}>
        <DialogContent className="sm:max-w-lg max-h-[90vh] overflow-y-auto">
          <DialogHeader>
            <DialogTitle>{editClient ? 'Editar cliente' : 'Novo cliente'}</DialogTitle>
          </DialogHeader>
          <div className="space-y-4">
            <div className="grid grid-cols-2 gap-3">
              <div className="col-span-2">
                <Label>Nome completo *</Label>
                <Input placeholder="Nome do cliente" value={form.name} onChange={set('name')} className="mt-1" />
              </div>
              <div>
                <Label>Tipo</Label>
                <Select value={form.type} onValueChange={(v) => setForm((f) => ({ ...f, type: v as any }))}>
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
                  <Input
                    placeholder="00000-000"
                    value={form.zipCode}
                    onChange={set('zipCode')}
                    onBlur={(e) => handleCepLookup(e.target.value)}
                    className="mt-1"
                  />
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

            <Button className="w-full" onClick={handleSubmit} disabled={isSaving}>
              {isSaving ? 'Salvando...' : editClient ? 'Salvar alterações' : 'Cadastrar cliente'}
            </Button>
          </div>
        </DialogContent>
      </Dialog>

      <ConfirmDialog
        open={!!deleteId}
        onClose={() => setDeleteId(null)}
        onConfirm={() => deleteMutation.mutate(deleteId!)}
        title="Remover cliente?"
        description="Esta ação é irreversível. O cliente só pode ser removido se não tiver ordens de serviço ativas."
      />
    </div>
  );
}
