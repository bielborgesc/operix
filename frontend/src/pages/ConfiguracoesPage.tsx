import { useState, useRef, useEffect } from 'react';
import { useQuery, useMutation, useQueryClient } from '@tanstack/react-query';
import PageHeader from '@/components/PageHeader';
import { Button } from '@/components/ui/button';
import { Input } from '@/components/ui/input';
import { Label } from '@/components/ui/label';
import { Select, SelectContent, SelectItem, SelectTrigger, SelectValue } from '@/components/ui/select';
import { Dialog, DialogContent, DialogHeader, DialogTitle } from '@/components/ui/dialog';
import ConfirmDialog from '@/components/ConfirmDialog';
import { getInitials } from '@/lib/app-context';
import { useAuthStore } from '@/stores/authStore';
import { useCompanyStore } from '@/stores/companyStore';
import { useApp } from '@/lib/app-context';
import { cn } from '@/lib/utils';
import { toast } from 'sonner';
import { Plus, Trash2, Send, Building2, Loader2, RotateCcw, Upload, X, Wrench, ShoppingCart, Zap } from 'lucide-react';
import api from '@/lib/axios';
import type { Member, CompanyRole, MemberStatus, BusinessType } from '@/types';
import { usePermissions } from '@/hooks/use-permissions';

function getRoleLabel(role: CompanyRole | string) {
  const map: Record<string, string> = { Owner: 'Proprietário', Manager: 'Gerente', Technician: 'Técnico' };
  return map[role] ?? role;
}

function getRoleColor(role: CompanyRole | string) {
  const map: Record<string, string> = {
    Owner: 'bg-primary/10 text-primary',
    Manager: 'bg-accent/10 text-accent',
    Technician: 'bg-success/10 text-success',
  };
  return map[role] ?? 'bg-muted text-muted-foreground';
}

export default function ConfiguracoesPage() {
  const [tab, setTab] = useState<'empresa' | 'orcamentos' | 'membros' | 'conta'>('empresa');
  const { canManageMembers, canManageCompany } = usePermissions();

  const tabs = [
    { key: 'empresa' as const, label: 'Minha empresa' },
    ...(canManageCompany ? [{ key: 'orcamentos' as const, label: 'Orçamentos' }] : []),
    ...(canManageMembers ? [{ key: 'membros' as const, label: 'Membros' }] : []),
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
      {tab === 'orcamentos' && canManageCompany && <TabOrcamentos />}
      {tab === 'membros' && canManageMembers && <TabMembros />}
      {tab === 'conta' && <TabConta />}
    </div>
  );
}

const SEGMENTS = [
  'Assistência técnica',
  'Manutenção',
  'TI / Informática',
  'Elétrica',
  'Outro',
];

