import { useState, useRef, useEffect } from 'react';
import QueryError from '@/components/QueryError';
import { getApiErrorMessage } from '@/lib/api-error';
import { useQuery, useMutation, useQueryClient } from '@tanstack/react-query';
import PageHeader from '@/components/PageHeader';
import { Button } from '@/components/ui/button';
import { Input } from '@/components/ui/input';
import { Label } from '@/components/ui/label';
import { Skeleton } from '@/components/ui/skeleton';
import ListSkeleton from '@/components/ListSkeleton';
import { maskPhone, maskZipCode } from '@/lib/masks';
import { Select, SelectContent, SelectItem, SelectTrigger, SelectValue } from '@/components/ui/select';
import { Dialog, DialogContent, DialogDescription, DialogHeader, DialogTitle } from '@/components/ui/dialog';
import InviteLinkField, { InviteLinkHint } from '@/components/InviteLinkField';
import ConfirmDialog from '@/components/ConfirmDialog';
import { useAuthStore } from '@/stores/authStore';
import { useCompanyStore } from '@/stores/companyStore';
import { useApp } from '@/lib/app-context';
import { cn, getInitials } from '@/lib/utils';
import { toast } from 'sonner';
import { Plus, Trash2, Send, Building2, Loader2, Link2, Mail, Upload, X, Wrench, ShoppingCart, Zap } from 'lucide-react';
import api from '@/lib/axios';
import type { BusinessType, Company, CompanyRole, CompanySettings, InviteLinkResponse, Member, UserProfile } from '@/types';
import { getPasswordProblem, PASSWORD_HINT } from '@/lib/password';
import { usePermissions } from '@/hooks/usePermissions';
import { useSingleSubmit } from '@/hooks/useSingleSubmit';
import Avatar from '@/components/Avatar';
import { ROLE_LABELS } from '@/lib/roles';

type InviteRole = Exclude<CompanyRole, 'Owner'>;
const INVITE_ROLES: InviteRole[] = ['Partner', 'Manager', 'Technician'];

/** Pending invites have no account yet, so the invited e-mail stands in for the name. */
function memberDisplayName(member: Member) {
  return member.userName || member.userEmail;
}

