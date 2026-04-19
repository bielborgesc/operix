import { useState } from 'react';
import PageHeader from '@/components/PageHeader';
import { Button } from '@/components/ui/button';
import { Input } from '@/components/ui/input';
import { Label } from '@/components/ui/label';
import { Textarea } from '@/components/ui/textarea';
import { Select, SelectContent, SelectItem, SelectTrigger, SelectValue } from '@/components/ui/select';
import { Dialog, DialogContent, DialogHeader, DialogTitle } from '@/components/ui/dialog';
import ConfirmDialog from '@/components/ConfirmDialog';
import StatusBadge from '@/components/StatusBadge';
import { getInitials } from '@/lib/app-context';
import { getRoleLabel, getRoleColor } from '@/lib/dummy-data';
import { useAuthStore } from '@/stores/authStore';
import { useCompanyStore } from '@/stores/companyStore';
import { useApp } from '@/lib/app-context';
import { cn } from '@/lib/utils';
import { toast } from 'sonner';
import { Plus, Trash2, Send, Eye, EyeOff, Building2 } from 'lucide-react';

export default function ConfiguracoesPage() {
  const [tab, setTab] = useState<'empresa' | 'membros' | 'conta'>('empresa');

  const tabs = [
    { key: 'empresa' as const, label: 'Minha empresa' },
    { key: 'membros' as const, label: 'Membros' },
    { key: 'conta' as const, label: 'Minha conta' },
  ];

  return (
    <div>
      <PageHeader title="Configurações" subtitle="Personalize seu Operix" />

      <div className="flex gap-2 mb-6 overflow-x-auto">
        {tabs.map(t => (
          <button
            key={t.key}
            onClick={() => setTab(t.key)}
            className={cn(
              "px-4 py-2 rounded-md text-sm font-medium transition-colors whitespace-nowrap",
              tab === t.key ? "bg-primary text-primary-foreground" : "bg-muted text-muted-foreground hover:bg-muted/80"
            )}
          >
            {t.label}
          </button>
        ))}
      </div>

      {tab === 'empresa' && <TabEmpresa />}
      {tab === 'membros' && <TabMembros />}
      {tab === 'conta' && <TabConta />}
    </div>
  );
}

