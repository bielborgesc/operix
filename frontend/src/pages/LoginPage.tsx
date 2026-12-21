import { useState, type FormEvent } from 'react';
import { Navigate, useLocation, useNavigate, useSearchParams } from 'react-router-dom';
import { motion, AnimatePresence } from 'framer-motion';
import { Input } from '@/components/ui/input';
import { Button } from '@/components/ui/button';
import { Label } from '@/components/ui/label';
import { Select, SelectContent, SelectItem, SelectTrigger, SelectValue } from '@/components/ui/select';
import { CheckCircle, ArrowRight, ArrowLeft, Plus, X, Send, Wrench, ShoppingCart, Zap } from 'lucide-react';
import { toast } from 'sonner';
import api from '@/lib/axios';
import { getApiErrorMessage, getApiFieldErrors } from '@/lib/api-error';
import { useSingleSubmit } from '@/hooks/useSingleSubmit';
import { fieldErrorProps } from '@/lib/form-field';
import { maskPhone } from '@/lib/masks';
import { safeNextPath } from '@/lib/redirect';
import { useAuthStore } from '@/stores/authStore';
import { useCompanyStore } from '@/stores/companyStore';
import { useApp } from '@/lib/app-context';
import type { AuthResponse, BusinessType, CompanyRole, InviteLinkResponse, UserCompany } from '@/types';
import { getPasswordProblem, PASSWORD_HINT } from '@/lib/password';
import InviteLinkField, { InviteLinkHint } from '@/components/InviteLinkField';
import { ROLE_LABELS } from '@/lib/roles';
import { AUTH_PATHS, type AuthView } from '@/lib/auth-paths';

type View = AuthView;
type OnboardingStep = 'company' | 'invites' | 'done';

const ONBOARDING_STEPS: { key: OnboardingStep; title: string; subtitle: string }[] = [
  { key: 'company', title: 'Sobre sua empresa', subtitle: 'Essas informações aparecem nos seus orçamentos.' },
  { key: 'invites', title: 'Convide sua equipe', subtitle: 'Adicione quem vai usar o Operix com você. Dá para fazer isso depois em Configurações.' },
  { key: 'done', title: 'Pronto!', subtitle: 'Tudo configurado. Agora é só começar a usar o Operix.' },
];

const SEGMENTS = ['Assistência técnica', 'Manutenção', 'TI / Informática', 'Elétrica', 'Outro'];
const INVITE_ROLE_LABELS: Record<Exclude<CompanyRole, 'Owner'>, string> = {
  Partner: ROLE_LABELS.Partner, Manager: ROLE_LABELS.Manager, Technician: ROLE_LABELS.Technician,
};
const EMAIL_PATTERN = /^[^\s@]+@[^\s@]+\.[^\s@]+$/;

interface Invite { email: string; role: Exclude<CompanyRole, 'Owner'>; }

/** Old links used "/login?view=register"; they now have their own address. */
function legacyView(param: string | null): Exclude<View, 'login'> | null {
  return param === 'register' || param === 'forgot' || param === 'onboarding' ? param : null;
}