const ROLE_COLORS: Record<CompanyRole, string> = {
  Owner: 'bg-primary/10 text-primary',
  Partner: 'bg-primary/10 text-primary',
  Manager: 'bg-accent/10 text-accent',
  Technician: 'bg-success/10 text-success',
};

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

      <div role="tablist" aria-label="Seções das configurações" className="-mx-1 mb-6 flex gap-2 overflow-x-auto px-1 pb-1 [scrollbar-width:none] [&::-webkit-scrollbar]:hidden">
        {tabs.map(t => (
          <button
            key={t.key}
            type="button"
            role="tab"
            aria-selected={tab === t.key}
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

type CompanyForm = ReturnType<typeof companyToForm>;

function companyToForm(company: Company | null) {
  return {
    name: company?.name ?? '',
    tradeName: company?.tradeName ?? '',
    document: company?.document ?? '',
    segment: company?.segment ?? '',
    phone: company?.phone ?? '',
    email: company?.email ?? '',
    logoUrl: company?.logoUrl ?? '',
    businessType: company?.businessType ?? ('ServiceOnly' as BusinessType),
    zipCode: company?.address?.zipCode ?? '',
    street: company?.address?.street ?? '',
    number: company?.address?.number ?? '',
    complement: company?.address?.complement ?? '',
    neighborhood: company?.address?.neighborhood ?? '',
    city: company?.address?.city ?? '',
    state: company?.address?.state ?? '',
  };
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
  const { userCompanies, refreshCompanies } = useApp();
  const { canManageCompany } = usePermissions();
  const fileRef = useRef<HTMLInputElement>(null);
  const [newCompanyOpen, setNewCompanyOpen] = useState(false);

  const [form, setForm] = useState(() => companyToForm(currentCompany));

  // Show the saved data again whenever the selected company (or its saved version) changes.
  useEffect(() => { setForm(companyToForm(currentCompany)); }, [currentCompany]);

  const f = (k: keyof CompanyForm) => (e: React.ChangeEvent<HTMLInputElement>) =>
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
    onSuccess: async () => {
      // Refreshing the list also refreshes the selected company (name in the top bar, menu by business type).
      await refreshCompanies();
      toast.success('Empresa atualizada!');
    },
    onError: (e) => toast.error(getApiErrorMessage(e, 'Erro ao atualizar empresa.')),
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
    onSuccess: async () => {
      setNewCompanyOpen(false);
      setNewForm({ name: '', segment: '', phone: '' });
      await refreshCompanies();
      toast.success('Empresa criada! Troque de empresa pelo seletor no topo.');
    },
    onError: (e) => toast.error(getApiErrorMessage(e, 'Erro ao criar empresa.')),
  });
  const createOnce = useSingleSubmit(createMutation.isPending);

  const otherCompanies = userCompanies.filter((c) => c.company.id !== currentCompany?.id);

  return (
    <div className="space-y-6">
      <div className="bg-card rounded-lg shadow-sm p-6 space-y-5">
        <h3 className="font-semibold text-foreground">Dados da empresa</h3>

        {/* Logo */}
        <div>
          <p className="text-sm font-medium leading-none">Logo da empresa</p>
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

        {/* Identification */}
        <div className="grid grid-cols-1 sm:grid-cols-2 gap-4">
          <div>
            <Label htmlFor="company-name">Nome da empresa *</Label>
            <Input id="company-name" autoComplete="organization" value={form.name} onChange={f('name')} className="mt-1" disabled={!canManageCompany} />
          </div>
          <div>
            <Label htmlFor="company-tradeName">Nome fantasia</Label>
            <Input id="company-tradeName" autoComplete="off" value={form.tradeName} onChange={f('tradeName')} className="mt-1" disabled={!canManageCompany} placeholder="Se diferente do nome" />
          </div>
          <div>
            <Label htmlFor="company-document">CNPJ / CPF</Label>
            <Input id="company-document" inputMode="numeric" autoComplete="off" value={form.document} onChange={f('document')} className="mt-1" disabled={!canManageCompany} placeholder="00.000.000/0001-00" />
          </div>
          <div>
            <Label htmlFor="company-segment">Segmento *</Label>
            <Select value={form.segment} onValueChange={v => setForm(p => ({ ...p, segment: v }))} disabled={!canManageCompany}>
              <SelectTrigger id="company-segment" className="mt-1"><SelectValue /></SelectTrigger>
              <SelectContent>
                {SEGMENTS.map(s => <SelectItem key={s} value={s}>{s}</SelectItem>)}
              </SelectContent>
            </Select>
          </div>
          <div>
            <Label htmlFor="company-phone">Telefone *</Label>
            <Input id="company-phone" type="tel" inputMode="tel" autoComplete="tel" value={form.phone} onChange={(e) => setForm(prev => ({ ...prev, phone: maskPhone(e.target.value) }))} className="mt-1" disabled={!canManageCompany} placeholder="(00) 00000-0000" />
          </div>
          <div>
            <Label htmlFor="company-email">E-mail</Label>
            <Input id="company-email" type="email" inputMode="email" autoComplete="email" autoCapitalize="none" spellCheck={false} value={form.email} onChange={f('email')} className="mt-1" disabled={!canManageCompany} placeholder="contato@empresa.com" />
          </div>
        </div>

        {/* Business type */}
        <div>
          <p id="business-type-label" className="mb-2 text-sm font-medium leading-none">Como seu negócio funciona?</p>
          <div role="group" aria-labelledby="business-type-label" className="grid grid-cols-1 sm:grid-cols-3 gap-2">
            {([
              { value: 'ServiceOnly', icon: Wrench, label: 'Prestação de serviços', sub: 'OS e orçamentos' },
              { value: 'ProductOnly', icon: ShoppingCart, label: 'Vendas de produtos', sub: 'Estoque e PDV' },
              { value: 'Both', icon: Zap, label: 'Ambos', sub: 'Serviços e produtos' },
            ] as const).map(({ value, icon: Icon, label, sub }) => (
              <button
                key={value}
                type="button"
                aria-pressed={form.businessType === value}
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
                <Icon size={18} aria-hidden className={form.businessType === value ? 'text-primary' : 'text-muted-foreground'} />
                <div>
                  <div className="text-sm font-medium text-foreground">{label}</div>
                  <div className="text-xs text-muted-foreground">{sub}</div>
                </div>
              </button>
            ))}
          </div>
        </div>

        {/* Address */}
        <div>
          <p className="text-sm font-medium text-foreground mb-3">Endereço</p>
          <div className="grid grid-cols-1 sm:grid-cols-2 gap-4">
            <div>
              <Label htmlFor="company-zipCode">CEP</Label>
              <Input id="company-zipCode" inputMode="numeric" autoComplete="postal-code" value={form.zipCode} onChange={(e) => setForm(prev => ({ ...prev, zipCode: maskZipCode(e.target.value) }))} className="mt-1" disabled={!canManageCompany} placeholder="00000-000" />
            </div>
            <div className="sm:col-span-2">
              <Label htmlFor="company-street">Logradouro</Label>
              <Input id="company-street" autoComplete="address-line1" value={form.street} onChange={f('street')} className="mt-1" disabled={!canManageCompany} placeholder="Rua, Avenida..." />
            </div>
            <div>
              <Label htmlFor="company-number">Número</Label>
              <Input id="company-number" autoComplete="off" value={form.number} onChange={f('number')} className="mt-1" disabled={!canManageCompany} />
            </div>
            <div>
              <Label htmlFor="company-complement">Complemento</Label>
              <Input id="company-complement" autoComplete="address-line2" value={form.complement} onChange={f('complement')} className="mt-1" disabled={!canManageCompany} placeholder="Sala, Apto..." />
            </div>
            <div>
              <Label htmlFor="company-neighborhood">Bairro</Label>
              <Input id="company-neighborhood" autoComplete="off" value={form.neighborhood} onChange={f('neighborhood')} className="mt-1" disabled={!canManageCompany} />
            </div>
            <div>
              <Label htmlFor="company-city">Cidade</Label>
              <Input id="company-city" autoComplete="address-level2" value={form.city} onChange={f('city')} className="mt-1" disabled={!canManageCompany} />
            </div>
            <div>
              <Label htmlFor="company-state">Estado (UF)</Label>
              <Input id="company-state" autoComplete="address-level1" value={form.state} onChange={f('state')} className="mt-1" disabled={!canManageCompany} placeholder="SP" maxLength={2} />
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
                <span className={cn("text-xs px-2 py-0.5 rounded-full font-medium", ROLE_COLORS[c.role])}>
                  {ROLE_LABELS[c.role]}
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
              <Label htmlFor="new-company-name">Nome da empresa</Label>
              <Input id="new-company-name" autoComplete="organization" placeholder="Ex: Minha Nova Empresa" className="mt-1" value={newForm.name}
                onChange={e => setNewForm(f => ({ ...f, name: e.target.value }))} />
            </div>
            <div>
              <Label htmlFor="new-company-segment">Segmento</Label>
              <Select value={newForm.segment} onValueChange={v => setNewForm(f => ({ ...f, segment: v }))}>
                <SelectTrigger id="new-company-segment" className="mt-1"><SelectValue placeholder="Selecione..." /></SelectTrigger>
                <SelectContent>
                  {SEGMENTS.map(s => <SelectItem key={s} value={s}>{s}</SelectItem>)}
                </SelectContent>
              </Select>
            </div>
            <div>
              <Label htmlFor="new-company-phone">Telefone</Label>
              <Input id="new-company-phone" type="tel" inputMode="tel" autoComplete="tel" placeholder="(00) 00000-0000" className="mt-1" value={newForm.phone}
                onChange={e => setNewForm(f => ({ ...f, phone: maskPhone(e.target.value) }))} />
            </div>
            <Button className="w-full" onClick={() => createOnce(() => createMutation.mutateAsync())}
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

  const { data: settings, isLoading, isError, error, refetch } = useQuery({
    queryKey: ['settings', companyId],
    queryFn: async () => {
      const res = await api.get<{ data: CompanySettings }>(`/api/companies/${companyId}/settings`);
      return res.data.data;
    },
    enabled: !!companyId,
  });

  const [validityDays, setValidityDays] = useState<number>(30);
  const [autoCreateOrder, setAutoCreateOrder] = useState<boolean>(false);
  const [defaultNotes, setDefaultNotes] = useState<string>('');

  useEffect(() => {
    if (!settings) return;
    setValidityDays(settings.quoteDefaultValidityDays);
    setAutoCreateOrder(settings.quoteAutoCreateOrder);
    setDefaultNotes(settings.quoteDefaultClientNotes ?? '');
  }, [settings]);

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
      toast.success('Configurações de orçamentos salvas!');
    },
    onError: (e) => toast.error(getApiErrorMessage(e, 'Erro ao salvar configurações.')),
  });

  if (isLoading) {
    return (
      <div role="status" aria-label="Carregando" className="space-y-4 rounded-lg bg-card p-6 shadow-sm">
        <Skeleton className="h-5 w-48" />
        <Skeleton className="h-10 w-full max-w-xs" />
        <Skeleton className="h-10 w-full" />
      </div>
    );
  }

  if (isError) return <QueryError error={error} onRetry={() => refetch()} what="as configurações de orçamento" />;

  return (
    <div className="space-y-6">
      <div className="bg-card rounded-lg shadow-sm p-6 space-y-6">
        <h3 className="font-semibold text-foreground">Padrões de orçamento</h3>

        <div className="max-w-xs">
          <Label htmlFor="quote-validity-days">Validade padrão (dias)</Label>
          <Input
            id="quote-validity-days"
            inputMode="numeric"
            aria-describedby="quote-validity-days-hint"
            type="number"
            min={1}
            max={365}
            value={validityDays}
            onChange={e => setValidityDays(Number(e.target.value))}
            className="mt-1"
          />
          <p id="quote-validity-days-hint" className="text-xs text-muted-foreground mt-1">Prazo de validade aplicado automaticamente em novos orçamentos.</p>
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
          <Label htmlFor="quote-default-notes">Observações padrão ao cliente</Label>
          <textarea
            id="quote-default-notes"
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
  const [inviteRole, setInviteRole] = useState<InviteRole>('Technician');
  const [removeMemberId, setRemoveMemberId] = useState<string | null>(null);
  // Link shown after creating an invite or generating a new one (e-mail sending is not configured).
  const [inviteLink, setInviteLink] = useState<{ email: string; link: string; isNew: boolean } | null>(null);

  const { data: members = [], isLoading, isError, error, refetch } = useQuery({
    queryKey: ['members', companyId],
    queryFn: async () => {
      const res = await api.get<{ data: Member[] }>(`/api/companies/${companyId}/members`);
      return res.data.data;
    },
    enabled: !!companyId,
  });

  const inviteMutation = useMutation({
    mutationFn: async () => {
      const email = inviteEmail.trim().toLowerCase();
      const res = await api.post<{ data: InviteLinkResponse }>(`/api/companies/${companyId}/members/invite`, {
        email,
        role: inviteRole,
      });
      return { email, link: res.data.data.inviteLink };
    },
    onSuccess: ({ email, link }) => {
      setInviteOpen(false);
      setInviteEmail('');
      setInviteRole('Technician');
      setInviteLink({ email, link, isNew: false });
      qc.invalidateQueries({ queryKey: ['members', companyId] });
    },
    onError: (e) => toast.error(getApiErrorMessage(e, 'Erro ao criar convite.')),
  });
  const inviteOnce = useSingleSubmit(inviteMutation.isPending);

  const removeMutation = useMutation({
    mutationFn: async (memberId: string) => {
      await api.delete(`/api/companies/${companyId}/members/${memberId}`);
    },
    onSuccess: () => {
      setRemoveMemberId(null);
      qc.invalidateQueries({ queryKey: ['members', companyId] });
      toast.success('Membro removido.');
    },
    onError: (e) => toast.error(getApiErrorMessage(e, 'Erro ao remover membro.')),
  });

  const newLinkMutation = useMutation({
    mutationFn: async (member: Member) => {
      const res = await api.post<{ data: InviteLinkResponse }>(`/api/companies/${companyId}/members/${member.id}/invite-link`);
      return { email: member.userEmail, link: res.data.data.inviteLink };
    },
    onSuccess: ({ email, link }) => setInviteLink({ email, link, isNew: true }),
    onError: (e) => toast.error(getApiErrorMessage(e, 'Erro ao gerar um novo link.')),
  });

  const memberToRemove = members.find(m => m.id === removeMemberId);

  return (
    <div className="space-y-4">
      <div className="flex justify-end">
        <Button onClick={() => setInviteOpen(true)} className="bg-accent text-accent-foreground hover:bg-accent/90">
          <Plus size={16} className="mr-1" aria-hidden /> Convidar membro
        </Button>
      </div>

      <div className="bg-card rounded-lg shadow-sm overflow-x-auto">
        {isLoading ? (
          <ListSkeleton rows={3} />
        ) : isError ? (
          <QueryError error={error} onRetry={() => refetch()} what="os membros" />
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
                      {m.userName ? (
                        <Avatar name={m.userName} seed={m.userId ?? m.userName} className="w-8 h-8 text-xs" />
                      ) : (
                        <span aria-hidden className="w-8 h-8 rounded-full flex items-center justify-center shrink-0 bg-muted text-muted-foreground">
                          <Mail size={14} />
                        </span>
                      )}
                      <div className="min-w-0">
                        <p className="font-medium truncate">{memberDisplayName(m)}</p>
                        {!m.userName && <p className="text-xs text-muted-foreground">Ainda não aceitou o convite</p>}
                      </div>
                    </div>
                  </td>
                  <td className="p-4 text-muted-foreground hidden sm:table-cell">{m.userEmail}</td>
                  <td className="p-4">
                    <span className={cn("text-xs px-2 py-0.5 rounded-full font-medium", ROLE_COLORS[m.role])}>
                      {ROLE_LABELS[m.role]}
                    </span>
                  </td>
                  <td className="p-4">
                    <span className={cn(
                      "text-xs px-2 py-0.5 rounded-full font-medium",
                      m.status === 'Active'
                        ? 'bg-success/10 text-success'
                        : 'bg-accent/10 text-accent'
                    )}>
                      {m.status === 'Active' ? 'Ativo' : 'Pendente'}
                    </span>
                  </td>
                  <td className="p-4">
                    <div className="flex gap-1">
                      {m.status === 'Invited' && (
                        <button
                          className="p-1.5 rounded hover:bg-muted text-accent disabled:opacity-40"
                          onClick={() => newLinkMutation.mutate(m)}
                          disabled={newLinkMutation.isPending}
                          title="Copiar novo link"
                          aria-label={`Copiar novo link de convite para ${m.userEmail}`}
                        >
                          <Link2 size={15} />
                        </button>
                      )}
                      <button
                        className="p-1.5 rounded hover:bg-muted text-destructive disabled:opacity-40"
                        onClick={() => setRemoveMemberId(m.id)}
                        disabled={m.userId === userId}
                        title={m.userId === userId ? 'Não é possível remover a si mesmo' : m.status === 'Invited' ? 'Cancelar convite' : 'Remover membro'}
                        aria-label={m.status === 'Invited' ? `Cancelar convite de ${m.userEmail}` : `Remover ${memberDisplayName(m)}`}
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
          <DialogHeader>
            <DialogTitle>Convidar membro</DialogTitle>
            <DialogDescription>Você recebe um link de convite para mandar à pessoa.</DialogDescription>
          </DialogHeader>
          <div className="space-y-4">
            <div>
              <Label htmlFor="invite-email">E-mail</Label>
              <Input
                id="invite-email"
                placeholder="email@exemplo.com"
                className="mt-1"
                type="email"
                autoComplete="off"
                value={inviteEmail}
                onChange={e => setInviteEmail(e.target.value)}
              />
            </div>
            <div>
              <Label htmlFor="invite-role">Cargo</Label>
              {/* No "Proprietário": ownership changes by editing an existing member's role, never by invite. */}
              <Select value={inviteRole} onValueChange={v => setInviteRole(v as InviteRole)}>
                <SelectTrigger id="invite-role" className="mt-1"><SelectValue /></SelectTrigger>
                <SelectContent>
                  {INVITE_ROLES.map((role) => (
                    <SelectItem key={role} value={role}>{ROLE_LABELS[role]}</SelectItem>
                  ))}
                </SelectContent>
              </Select>
            </div>
            <Button
              className="w-full bg-accent text-accent-foreground hover:bg-accent/90"
              onClick={() => inviteOnce(() => inviteMutation.mutateAsync())}
              disabled={inviteMutation.isPending || !inviteEmail}
            >
              {inviteMutation.isPending
                ? <Loader2 size={14} className="mr-1 animate-spin" />
                : <Send size={16} className="mr-1" />}
              Convidar
            </Button>
          </div>
        </DialogContent>
      </Dialog>

      <Dialog open={!!inviteLink} onOpenChange={(open) => { if (!open) setInviteLink(null); }}>
        <DialogContent className="sm:max-w-md">
          <DialogHeader>
            <DialogTitle>{inviteLink?.isNew ? 'Novo link de convite' : 'Convite criado'}</DialogTitle>
            <DialogDescription>
              {inviteLink?.isNew
                ? `Link para ${inviteLink.email}. O link anterior deixou de valer.`
                : `Agora mande o link para ${inviteLink?.email ?? ''}.`}
            </DialogDescription>
          </DialogHeader>
          {inviteLink && (
            <div className="space-y-3">
              <InviteLinkField link={inviteLink.link} label={`Link do convite para ${inviteLink.email}`} />
              <InviteLinkHint />
              <Button className="w-full" onClick={() => setInviteLink(null)}>Concluir</Button>
            </div>
          )}
        </DialogContent>
      </Dialog>

      <ConfirmDialog
        open={!!removeMemberId}
        onClose={() => setRemoveMemberId(null)}
        onConfirm={() => removeMemberId && removeMutation.mutate(removeMemberId)}
        title={memberToRemove?.status === 'Invited' ? 'Cancelar convite?' : 'Remover membro?'}
        confirmLabel={memberToRemove?.status === 'Invited' ? 'Cancelar convite' : 'Remover'}
        description={memberToRemove?.status === 'Invited'
          ? `O link enviado para ${memberToRemove.userEmail} deixa de valer.`
          : `${memberToRemove ? memberDisplayName(memberToRemove) : 'Este membro'} perde o acesso a esta empresa.`}
      />
    </div>
  );
}

function TabConta() {
  const { userName, userEmail, setUserName } = useAuthStore();
  const qc = useQueryClient();
  const [name, setName] = useState(userName ?? '');
  const [phone, setPhone] = useState('');
  const [currentPassword, setCurrentPassword] = useState('');
  const [newPassword, setNewPassword] = useState('');
  const [confirmPassword, setConfirmPassword] = useState('');

  const { data: profile, isLoading, isError, error, refetch } = useQuery({
    queryKey: ['me'],
    queryFn: async () => {
      const res = await api.get<{ data: UserProfile }>('/api/users/me');
      return res.data.data;
    },
  });

  // Fill the form with the saved profile; without this, saving would erase the phone.
  useEffect(() => {
    if (!profile) return;
    setName(profile.name);
    setPhone(profile.phone ?? '');
  }, [profile]);

  const profileMutation = useMutation({
    mutationFn: async () => {
      await api.put('/api/users/me', { name: name.trim(), phone: phone.trim() || null });
    },
    onSuccess: () => {
      setUserName(name.trim());
      qc.invalidateQueries({ queryKey: ['me'] });
      toast.success('Dados atualizados!');
    },
    onError: (e) => toast.error(getApiErrorMessage(e, 'Erro ao atualizar dados.')),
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
    onError: (e) => toast.error(getApiErrorMessage(e, 'Erro ao alterar senha. Verifique sua senha atual.')),
  });

  const handlePasswordSubmit = () => {
    if (newPassword !== confirmPassword) {
      toast.error('As novas senhas não coincidem.');
      return;
    }
    const problem = getPasswordProblem(newPassword);
    if (problem) {
      toast.error(problem);
      return;
    }
    passwordMutation.mutate();
  };

  return (
    <div className="space-y-6">
      <div className="bg-card rounded-lg shadow-sm p-6 space-y-4">
        <h3 className="font-semibold text-foreground">Meus dados</h3>
        {isError && <QueryError error={error} onRetry={() => refetch()} what="seus dados" />}
        <div className="flex items-center gap-4 mb-4">
          <div className="w-16 h-16 rounded-full bg-primary flex items-center justify-center text-primary-foreground text-xl font-bold">
            {getInitials(name || userName || 'U')}
          </div>
        </div>
        <div className="grid grid-cols-1 sm:grid-cols-2 gap-4">
          <div>
            <Label htmlFor="account-name">Nome completo</Label>
            <Input id="account-name" autoComplete="name" value={name} onChange={e => setName(e.target.value)} className="mt-1" disabled={isLoading} />
          </div>
          <div>
            <Label htmlFor="account-email">E-mail</Label>
            <Input id="account-email" value={profile?.email ?? userEmail ?? ''} disabled className="mt-1" />
          </div>
          <div>
            <Label htmlFor="account-phone">Telefone</Label>
            <Input id="account-phone" type="tel" autoComplete="tel" value={phone} onChange={e => setPhone(e.target.value)} placeholder="(00) 00000-0000" className="mt-1" disabled={isLoading} />
          </div>
        </div>
        <Button onClick={() => profileMutation.mutate()} disabled={profileMutation.isPending || isLoading || isError || !name.trim()}>
          {profileMutation.isPending && <Loader2 size={14} className="mr-1 animate-spin" />}
          Salvar
        </Button>
      </div>

      <div className="bg-card rounded-lg shadow-sm p-6 space-y-4">
        <h3 className="font-semibold text-foreground">Alterar senha</h3>
        <div className="space-y-4 max-w-sm">
          <div>
            <Label htmlFor="current-password">Senha atual</Label>
            <Input
              id="current-password"
              autoComplete="current-password"
              type="password"
              placeholder="••••••••"
              className="mt-1"
              value={currentPassword}
              onChange={e => setCurrentPassword(e.target.value)}
            />
          </div>
          <div>
            <Label htmlFor="new-password">Nova senha</Label>
            <Input
              id="new-password"
              autoComplete="new-password"
              type="password"
              placeholder="••••••••"
              className="mt-1"
              aria-describedby="new-password-hint"
              value={newPassword}
              onChange={e => setNewPassword(e.target.value)}
            />
            <p id="new-password-hint" className="text-xs text-muted-foreground mt-1">{PASSWORD_HINT}.</p>
          </div>
          <div>
            <Label htmlFor="confirm-password">Confirmar nova senha</Label>
            <Input
              id="confirm-password"
              autoComplete="new-password"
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
    </div>
  );
}