function TabEmpresa() {
  const { company: currentCompany } = useCompanyStore();
  const { userCompanies } = useApp();
  const { canManageCompany } = usePermissions();
  const fileRef = useRef<HTMLInputElement>(null);
  const [newCompanyOpen, setNewCompanyOpen] = useState(false);

  const emptyForm = () => ({
    name: currentCompany?.name ?? '',
    tradeName: currentCompany?.tradeName ?? '',
    document: currentCompany?.document ?? '',
    segment: currentCompany?.segment ?? '',
    phone: currentCompany?.phone ?? '',
    email: currentCompany?.email ?? '',
    logoUrl: currentCompany?.logoUrl ?? '',
    businessType: (currentCompany?.businessType ?? 'ServiceOnly') as BusinessType,
    zipCode: currentCompany?.address?.zipCode ?? '',
    street: currentCompany?.address?.street ?? '',
    number: currentCompany?.address?.number ?? '',
    complement: currentCompany?.address?.complement ?? '',
    neighborhood: currentCompany?.address?.neighborhood ?? '',
    city: currentCompany?.address?.city ?? '',
    state: currentCompany?.address?.state ?? '',
  });

  const [form, setForm] = useState(emptyForm);

  useEffect(() => { setForm(emptyForm()); }, [currentCompany?.id]);

  const f = (k: keyof typeof form) => (e: React.ChangeEvent<HTMLInputElement>) =>
    setForm(prev => ({ ...prev, [k]: e.target.value }));

  const handleLogoChange = (e: React.ChangeEvent<HTMLInputElement>) => {
    const file = e.target.files?.[0];
    if (!file) return;
    if (!file.type.startsWith('image/')) { toast.error('Selecione um arquivo de imagem.'); return; }
    if (file.size > 512 * 1024) { toast.error('Logo deve ter no máximo 512 KB.'); return; }
    const reader = new FileReader();
    reader.onload = ev => setForm(prev => ({ ...prev, logoUrl: ev.target?.result as string }));
    reader.readAsDataURL(file);
  };

  const updateMutation = useMutation({
    mutationFn: async () => {
      const res = await api.put(`/api/companies/${currentCompany?.id}`, {
        name: form.name,
        tradeName: form.tradeName || null,
        document: form.document || null,
        segment: form.segment,
        phone: form.phone,
        email: form.email || null,
        logoUrl: form.logoUrl || null,
        businessType: form.businessType,
        zipCode: form.zipCode || null,
        street: form.street || null,
        number: form.number || null,
        complement: form.complement || null,
        neighborhood: form.neighborhood || null,
        city: form.city || null,
        state: form.state || null,
      });
      return res.data.data;
    },
    onSuccess: () => toast.success('Empresa atualizada com sucesso!'),
    onError: () => toast.error('Erro ao atualizar empresa.'),
  });

  const [newForm, setNewForm] = useState({ name: '', segment: '', phone: '' });
  const createMutation = useMutation({
    mutationFn: async () => {
      const res = await api.post('/api/companies', {
        name: newForm.name,
        segment: newForm.segment,
        phone: newForm.phone,
      });
      return res.data.data;
    },
    onSuccess: () => {
      setNewCompanyOpen(false);
      setNewForm({ name: '', segment: '', phone: '' });
      toast.success('Empresa criada com sucesso!');
    },
    onError: () => toast.error('Erro ao criar empresa.'),
  });

  const otherCompanies = userCompanies.filter((c) => c.company.id !== currentCompany?.id);

  return (
    <div className="space-y-6">
      <div className="bg-card rounded-lg shadow-sm p-6 space-y-5">
        <h3 className="font-semibold text-foreground">Dados da empresa</h3>

        {/* Logo */}
        <div>
          <Label>Logo da empresa</Label>
          <div className="mt-2 flex items-center gap-4">
            <div className="w-16 h-16 rounded-lg bg-muted flex items-center justify-center overflow-hidden border">
              {form.logoUrl
                ? <img src={form.logoUrl} alt="Logo" className="w-full h-full object-contain" />
                : <span className="text-muted-foreground text-xl font-bold">{getInitials(form.name || 'E')}</span>
              }
            </div>
            {canManageCompany && (
              <div className="flex gap-2">
                <Button variant="outline" size="sm" onClick={() => fileRef.current?.click()}>
                  <Upload size={14} className="mr-1" /> Alterar logo
                </Button>
                {form.logoUrl && (
                  <Button variant="ghost" size="sm" onClick={() => setForm(p => ({ ...p, logoUrl: '' }))}>
                    <X size={14} />
                  </Button>
                )}
              </div>
            )}
            <input ref={fileRef} type="file" accept="image/*" className="hidden" onChange={handleLogoChange} />
          </div>
          <p className="text-xs text-muted-foreground mt-1">PNG, JPG ou SVG · máx. 512 KB</p>
        </div>

        {/* Identificação */}
        <div className="grid grid-cols-1 sm:grid-cols-2 gap-4">
          <div>
            <Label>Nome da empresa *</Label>
            <Input value={form.name} onChange={f('name')} className="mt-1" disabled={!canManageCompany} />
          </div>
          <div>
            <Label>Nome fantasia</Label>
            <Input value={form.tradeName} onChange={f('tradeName')} className="mt-1" disabled={!canManageCompany} placeholder="Se diferente do nome" />
          </div>
          <div>
            <Label>CNPJ / CPF</Label>
            <Input value={form.document} onChange={f('document')} className="mt-1" disabled={!canManageCompany} placeholder="00.000.000/0001-00" />
          </div>
          <div>
            <Label>Segmento *</Label>
            <Select value={form.segment} onValueChange={v => setForm(p => ({ ...p, segment: v }))} disabled={!canManageCompany}>
              <SelectTrigger className="mt-1"><SelectValue /></SelectTrigger>
              <SelectContent>
                {SEGMENTS.map(s => <SelectItem key={s} value={s}>{s}</SelectItem>)}
              </SelectContent>
            </Select>
          </div>
          <div>
            <Label>Telefone *</Label>
            <Input value={form.phone} onChange={f('phone')} className="mt-1" disabled={!canManageCompany} placeholder="(00) 00000-0000" />
          </div>
          <div>
            <Label>E-mail</Label>
            <Input value={form.email} onChange={f('email')} className="mt-1" disabled={!canManageCompany} placeholder="contato@empresa.com" />
          </div>
        </div>

        {/* Tipo de negócio */}
        <div>
          <Label className="mb-2 block">Como seu negócio funciona?</Label>
          <div className="grid grid-cols-1 sm:grid-cols-3 gap-2">
            {([
              { value: 'ServiceOnly', icon: Wrench, label: 'Prestação de serviços', sub: 'OS e orçamentos' },
              { value: 'ProductOnly', icon: ShoppingCart, label: 'Vendas de produtos', sub: 'Estoque e PDV' },
              { value: 'Both', icon: Zap, label: 'Ambos', sub: 'Serviços e produtos' },
            ] as const).map(({ value, icon: Icon, label, sub }) => (
              <button
                key={value}
                type="button"
                disabled={!canManageCompany}
                onClick={() => setForm(p => ({ ...p, businessType: value }))}
                className={cn(
                  "flex items-center gap-3 p-3 rounded-lg border text-left transition-all",
                  form.businessType === value
                    ? 'border-primary bg-primary/5'
                    : 'border-border hover:border-primary/50',
                  !canManageCompany && 'opacity-60 cursor-not-allowed'
                )}
              >
                <Icon size={18} className={form.businessType === value ? 'text-primary' : 'text-muted-foreground'} />
                <div>
                  <div className="text-sm font-medium text-foreground">{label}</div>
                  <div className="text-xs text-muted-foreground">{sub}</div>
                </div>
              </button>
            ))}
          </div>
        </div>

        {/* Endereço */}
        <div>
          <p className="text-sm font-medium text-foreground mb-3">Endereço</p>
          <div className="grid grid-cols-1 sm:grid-cols-2 gap-4">
            <div>
              <Label>CEP</Label>
              <Input value={form.zipCode} onChange={f('zipCode')} className="mt-1" disabled={!canManageCompany} placeholder="00000-000" />
            </div>
            <div className="sm:col-span-2">
              <Label>Logradouro</Label>
              <Input value={form.street} onChange={f('street')} className="mt-1" disabled={!canManageCompany} placeholder="Rua, Avenida..." />
            </div>
            <div>
              <Label>Número</Label>
              <Input value={form.number} onChange={f('number')} className="mt-1" disabled={!canManageCompany} />
            </div>
            <div>
              <Label>Complemento</Label>
              <Input value={form.complement} onChange={f('complement')} className="mt-1" disabled={!canManageCompany} placeholder="Sala, Apto..." />
            </div>
            <div>
              <Label>Bairro</Label>
              <Input value={form.neighborhood} onChange={f('neighborhood')} className="mt-1" disabled={!canManageCompany} />
            </div>
            <div>
              <Label>Cidade</Label>
              <Input value={form.city} onChange={f('city')} className="mt-1" disabled={!canManageCompany} />
            </div>
            <div>
              <Label>Estado (UF)</Label>
              <Input value={form.state} onChange={f('state')} className="mt-1" disabled={!canManageCompany} placeholder="SP" maxLength={2} />
            </div>
          </div>
        </div>

        {canManageCompany && (
          <Button onClick={() => updateMutation.mutate()} disabled={updateMutation.isPending || !form.name || !form.segment || !form.phone}>
            {updateMutation.isPending && <Loader2 size={14} className="mr-1 animate-spin" />}
            Salvar alterações
          </Button>
        )}
      </div>

      {/* Outras empresas */}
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
                <span className={cn("text-xs px-2 py-0.5 rounded-full font-medium", getRoleColor(c.role))}>
                  {getRoleLabel(c.role)}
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
            <div>
              <Label>Nome da empresa</Label>
              <Input placeholder="Ex: Minha Nova Empresa" className="mt-1" value={newForm.name}
                onChange={e => setNewForm(f => ({ ...f, name: e.target.value }))} />
            </div>
            <div>
              <Label>Segmento</Label>
              <Select value={newForm.segment} onValueChange={v => setNewForm(f => ({ ...f, segment: v }))}>
                <SelectTrigger className="mt-1"><SelectValue placeholder="Selecione..." /></SelectTrigger>
                <SelectContent>
                  {SEGMENTS.map(s => <SelectItem key={s} value={s}>{s}</SelectItem>)}
                </SelectContent>
              </Select>
            </div>
            <div>
              <Label>Telefone</Label>
              <Input placeholder="(00) 00000-0000" className="mt-1" value={newForm.phone}
                onChange={e => setNewForm(f => ({ ...f, phone: e.target.value }))} />
            </div>
            <Button className="w-full" onClick={() => createMutation.mutate()}
              disabled={createMutation.isPending || !newForm.name || !newForm.segment}>
              {createMutation.isPending && <Loader2 size={14} className="mr-1 animate-spin" />}
              Criar empresa
            </Button>
          </div>
        </DialogContent>
      </Dialog>
    </div>
  );
}