function TabEmpresa() {
  const { company: currentCompany } = useCompanyStore();
  const { userCompanies } = useApp();
  const [newCompanyOpen, setNewCompanyOpen] = useState(false);
  const otherCompanies = userCompanies.filter((c) => c.company.id !== currentCompany?.id);

  return (
    <div className="space-y-6">
      <div className="bg-card rounded-lg shadow-sm p-6 space-y-4">
        <h3 className="font-semibold text-foreground">Dados da empresa</h3>
        <div className="grid grid-cols-1 sm:grid-cols-2 gap-4">
          <div><Label>Nome da empresa</Label><Input defaultValue={currentCompany?.name ?? ''} className="mt-1" /></div>
          <div>
            <Label>Segmento</Label>
            <Select defaultValue={currentCompany?.segment ?? ''}>
              <SelectTrigger className="mt-1"><SelectValue /></SelectTrigger>
              <SelectContent>
                <SelectItem value="Assistência técnica">Assistência técnica</SelectItem>
                <SelectItem value="Manutenção">Manutenção</SelectItem>
                <SelectItem value="TI / Informática">TI / Informática</SelectItem>
                <SelectItem value="Elétrica">Elétrica</SelectItem>
                <SelectItem value="Outro">Outro</SelectItem>
              </SelectContent>
            </Select>
          </div>
          <div><Label>Telefone</Label><Input defaultValue={currentCompany?.phone ?? ''} className="mt-1" /></div>
        </div>
        <div>
          <Label>Logo da empresa</Label>
          <div className="mt-2 flex items-center gap-4">
            <div className="w-16 h-16 rounded-lg bg-muted flex items-center justify-center text-muted-foreground text-xl font-bold">
              {getInitials(currentCompany?.name ?? 'E')}
            </div>
            <Button variant="outline" size="sm">Alterar logo</Button>
          </div>
        </div>
        <Button onClick={() => toast.success('Empresa salva com sucesso!')}>Salvar</Button>
      </div>

      {/* Other companies section */}
      <div className="bg-card rounded-lg shadow-sm p-6 space-y-4">
        <h3 className="font-semibold text-foreground">Outras empresas</h3>
        {otherCompanies.length === 0 ? (
          <p className="text-sm text-muted-foreground">Você não pertence a outras empresas.</p>
        ) : (
          <div className="space-y-2">
            {otherCompanies.map((c) => (
              <div key={c.company.id} className="flex items-center justify-between bg-muted/50 rounded-md px-4 py-3">
                <div className="flex items-center gap-3">
                  <Building2 size={18} className="text-muted-foreground" />
                  <span className="text-sm font-medium">{c.company.name}</span>
                </div>
                <span className={cn("text-xs px-2 py-0.5 rounded-full font-medium", getRoleColor(c.role as any))}>
                  {getRoleLabel(c.role as any)}
                </span>
              </div>
            ))}
          </div>
        )}
        <Button variant="outline" onClick={() => setNewCompanyOpen(true)}>
          <Plus size={16} className="mr-1" /> Criar nova empresa
        </Button>
      </div>

      <Dialog open={newCompanyOpen} onOpenChange={setNewCompanyOpen}>
        <DialogContent className="sm:max-w-lg">
          <DialogHeader><DialogTitle>Nova empresa</DialogTitle></DialogHeader>
          <div className="space-y-4">
            <div><Label>Nome da empresa</Label><Input placeholder="Ex: Minha Nova Empresa" className="mt-1" /></div>
            <div>
              <Label>Segmento</Label>
              <Select><SelectTrigger className="mt-1"><SelectValue placeholder="Selecione..." /></SelectTrigger>
                <SelectContent>
                  <SelectItem value="assistencia">Assistência técnica</SelectItem>
                  <SelectItem value="manutencao">Manutenção</SelectItem>
                  <SelectItem value="ti">TI / Informática</SelectItem>
                  <SelectItem value="eletrica">Elétrica</SelectItem>
                  <SelectItem value="outro">Outro</SelectItem>
                </SelectContent>
              </Select>
            </div>
            <div><Label>Telefone</Label><Input placeholder="(00) 00000-0000" className="mt-1" /></div>
            <Button className="w-full" onClick={() => { setNewCompanyOpen(false); toast.success('Empresa criada com sucesso!'); }}>Criar empresa</Button>
          </div>
        </DialogContent>
      </Dialog>
    </div>
  );
}

function TabMembros() {
  const companyMembers: any[] = [];
  const [inviteOpen, setInviteOpen] = useState(false);
  const [deleteUserId, setDeleteUserId] = useState<string | null>(null);

  return (
    <div className="space-y-4">
      <div className="flex justify-end">
        <Button onClick={() => setInviteOpen(true)} className="bg-accent text-accent-foreground hover:bg-accent/90">
          <Plus size={16} className="mr-1" /> Convidar membro
        </Button>
      </div>

      <div className="bg-card rounded-lg shadow-sm overflow-x-auto">
        <table className="w-full text-sm">
          <thead>
            <tr className="border-b text-left text-muted-foreground">
              <th className="p-4 font-medium">Membro</th>
              <th className="p-4 font-medium hidden sm:table-cell">E-mail</th>
              <th className="p-4 font-medium">Cargo</th>
              <th className="p-4 font-medium">Status</th>
              <th className="p-4 font-medium">Ações</th>
            </tr>
          </thead>
          <tbody>
            {companyMembers.map((m, i) => (
              <tr key={m.userId} className={cn("border-b last:border-0", i % 2 === 1 && "bg-muted/20")}>
                <td className="p-4">
                  <div className="flex items-center gap-2">
                    <div className="w-8 h-8 rounded-full bg-primary flex items-center justify-center text-primary-foreground text-xs font-semibold">
                      {getInitials(m.user.name)}
                    </div>
                    <span className="font-medium">{m.user.name}</span>
                  </div>
                </td>
                <td className="p-4 text-muted-foreground hidden sm:table-cell">{m.user.email}</td>
                <td className="p-4">
                  <span className={cn("text-xs px-2 py-0.5 rounded-full font-medium", getRoleColor(m.role))}>
                    {getRoleLabel(m.role)}
                  </span>
                </td>
                <td className="p-4">
                  <span className={cn(
                    "text-xs px-2 py-0.5 rounded-full font-medium",
                    m.status === 'ativo' ? 'bg-success/10 text-success' : 'bg-accent/10 text-accent'
                  )}>
                    {m.status === 'ativo' ? 'Ativo' : 'Convidado'}
                  </span>
                </td>
                <td className="p-4">
                  <button
                    className="p-1.5 rounded hover:bg-muted text-destructive"
                    onClick={() => setDeleteUserId(m.userId)}
                  >
                    <Trash2 size={15} />
                  </button>
                </td>
              </tr>
            ))}
          </tbody>
        </table>
      </div>

      {/* Invite modal */}
      <Dialog open={inviteOpen} onOpenChange={setInviteOpen}>
        <DialogContent className="sm:max-w-md">
          <DialogHeader><DialogTitle>Convidar membro</DialogTitle></DialogHeader>
          <div className="space-y-4">
            <div><Label>E-mail</Label><Input placeholder="email@exemplo.com" className="mt-1" /></div>
            <div>
              <Label>Cargo</Label>
              <Select defaultValue="tecnico">
                <SelectTrigger className="mt-1"><SelectValue /></SelectTrigger>
                <SelectContent>
                  <SelectItem value="socio">Sócio</SelectItem>
                  <SelectItem value="gerente">Gerente</SelectItem>
                  <SelectItem value="tecnico">Técnico</SelectItem>
                </SelectContent>
              </Select>
            </div>
            <Button className="w-full bg-accent text-accent-foreground hover:bg-accent/90" onClick={() => { setInviteOpen(false); toast.success('Convite enviado!'); }}>
              <Send size={16} className="mr-1" /> Enviar convite
            </Button>
          </div>
        </DialogContent>
      </Dialog>

      <ConfirmDialog
        open={!!deleteUserId}
        onClose={() => setDeleteUserId(null)}
        onConfirm={() => { setDeleteUserId(null); toast.success('Membro removido!'); }}
        title="Remover membro?"
        description="Tem certeza? O membro perderá acesso a esta empresa."
      />
    </div>
  );
}