export default function LoginPage({ view }: { view: View }) {
  const navigate = useNavigate();
  const location = useLocation();
  const [searchParams] = useSearchParams();
  const nextPath = safeNextPath(searchParams.get('next'));
  const authStore = useAuthStore();
  const companyStore = useCompanyStore();
  const { refreshCompanies } = useApp();

  // Someone signed in with a company has nothing to do on these pages (onboarding is the exception).
  const alreadySignedIn = authStore.isAuthenticated && companyStore.companyId !== null && view !== 'onboarding';
  const redirectedView = view === 'login' ? legacyView(searchParams.get('view')) : null;
  const [step, setStep] = useState<OnboardingStep>('company');
  const [loading, setLoading] = useState(false);
  const [errors, setErrors] = useState<Record<string, string>>({});
  // Creating an account, a company or invites must not run twice on a fast double click.
  const submitOnce = useSingleSubmit(loading);

  // Login
  const [email, setEmail] = useState('');
  const [password, setPassword] = useState('');

  // Register
  const [regName, setRegName] = useState('');
  const [regEmail, setRegEmail] = useState('');
  const [regPassword, setRegPassword] = useState('');
  const [regConfirm, setRegConfirm] = useState('');

  // Forgot password
  const [forgotEmail, setForgotEmail] = useState('');
  const [forgotSent, setForgotSent] = useState(false);

  // Onboarding — company
  const [companyName, setCompanyName] = useState('');
  const [companySegment, setCompanySegment] = useState('');
  const [companyPhone, setCompanyPhone] = useState('');
  const [businessType, setBusinessType] = useState<BusinessType>('ServiceOnly');
  // Set after the company is created, so going back and forward updates it instead of creating another one.
  const [createdCompanyId, setCreatedCompanyId] = useState<string | null>(null);

  // Onboarding — invites
  const [inviteEmail, setInviteEmail] = useState('');
  const [inviteRole, setInviteRole] = useState<Invite['role']>('Technician');
  // Links of the invites already created, shown on the last step for the owner to send.
  const [inviteLinks, setInviteLinks] = useState<{ email: string; link: string }[]>([]);
  const [invites, setInvites] = useState<Invite[]>([]);


  if (redirectedView) {
    const rest = new URLSearchParams(searchParams);
    rest.delete('view');
    const query = rest.toString();
    return <Navigate to={`${AUTH_PATHS[redirectedView]}${query ? `?${query}` : ''}`} replace />;
  }
  if (alreadySignedIn) return <Navigate to={nextPath ?? '/dashboard'} replace />;

  // Keeps "?next=" so the user still returns where they started.
  const goTo = (target: View) => { setErrors({}); navigate({ pathname: AUTH_PATHS[target], search: location.search }); };

  const handleForgot = async (e: FormEvent) => {
    e.preventDefault();
    if (!EMAIL_PATTERN.test(forgotEmail)) { setErrors({ forgotEmail: 'Informe um e-mail válido' }); return; }
    setErrors({});
    setLoading(true);
    try {
      await api.post('/api/auth/forgot-password', { email: forgotEmail });
    } catch {
      // Same answer either way, so nobody can find out which e-mails have an account.
    } finally {
      setLoading(false);
      setForgotSent(true);
    }
  };

  const handleLogin = async (e: FormEvent) => {
    e.preventDefault();
    const errs: Record<string, string> = {};
    if (!email) errs.email = 'Informe seu e-mail';
    if (!password) errs.password = 'Informe sua senha';
    setErrors(errs);
    if (Object.keys(errs).length > 0) return;

    setLoading(true);
    try {
      const res = await api.post<{ data: AuthResponse }>('/api/auth/login', { email, password });
      authStore.login(res.data.data);
    } catch (err) {
      toast.error(getApiErrorMessage(err, 'E-mail ou senha incorretos'));
      setLoading(false);
      return;
    }

    try {
      if (nextPath) { navigate(nextPath, { replace: true }); return; }
      const companies = await api.get<{ data: UserCompany[] }>('/api/companies');
      const first = companies.data.data[0];
      if (!first) { setStep('company'); goTo('onboarding'); return; }
      companyStore.setCompany({ ...first.company, role: first.role });
      navigate('/dashboard', { replace: true });
    } catch (err) {
      toast.error(getApiErrorMessage(err, 'Não foi possível carregar suas empresas. Tente novamente.'));
    } finally {
      setLoading(false);
    }
  };

  const handleRegister = async (e: FormEvent) => {
    e.preventDefault();
    const errs: Record<string, string> = {};
    if (!regName.trim()) errs.regName = 'Informe seu nome';
    if (!EMAIL_PATTERN.test(regEmail)) errs.regEmail = 'Informe um e-mail válido';
    const passwordProblem = getPasswordProblem(regPassword);
    if (passwordProblem) errs.regPassword = passwordProblem;
    if (regPassword !== regConfirm) errs.regConfirm = 'As senhas não conferem';
    setErrors(errs);
    if (Object.keys(errs).length > 0) return;

    setLoading(true);
    try {
      const res = await api.post<{ data: AuthResponse }>('/api/auth/register', { name: regName.trim(), email: regEmail, password: regPassword });
      authStore.login(res.data.data);
      if (nextPath) { navigate(nextPath, { replace: true }); return; }
      setStep('company');
      goTo('onboarding');
    } catch (err) {
      const fieldErrors = getApiFieldErrors(err);
      const registerErrors = { regName: fieldErrors.name, regEmail: fieldErrors.email, regPassword: fieldErrors.password };
      const shown = Object.fromEntries(Object.entries(registerErrors).filter(([, message]) => message)) as Record<string, string>;
      if (Object.keys(shown).length > 0) setErrors(shown);
      else toast.error(getApiErrorMessage(err, 'Erro ao criar conta'));
    } finally {
      setLoading(false);
    }
  };

  const handleSaveCompany = async () => {
    if (!companyName.trim() || !companySegment || !companyPhone.trim()) {
      toast.error('Preencha todos os campos da empresa');
      return;
    }
    const body = { name: companyName.trim(), segment: companySegment, phone: companyPhone.trim(), businessType };
    setLoading(true);
    try {
      if (createdCompanyId) {
        await api.put(`/api/companies/${createdCompanyId}`, body);
      } else {
        const res = await api.post<{ data: { id: string } }>('/api/companies', body);
        setCreatedCompanyId(res.data.data.id);
      }
      setStep('invites');
    } catch (err) {
      toast.error(getApiErrorMessage(err, 'Erro ao salvar a empresa'));
    } finally {
      setLoading(false);
    }
  };

  const addInvite = () => {
    const normalized = inviteEmail.trim().toLowerCase();
    if (!EMAIL_PATTERN.test(normalized)) { setErrors({ inviteEmail: 'Informe um e-mail válido' }); return; }
    if (invites.some((i) => i.email === normalized)) { setErrors({ inviteEmail: 'Esse e-mail já está na lista' }); return; }
    setErrors({});
    setInvites((prev) => [...prev, { email: normalized, role: inviteRole }]);
    setInviteEmail('');
    setInviteRole('Technician');
  };

  const removeInvite = (idx: number) => setInvites((prev) => prev.filter((_, i) => i !== idx));

  const sendInvites = async () => {
    if (!createdCompanyId) return;
    setLoading(true);
    const results = await Promise.allSettled(
      invites.map((inv) => api.post<{ data: InviteLinkResponse }>(`/api/companies/${createdCompanyId}/members/invite`, { email: inv.email, role: inv.role })),
    );
    setLoading(false);

    const created = invites.flatMap((inv, i) => {
      const result = results[i];
      return result.status === 'fulfilled' ? [{ email: inv.email, link: result.value.data.data.inviteLink }] : [];
    });
    setInviteLinks((prev) => [...prev, ...created]);

    const failed = invites.filter((_, i) => results[i].status === 'rejected');
    if (failed.length === 0) {
      toast.success(invites.length === 1 ? 'Convite criado.' : `${invites.length} convites criados.`);
      setInvites([]);
      setStep('done');
      return;
    }
    // Keep only the ones that failed, so the user can fix them or skip.
    setInvites(failed);
    toast.error(`Não foi possível convidar: ${failed.map((f) => f.email).join(', ')}.`);
  };

  const finishOnboarding = async () => {
    setLoading(true);
    try {
      await refreshCompanies();
      navigate('/dashboard', { replace: true });
    } catch (err) {
      toast.error(getApiErrorMessage(err, 'Não foi possível abrir o painel. Tente novamente.'));
    } finally {
      setLoading(false);
    }
  };

  if (view === 'forgot') {
    return (
      <div className="min-h-screen flex items-center justify-center p-8 bg-background">
        <motion.div initial={{ opacity: 0, y: 20 }} animate={{ opacity: 1, y: 0 }} className="w-full max-w-sm">
          {!forgotSent ? (
            <>
              <h2 className="text-2xl font-bold mb-1">Recuperar senha</h2>
              <p className="text-muted-foreground mb-8">Informe o e-mail da sua conta para receber um link de redefinição.</p>
              <form onSubmit={handleForgot} className="space-y-4" noValidate>
                <div>
                  <Label htmlFor="forgot-email">E-mail</Label>
                  <Input id="forgot-email" type="email" autoComplete="email" placeholder="seu@email.com" value={forgotEmail} onChange={e => setForgotEmail(e.target.value)} className="mt-1" {...fieldErrorProps('forgot-email', errors.forgotEmail)} />
                  {errors.forgotEmail && <p id="forgot-email-error" role="alert" className="text-xs text-destructive mt-1">{errors.forgotEmail}</p>}
                </div>
                <Button type="submit" className="w-full" disabled={loading}>{loading ? 'Enviando...' : 'Enviar link'}</Button>
              </form>
            </>
          ) : (
            <>
              <div className="flex justify-center mb-4">
                <CheckCircle size={48} className="text-success" />
              </div>
              <h2 className="text-2xl font-bold mb-2 text-center">Pedido recebido</h2>
              <p className="text-muted-foreground text-center mb-6">
                Se houver uma conta com {forgotEmail}, um link para criar uma nova senha será enviado para esse e-mail.
              </p>
            </>
          )}
          <p className="text-sm text-center mt-6 text-muted-foreground">
            <button type="button" className="text-primary hover:underline" onClick={() => { setForgotSent(false); goTo('login'); }}>Voltar ao login</button>
          </p>
        </motion.div>
      </div>
    );
  }

  if (view === 'register') {
    return (
      <div className="min-h-screen flex">
        <BrandPanel />
        <div className="flex-1 flex items-center justify-center p-8 bg-background">
          <motion.div initial={{ opacity: 0, y: 20 }} animate={{ opacity: 1, y: 0 }} className="w-full max-w-sm">
            <h2 className="text-2xl font-bold mb-1">Criar conta</h2>
            <p className="text-muted-foreground mb-8">Leva menos de um minuto.</p>
            <form onSubmit={(e) => { e.preventDefault(); submitOnce(() => handleRegister(e)); }} className="space-y-4" noValidate>
              <div>
                <Label htmlFor="reg-name">Nome completo</Label>
                <Input id="reg-name" autoComplete="name" placeholder="Seu nome" value={regName} onChange={(e) => setRegName(e.target.value)} className="mt-1" {...fieldErrorProps('reg-name', errors.regName)} />
                {errors.regName && <p id="reg-name-error" role="alert" className="text-xs text-destructive mt-1">{errors.regName}</p>}
              </div>
              <div>
                <Label htmlFor="reg-email">E-mail</Label>
                <Input id="reg-email" type="email" autoComplete="email" placeholder="seu@email.com" value={regEmail} onChange={(e) => setRegEmail(e.target.value)} className="mt-1" {...fieldErrorProps('reg-email', errors.regEmail)} />
                {errors.regEmail && <p id="reg-email-error" role="alert" className="text-xs text-destructive mt-1">{errors.regEmail}</p>}
              </div>
              <div>
                <Label htmlFor="reg-password">Senha</Label>
                <Input id="reg-password" type="password" autoComplete="new-password" placeholder={PASSWORD_HINT} value={regPassword} onChange={(e) => setRegPassword(e.target.value)} className="mt-1" {...fieldErrorProps('reg-password', errors.regPassword)} />
                {errors.regPassword && <p id="reg-password-error" role="alert" className="text-xs text-destructive mt-1">{errors.regPassword}</p>}
              </div>
              <div>
                <Label htmlFor="reg-confirm">Confirmar senha</Label>
                <Input id="reg-confirm" type="password" autoComplete="new-password" placeholder="••••••••" value={regConfirm} onChange={(e) => setRegConfirm(e.target.value)} className="mt-1" {...fieldErrorProps('reg-confirm', errors.regConfirm)} />
                {errors.regConfirm && <p id="reg-confirm-error" role="alert" className="text-xs text-destructive mt-1">{errors.regConfirm}</p>}
              </div>
              <Button type="submit" className="w-full" disabled={loading}>{loading ? 'Criando...' : 'Criar conta'}</Button>
            </form>
            <p className="text-sm text-center mt-6 text-muted-foreground">
              Já tem conta?{' '}
              <button type="button" className="text-primary font-medium hover:underline" onClick={() => goTo('login')}>Entrar</button>
            </p>
          </motion.div>
        </div>
      </div>
    );
  }

  if (view === 'login') {
    return (
      <div className="min-h-screen flex">
        <BrandPanel showModules />
        <div className="flex-1 flex items-center justify-center p-8 bg-background">
          <motion.div initial={{ opacity: 0, y: 20 }} animate={{ opacity: 1, y: 0 }} className="w-full max-w-sm">
            <h2 className="text-2xl font-bold text-foreground mb-1">Bem-vindo de volta</h2>
            <p className="text-muted-foreground mb-8">Entre na sua conta para continuar</p>
            <form onSubmit={handleLogin} className="space-y-4" noValidate>
              <div>
                <Label htmlFor="email">E-mail</Label>
                <Input id="email" type="email" autoComplete="username" placeholder="seu@email.com" value={email} onChange={(e) => setEmail(e.target.value)} className="mt-1" {...fieldErrorProps('email', errors.email)} />
                {errors.email && <p id="email-error" role="alert" className="text-xs text-destructive mt-1">{errors.email}</p>}
              </div>
              <div>
                <Label htmlFor="password">Senha</Label>
                <Input id="password" type="password" autoComplete="current-password" placeholder="••••••••" value={password} onChange={(e) => setPassword(e.target.value)} className="mt-1" {...fieldErrorProps('password', errors.password)} />
                {errors.password && <p id="password-error" role="alert" className="text-xs text-destructive mt-1">{errors.password}</p>}
              </div>
              <button type="button" className="text-sm text-primary hover:underline" onClick={() => { setForgotEmail(email); setForgotSent(false); goTo('forgot'); }}>Esqueci minha senha</button>
              <Button type="submit" className="w-full" disabled={loading}>{loading ? 'Entrando...' : 'Entrar'}</Button>
            </form>
            <p className="text-sm text-center mt-6 text-muted-foreground">
              Ainda não tem conta?{' '}
              <button type="button" className="text-accent font-medium hover:underline" onClick={() => goTo('register')}>Criar conta</button>
            </p>
          </motion.div>
        </div>
      </div>
    );
  }

  // Onboarding
  const stepIndex = ONBOARDING_STEPS.findIndex((s) => s.key === step);
  const current = ONBOARDING_STEPS[stepIndex];

  return (
    <div className="min-h-screen bg-background flex items-center justify-center p-4 sm:p-8">
      <div className="w-full max-w-lg">
        <div className="flex items-center gap-2 mb-8" aria-label={`Passo ${stepIndex + 1} de ${ONBOARDING_STEPS.length}`}>
          {ONBOARDING_STEPS.map((s, i) => (
            <div key={s.key} className="flex-1">
              <div className={`h-2 rounded-full transition-colors ${i <= stepIndex ? 'bg-primary' : 'bg-muted'}`} />
            </div>
          ))}
        </div>

        <AnimatePresence mode="wait">
          <motion.div key={step} initial={{ opacity: 0, x: 30 }} animate={{ opacity: 1, x: 0 }} exit={{ opacity: 0, x: -30 }} transition={{ duration: 0.25 }}>
            <h2 className="text-xl font-bold text-foreground">{current.title}</h2>
            <p className="text-sm text-muted-foreground mb-6">{current.subtitle}</p>

            {step === 'company' && (
              <div className="space-y-4">
                <div>
                  <Label htmlFor="company-name">Nome da empresa</Label>
                  <Input id="company-name" autoComplete="organization" placeholder="Ex: TechFix Assistência" value={companyName} onChange={(e) => setCompanyName(e.target.value)} className="mt-1" />
                </div>
                <div>
                  <Label htmlFor="company-segment">Segmento</Label>
                  <Select value={companySegment} onValueChange={setCompanySegment}>
                    <SelectTrigger id="company-segment" className="mt-1"><SelectValue placeholder="Selecione..." /></SelectTrigger>
                    <SelectContent>
                      {SEGMENTS.map((s) => <SelectItem key={s} value={s}>{s}</SelectItem>)}
                    </SelectContent>
                  </Select>
                </div>
                <div>
                  <Label htmlFor="company-phone">Telefone</Label>
                  <Input id="company-phone" type="tel" autoComplete="tel" placeholder="(00) 00000-0000" value={companyPhone} inputMode="tel" onChange={(e) => setCompanyPhone(maskPhone(e.target.value))} className="mt-1" />
                </div>
                <div>
                  <p className="text-sm font-medium mb-2">Como seu negócio funciona?</p>
                  <div className="grid grid-cols-1 gap-2">
                    {([
                      { value: 'ServiceOnly', icon: Wrench, label: 'Prestação de serviços', sub: 'OS e orçamentos' },
                      { value: 'ProductOnly', icon: ShoppingCart, label: 'Vendas de produtos', sub: 'Estoque e PDV' },
                      { value: 'Both', icon: Zap, label: 'Ambos', sub: 'Serviços e produtos' },
                    ] as const).map(({ value, icon: Icon, label, sub }) => (
                      <button
                        key={value}
                        type="button"
                        aria-pressed={businessType === value}
                        onClick={() => setBusinessType(value)}
                        className={`flex items-center gap-3 p-3 rounded-lg border text-left transition-all ${
                          businessType === value
                            ? 'border-primary bg-primary/5 text-foreground'
                            : 'border-border hover:border-primary/50 text-muted-foreground'
                        }`}
                      >
                        <Icon size={20} aria-hidden className={businessType === value ? 'text-primary' : ''} />
                        <div>
                          <div className="text-sm font-medium text-foreground">{label}</div>
                          <div className="text-xs text-muted-foreground">{sub}</div>
                        </div>
                      </button>
                    ))}
                  </div>
                </div>
              </div>
            )}

            {step === 'invites' && (
              <div className="space-y-4">
                <div className="flex gap-2">
                  <div className="flex-1">
                    <Input
                      type="email"
                      autoComplete="off"
                      {...fieldErrorProps('invite-email', errors.inviteEmail)}
                      aria-label="E-mail do convidado"
                      placeholder="email@exemplo.com"
                      value={inviteEmail}
                      onChange={(e) => setInviteEmail(e.target.value)}
                      onKeyDown={(e) => { if (e.key === 'Enter') { e.preventDefault(); addInvite(); } }}
                    />
                  </div>
                  <Select value={inviteRole} onValueChange={(v) => setInviteRole(v as Invite['role'])}>
                    <SelectTrigger className="w-32" aria-label="Cargo do convidado"><SelectValue /></SelectTrigger>
                    <SelectContent>
                      {Object.entries(INVITE_ROLE_LABELS).map(([role, label]) => (
                        <SelectItem key={role} value={role}>{label}</SelectItem>
                      ))}
                    </SelectContent>
                  </Select>
                  <Button variant="outline" size="icon" onClick={addInvite} aria-label="Adicionar à lista"><Plus size={16} aria-hidden /></Button>
                </div>
                {errors.inviteEmail && <p id="invite-email-error" role="alert" className="text-xs text-destructive">{errors.inviteEmail}</p>}
                {invites.length > 0 && (
                  <ul className="space-y-2">
                    {invites.map((inv, i) => (
                      <li key={inv.email} className="flex items-center justify-between bg-muted/50 rounded-md px-3 py-2 text-sm">
                        <div className="min-w-0">
                          <span className="font-medium break-all">{inv.email}</span>
                          <span className="ml-2 text-muted-foreground">({INVITE_ROLE_LABELS[inv.role]})</span>
                        </div>
                        <button type="button" onClick={() => removeInvite(i)} aria-label={`Remover ${inv.email}`} className="inline-flex h-10 w-10 shrink-0 items-center justify-center rounded-md text-muted-foreground hover:bg-muted hover:text-destructive"><X size={14} aria-hidden /></button>
                      </li>
                    ))}
                  </ul>
                )}
              </div>
            )}

            {step === 'done' && (
              <div className="text-center py-8">
                <div className="w-20 h-20 bg-success/10 rounded-full flex items-center justify-center mx-auto mb-4">
                  <CheckCircle size={40} className="text-success" />
                </div>
                <p className="text-lg font-medium text-foreground mb-2">Tudo certo!</p>
                <p className="text-sm text-muted-foreground">Seu Operix está pronto para uso.</p>
                {inviteLinks.length > 0 && (
                  <div className="mt-8 space-y-4 text-left">
                    <p className="text-sm font-medium text-foreground">Links de convite</p>
                    <InviteLinkHint />
                    {inviteLinks.map((invite) => (
                      <div key={invite.email} className="space-y-1">
                        <p className="text-sm text-muted-foreground">{invite.email}</p>
                        <InviteLinkField link={invite.link} label={`Link do convite para ${invite.email}`} />
                      </div>
                    ))}
                  </div>
                )}
              </div>
            )}

            <div className="flex justify-between mt-8">
              {step === 'invites' ? (
                <Button variant="outline" onClick={() => setStep('company')} disabled={loading}>
                  <ArrowLeft size={16} className="mr-1" /> Voltar
                </Button>
              ) : <div />}

              {step === 'company' && (
                <Button onClick={() => submitOnce(handleSaveCompany)} disabled={loading}>
                  {loading ? 'Salvando...' : 'Próximo'} <ArrowRight size={16} className="ml-1" />
                </Button>
              )}
              {step === 'invites' && (
                <div className="flex gap-3">
                  <Button variant="ghost" onClick={() => setStep('done')} disabled={loading}>Pular por enquanto</Button>
                  <Button onClick={() => submitOnce(sendInvites)} disabled={loading || invites.length === 0} className="bg-accent text-accent-foreground hover:bg-accent/90">
                    <Send size={16} className="mr-1" />
                    {loading ? 'Convidando...' : 'Convidar'}
                  </Button>
                </div>
              )}
              {step === 'done' && (
                <Button onClick={finishOnboarding} disabled={loading}>
                  Ir para o Dashboard <ArrowRight size={16} className="ml-1" />
                </Button>
              )}
            </div>
          </motion.div>
        </AnimatePresence>
      </div>
    </div>
  );
}

function BrandPanel({ showModules = false }: { showModules?: boolean }) {
  return (
    <div className="hidden lg:flex w-1/2 bg-gradient-to-br from-primary to-primary/80 items-center justify-center p-12">
      <div className="max-w-md text-center">
        <h1 className="text-4xl font-bold text-primary-foreground mb-4">
          Oper<span className="text-accent">ix</span>
        </h1>
        <p className="text-xl text-primary-foreground/90 leading-relaxed">Gerencie seu negócio com simplicidade</p>
        {showModules && (
          <div className="mt-12 grid grid-cols-3 gap-4">
            {['Ordens de Serviço', 'Financeiro', 'Clientes'].map((t) => (
              <div key={t} className="bg-primary-foreground/10 backdrop-blur-sm rounded-lg p-4 text-primary-foreground/80 text-sm">{t}</div>
            ))}
          </div>
        )}
      </div>
    </div>
  );
}