function TabOrcamentos() {
  const { companyId } = useCompanyStore();
  const qc = useQueryClient();

  const { data: settings, isLoading } = useQuery({
    queryKey: ['settings', companyId],
    queryFn: async () => {
      const res = await api.get(`/api/companies/${companyId}/settings`);
      return res.data.data as { quoteDefaultValidityDays: number; quoteAutoCreateOrder: boolean; quoteDefaultClientNotes: string | null };
    },
    enabled: !!companyId,
  });

  const [validityDays, setValidityDays] = useState<number>(30);
  const [autoCreateOrder, setAutoCreateOrder] = useState<boolean>(false);
  const [defaultNotes, setDefaultNotes] = useState<string>('');

  const initialized = useRef(false);

  if (settings && !initialized.current) {
    initialized.current = true;
    setValidityDays(settings.quoteDefaultValidityDays);
    setAutoCreateOrder(settings.quoteAutoCreateOrder);
    setDefaultNotes(settings.quoteDefaultClientNotes ?? '');
  }

  const saveMutation = useMutation({
    mutationFn: async () => {
      const res = await api.put(`/api/companies/${companyId}/settings`, {
        quoteDefaultValidityDays: validityDays,
        quoteAutoCreateOrder: autoCreateOrder,
        quoteDefaultClientNotes: defaultNotes || null,
      });
      return res.data.data;
    },
    onSuccess: () => {
      qc.invalidateQueries({ queryKey: ['settings', companyId] });
      initialized.current = false;
      toast.success('Configurações de orçamentos salvas!');
    },
    onError: () => toast.error('Erro ao salvar configurações.'),
  });

  if (isLoading) {
    return (
      <div className="flex items-center justify-center h-40 text-muted-foreground">
        <Loader2 size={20} className="animate-spin mr-2" /> Carregando...
      </div>
    );
  }

  return (
    <div className="space-y-6">
      <div className="bg-card rounded-lg shadow-sm p-6 space-y-6">
        <h3 className="font-semibold text-foreground">Padrões de orçamento</h3>

        <div className="max-w-xs">
          <Label>Validade padrão (dias)</Label>
          <Input
            type="number"
            min={1}
            max={365}
            value={validityDays}
            onChange={e => setValidityDays(Number(e.target.value))}
            className="mt-1"
          />
          <p className="text-xs text-muted-foreground mt-1">Prazo de validade aplicado automaticamente em novos orçamentos.</p>
        </div>

        <div>
          <Label className="flex items-center gap-3 cursor-pointer">
            <input
              type="checkbox"
              className="w-4 h-4 accent-primary"
              checked={autoCreateOrder}
              onChange={e => setAutoCreateOrder(e.target.checked)}
            />
            <span>Criar OS automaticamente ao aprovar orçamento</span>
          </Label>
          <p className="text-xs text-muted-foreground mt-1 ml-7">Quando ativado, uma OS é gerada automaticamente ao mudar o status do orçamento para "Aprovado".</p>
        </div>

        <div>
          <Label>Observações padrão ao cliente</Label>
          <textarea
            className="mt-1 w-full rounded-md border border-input bg-background px-3 py-2 text-sm resize-none focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-ring"
            rows={4}
            placeholder="Ex: Este orçamento é válido pelo prazo indicado acima. Após aprovação, entraremos em contato para agendar o serviço."
            value={defaultNotes}
            onChange={e => setDefaultNotes(e.target.value)}
          />
          <p className="text-xs text-muted-foreground mt-1">Texto pré-preenchido no campo "Observações ao cliente" em novos orçamentos.</p>
        </div>

        <Button onClick={() => saveMutation.mutate()} disabled={saveMutation.isPending}>
          {saveMutation.isPending && <Loader2 size={14} className="mr-1 animate-spin" />}
          Salvar configurações
        </Button>
      </div>
    </div>
  );
}