function TabConta() {
  const { userName, userEmail } = useAuthStore();
  const [showPassword, setShowPassword] = useState(false);
  const [deleteAccountOpen, setDeleteAccountOpen] = useState(false);

  return (
    <div className="space-y-6">
      <div className="bg-card rounded-lg shadow-sm p-6 space-y-4">
        <h3 className="font-semibold text-foreground">Meus dados</h3>
        <div className="flex items-center gap-4 mb-4">
          <div className="w-16 h-16 rounded-full bg-primary flex items-center justify-center text-primary-foreground text-xl font-bold">
            {getInitials(userName ?? 'U')}
          </div>
        </div>
        <div className="grid grid-cols-1 sm:grid-cols-2 gap-4">
          <div><Label>Nome completo</Label><Input defaultValue={userName ?? ''} className="mt-1" /></div>
          <div><Label>E-mail</Label><Input defaultValue={userEmail ?? ''} disabled className="mt-1" /></div>
        </div>
        <Button onClick={() => toast.success('Dados atualizados!')}>Salvar</Button>
      </div>

      <div className="bg-card rounded-lg shadow-sm p-6 space-y-4">
        <h3 className="font-semibold text-foreground">Alterar senha</h3>
        <div className="space-y-4 max-w-sm">
          <div><Label>Senha atual</Label><Input type="password" placeholder="••••••••" className="mt-1" /></div>
          <div><Label>Nova senha</Label><Input type="password" placeholder="••••••••" className="mt-1" /></div>
          <div><Label>Confirmar nova senha</Label><Input type="password" placeholder="••••••••" className="mt-1" /></div>
        </div>
        <Button onClick={() => toast.success('Senha alterada com sucesso!')}>Alterar senha</Button>
      </div>

      <div className="bg-card rounded-lg shadow-sm p-6 border border-destructive/20">
        <h3 className="font-semibold text-destructive mb-2">Zona de perigo</h3>
        <p className="text-sm text-muted-foreground mb-4">Ao excluir sua conta, todos os seus dados serão removidos permanentemente.</p>
        <Button variant="outline" className="border-destructive text-destructive hover:bg-destructive/10" onClick={() => setDeleteAccountOpen(true)}>
          Excluir minha conta
        </Button>
      </div>

      <ConfirmDialog
        open={deleteAccountOpen}
        onClose={() => setDeleteAccountOpen(false)}
        onConfirm={() => { setDeleteAccountOpen(false); toast.success('Conta excluída.'); }}
        title="Excluir sua conta?"
        description="Esta ação é irreversível. Todos os seus dados serão apagados."
      />
    </div>
  );
}
