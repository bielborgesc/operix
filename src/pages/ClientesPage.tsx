import { useState } from 'react';
import { Search, Plus } from 'lucide-react';
import { useNavigate } from 'react-router-dom';
import PageHeader from '@/components/PageHeader';
import { Button } from '@/components/ui/button';
import { Input } from '@/components/ui/input';
import { Label } from '@/components/ui/label';
import { Textarea } from '@/components/ui/textarea';
import { Dialog, DialogContent, DialogHeader, DialogTitle } from '@/components/ui/dialog';
import { clients, getInitials } from '@/lib/dummy-data';
import { useApp } from '@/lib/app-context';
import { toast } from 'sonner';

const avatarColors = ['bg-primary', 'bg-accent', 'bg-success', 'bg-destructive', 'bg-muted-foreground'];

export default function ClientesPage() {
  const { currentCompany } = useApp();
  const [search, setSearch] = useState('');
  const [newOpen, setNewOpen] = useState(false);
  const navigate = useNavigate();

  const companyClients = clients.filter(c => c.companyId === currentCompany.id);
  const filtered = companyClients.filter(c => c.name.toLowerCase().includes(search.toLowerCase()));

  return (
    <div>
      <PageHeader
        title="Clientes"
        subtitle="Sua carteira de clientes em um só lugar"
        action={<Button onClick={() => setNewOpen(true)} className="bg-accent text-accent-foreground hover:bg-accent/90"><Plus size={16} className="mr-1" /> Novo cliente</Button>}
      />

      <div className="relative mb-6 max-w-md">
        <Search size={16} className="absolute left-3 top-1/2 -translate-y-1/2 text-muted-foreground" />
        <Input placeholder="Buscar cliente..." value={search} onChange={e => setSearch(e.target.value)} className="pl-9" />
      </div>

      <div className="grid grid-cols-1 sm:grid-cols-2 lg:grid-cols-3 gap-4">
        {filtered.map((c, i) => (
          <div
            key={c.id}
            onClick={() => navigate(`/clientes/${c.id}`)}
            className="bg-card rounded-lg shadow-sm p-5 cursor-pointer hover:shadow-md transition-shadow group relative"
          >
            <div className="flex items-center gap-3 mb-3">
              <div className={`w-10 h-10 rounded-full ${avatarColors[i % avatarColors.length]} flex items-center justify-center text-sm font-semibold text-primary-foreground`}>
                {getInitials(c.name)}
              </div>
              <div>
                <p className="font-semibold text-foreground">{c.name}</p>
                <p className="text-xs text-muted-foreground">{c.email}</p>
              </div>
            </div>
            <p className="text-sm text-muted-foreground">{c.phone}</p>
            <span className="inline-block mt-2 text-xs bg-primary/10 text-primary px-2 py-0.5 rounded-full">
              {c.osCount} ordens de serviço
            </span>
            <div className="absolute inset-0 bg-foreground/5 rounded-lg opacity-0 group-hover:opacity-100 flex items-center justify-center transition-opacity">
              <span className="bg-card px-3 py-1.5 rounded-md text-sm font-medium shadow">Ver detalhes</span>
            </div>
          </div>
        ))}
      </div>

      <Dialog open={newOpen} onOpenChange={setNewOpen}>
        <DialogContent className="sm:max-w-lg">
          <DialogHeader><DialogTitle>Novo cliente</DialogTitle></DialogHeader>
          <div className="space-y-4">
            <div><Label>Nome completo</Label><Input placeholder="Nome do cliente" className="mt-1" /></div>
            <div><Label>CPF/CNPJ</Label><Input placeholder="000.000.000-00" className="mt-1" /></div>
            <div className="grid grid-cols-1 sm:grid-cols-2 gap-3">
              <div><Label>Telefone</Label><Input placeholder="(00) 00000-0000" className="mt-1" /></div>
              <div><Label>E-mail</Label><Input placeholder="email@exemplo.com" className="mt-1" /></div>
            </div>
            <div><Label>Endereço</Label><Input placeholder="Rua, número — Cidade/UF" className="mt-1" /></div>
            <div><Label>Observações</Label><Textarea placeholder="Opcional..." className="mt-1" /></div>
            <Button className="w-full" onClick={() => { setNewOpen(false); toast.success('Cliente cadastrado com sucesso!'); }}>Salvar</Button>
          </div>
        </DialogContent>
      </Dialog>
    </div>
  );
}