function TabMembros() {
  const { companyId } = useCompanyStore();
  const { userId } = useAuthStore();
  const qc = useQueryClient();

  const [inviteOpen, setInviteOpen] = useState(false);
  const [inviteEmail, setInviteEmail] = useState('');
  const [inviteRole, setInviteRole] = useState<CompanyRole>('Technician');
  const [removeMemberId, setRemoveMemberId] = useState<string | null>(null);

  const { data: members = [], isLoading } = useQuery<Member[]>({
    queryKey: ['members', companyId],
    queryFn: async () => {
      const res = await api.get(`/api/companies/${companyId}/members`);
      return res.data.data;
    },
    enabled: !!companyId,
  });

  const inviteMutation = useMutation({
    mutationFn: async () => {
      await api.post(`/api/companies/${companyId}/members/invite`, {
        email: inviteEmail,
        role: inviteRole,
      });
    },
    onSuccess: () => {
      setInviteOpen(false);
      setInviteEmail('');
      setInviteRole('Technician');
      toast.success('Convite enviado com sucesso!');
    },
    onError: () => toast.error('Erro ao enviar convite.'),
  });

  const removeMutation = useMutation({
    mutationFn: async (memberId: string) => {
      await api.delete(`/api/companies/${companyId}/members/${memberId}`);
    },
    onSuccess: () => {
      setRemoveMemberId(null);
      qc.invalidateQueries({ queryKey: ['members', companyId] });
      toast.success('Membro removido.');
    },
    onError: () => toast.error('Erro ao remover membro.'),
  });

  const resendMutation = useMutation({
    mutationFn: async (member: Member) => {
      await api.post(`/api/companies/${companyId}/members/invite`, {
        email: member.userEmail,
        role: member.role,
      });
    },
    onSuccess: () => toast.success('Convite reenviado com sucesso!'),
    onError: () => toast.error('Erro ao reenviar convite.'),
  });

  const memberToRemove = members.find(m => m.id === removeMemberId);

  return (
    <div className="space-y-4">
      <div className="flex justify-end">
        <Button onClick={() => setInviteOpen(true)} className="bg-accent text-accent-foreground hover:bg-accent/90">
          <Plus size={16} className="mr-1" /> Convidar membro
        </Button>
      </div>

      <div className="bg-card rounded-lg shadow-sm overflow-x-auto">
        {isLoading ? (
          <div className="flex items-center justify-center h-32 text-muted-foreground">
            <Loader2 size={20} className="animate-spin mr-2" /> Carregando...
          </div>
        ) : (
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
              {members.map((m, i) => (
                <tr key={m.id} className={cn("border-b last:border-0", i % 2 === 1 && "bg-muted/20")}>
                  <td className="p-4">
                    <div className="flex items-center gap-2">
                      <div className="w-8 h-8 rounded-full bg-primary flex items-center justify-center text-primary-foreground text-xs font-semibold">
                        {getInitials(m.userName)}
                      </div>
                      <span className="font-medium">{m.userName}</span>
                    </div>
                  </td>
                  <td className="p-4 text-muted-foreground hidden sm:table-cell">{m.userEmail}</td>
                  <td className="p-4">
                    <span className={cn("text-xs px-2 py-0.5 rounded-full font-medium", getRoleColor(m.role))}>
                      {getRoleLabel(m.role)}
                    </span>
                  </td>
                  <td className="p-4">
                    <span className={cn(
                      "text-xs px-2 py-0.5 rounded-full font-medium",
                      m.status === 'Active'
                        ? 'bg-success/10 text-success'
                        : 'bg-accent/10 text-accent'
                    )}>
                      {m.status === 'Active' ? 'Ativo' : 'Convidado'}
                    </span>
                  </td>
                  <td className="p-4">
                    <div className="flex gap-1">
                      {m.status === 'Invited' && (
                        <button
                          className="p-1.5 rounded hover:bg-muted text-accent disabled:opacity-40"
                          onClick={() => resendMutation.mutate(m)}
                          disabled={resendMutation.isPending}
                          title="Reenviar convite"
                        >
                          <RotateCcw size={15} />
                        </button>
                      )}
                      <button
                        className="p-1.5 rounded hover:bg-muted text-destructive disabled:opacity-40"
                        onClick={() => setRemoveMemberId(m.id)}
                        disabled={m.userId === userId}
                        title={m.userId === userId ? 'Não é possível remover a si mesmo' : 'Remover membro'}
                      >
                        <Trash2 size={15} />
                      </button>
                    </div>
                  </td>
                </tr>
              ))}
              {members.length === 0 && (
                <tr>
                  <td colSpan={5} className="p-8 text-center text-muted-foreground">
                    Nenhum membro encontrado.
                  </td>
                </tr>
              )}
            </tbody>
          </table>
        )}
      </div>

      <Dialog open={inviteOpen} onOpenChange={setInviteOpen}>
        <DialogContent className="sm:max-w-md">
          <DialogHeader><DialogTitle>Convidar membro</DialogTitle></DialogHeader>
          <div className="space-y-4">
            <div>
              <Label>E-mail</Label>
              <Input
                placeholder="email@exemplo.com"
                className="mt-1"
                type="email"
                value={inviteEmail}
                onChange={e => setInviteEmail(e.target.value)}
              />
            </div>
            <div>
              <Label>Cargo</Label>
              <Select value={inviteRole} onValueChange={v => setInviteRole(v as CompanyRole)}>
                <SelectTrigger className="mt-1"><SelectValue /></SelectTrigger>
                <SelectContent>
                  <SelectItem value="Manager">Gerente</SelectItem>
                  <SelectItem value="Technician">Técnico</SelectItem>
                </SelectContent>
              </Select>
            </div>
            <Button
              className="w-full bg-accent text-accent-foreground hover:bg-accent/90"
              onClick={() => inviteMutation.mutate()}
              disabled={inviteMutation.isPending || !inviteEmail}
            >
              {inviteMutation.isPending
                ? <Loader2 size={14} className="mr-1 animate-spin" />
                : <Send size={16} className="mr-1" />}
              Enviar convite
            </Button>
          </div>
        </DialogContent>
      </Dialog>

      <ConfirmDialog
        open={!!removeMemberId}
        onClose={() => setRemoveMemberId(null)}
        onConfirm={() => removeMemberId && removeMutation.mutate(removeMemberId)}
        title="Remover membro?"
        description={`Tem certeza que deseja remover ${memberToRemove?.userName ?? 'este membro'}? O membro perderá acesso a esta empresa.`}
      />
    </div>
  );
}

function TabConta() {
  const { userName, userEmail } = useAuthStore();
  const [name, setName] = useState(userName ?? '');
  const [phone, setPhone] = useState('');
  const [currentPassword, setCurrentPassword] = useState('');
  const [newPassword, setNewPassword] = useState('');
  const [confirmPassword, setConfirmPassword] = useState('');
  const [deleteAccountOpen, setDeleteAccountOpen] = useState(false);

  const profileMutation = useMutation({
    mutationFn: async () => {
      const res = await api.put('/api/users/me', { name, phone: phone || null });
      return res.data.data;
    },
    onSuccess: () => toast.success('Dados atualizados com sucesso!'),
    onError: () => toast.error('Erro ao atualizar dados.'),
  });

  const passwordMutation = useMutation({
    mutationFn: async () => {
      await api.put('/api/users/me/password', { currentPassword, newPassword });
    },
    onSuccess: () => {
      setCurrentPassword('');
      setNewPassword('');
      setConfirmPassword('');
      toast.success('Senha alterada com sucesso!');
    },
    onError: () => toast.error('Erro ao alterar senha. Verifique sua senha atual.'),
  });

  const handlePasswordSubmit = () => {
    if (newPassword !== confirmPassword) {
      toast.error('As novas senhas não coincidem.');
      return;
    }
    if (newPassword.length < 6) {
      toast.error('A nova senha deve ter pelo menos 6 caracteres.');
      return;
    }
    passwordMutation.mutate();
  };

  return (
    <div className="space-y-6">
      <div className="bg-card rounded-lg shadow-sm p-6 space-y-4">
        <h3 className="font-semibold text-foreground">Meus dados</h3>
        <div className="flex items-center gap-4 mb-4">
          <div className="w-16 h-16 rounded-full bg-primary flex items-center justify-center text-primary-foreground text-xl font-bold">
            {getInitials(name || userName || 'U')}
          </div>
        </div>
        <div className="grid grid-cols-1 sm:grid-cols-2 gap-4">
          <div>
            <Label>Nome completo</Label>
            <Input value={name} onChange={e => setName(e.target.value)} className="mt-1" />
          </div>
          <div>
            <Label>E-mail</Label>
            <Input value={userEmail ?? ''} disabled className="mt-1" />
          </div>
          <div>
            <Label>Telefone</Label>
            <Input value={phone} onChange={e => setPhone(e.target.value)} placeholder="(00) 00000-0000" className="mt-1" />
          </div>
        </div>
        <Button onClick={() => profileMutation.mutate()} disabled={profileMutation.isPending}>
          {profileMutation.isPending && <Loader2 size={14} className="mr-1 animate-spin" />}
          Salvar
        </Button>
      </div>

      <div className="bg-card rounded-lg shadow-sm p-6 space-y-4">
        <h3 className="font-semibold text-foreground">Alterar senha</h3>
        <div className="space-y-4 max-w-sm">
          <div>
            <Label>Senha atual</Label>
            <Input
              type="password"
              placeholder="••••••••"
              className="mt-1"
              value={currentPassword}
              onChange={e => setCurrentPassword(e.target.value)}
            />
          </div>
          <div>
            <Label>Nova senha</Label>
            <Input
              type="password"
              placeholder="••••••••"
              className="mt-1"
              value={newPassword}
              onChange={e => setNewPassword(e.target.value)}
            />
          </div>
          <div>
            <Label>Confirmar nova senha</Label>
            <Input
              type="password"
              placeholder="••••••••"
              className="mt-1"
              value={confirmPassword}
              onChange={e => setConfirmPassword(e.target.value)}
            />
          </div>
        </div>
        <Button
          onClick={handlePasswordSubmit}
          disabled={passwordMutation.isPending || !currentPassword || !newPassword}
        >
          {passwordMutation.isPending && <Loader2 size={14} className="mr-1 animate-spin" />}
          Alterar senha
        </Button>
      </div>

      <div className="bg-card rounded-lg shadow-sm p-6 border border-destructive/20">
        <h3 className="font-semibold text-destructive mb-2">Zona de perigo</h3>
        <p className="text-sm text-muted-foreground mb-4">
          Ao excluir sua conta, todos os seus dados serão removidos permanentemente.
        </p>
        <Button
          variant="outline"
          className="border-destructive text-destructive hover:bg-destructive/10"
          onClick={() => setDeleteAccountOpen(true)}
        >
          Excluir minha conta
        </Button>
      </div>

      <ConfirmDialog
        open={deleteAccountOpen}
        onClose={() => setDeleteAccountOpen(false)}
        onConfirm={() => { setDeleteAccountOpen(false); toast.info('Funcionalidade em breve.'); }}
        title="Excluir sua conta?"
        description="Esta ação é irreversível. Todos os seus dados serão apagados."
      />
    </div>
  );
}
