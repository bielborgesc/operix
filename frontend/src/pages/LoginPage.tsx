import { useState } from 'react';
import { useNavigate } from 'react-router-dom';
import { motion, AnimatePresence } from 'framer-motion';
import { Input } from '@/components/ui/input';
import { Button } from '@/components/ui/button';
import { Label } from '@/components/ui/label';
import { Select, SelectContent, SelectItem, SelectTrigger, SelectValue } from '@/components/ui/select';
import { CheckCircle, ArrowRight, ArrowLeft, Plus, X, Send, Wrench, ShoppingCart, Zap } from 'lucide-react';
import { toast } from 'sonner';
import axios from 'axios';
import api from '@/lib/axios';
import { useAuthStore } from '@/stores/authStore';
import { useCompanyStore } from '@/stores/companyStore';
import type { AuthResponse, BusinessType } from '@/types';

// AuthResponse from backend (safe version — no refreshToken in body)
type LoginApiResponse = AuthResponse;

const BASE_URL = import.meta.env.VITE_API_URL ?? 'http://localhost:5239';

interface Invite { email: string; role: string; }

export default function LoginPage() {
  const navigate = useNavigate();
  const authStore = useAuthStore();
  const companyStore = useCompanyStore();

  const [view, setView] = useState<'login' | 'register' | 'onboarding' | 'waitlist' | 'forgot' | 'reset'>('login');
  const [step, setStep] = useState(0);
  const [loading, setLoading] = useState(false);

  // Login fields
  const [email, setEmail] = useState('');
  const [password, setPassword] = useState('');
  const [errors, setErrors] = useState<Record<string, string>>({});

  // Register fields
  const [regName, setRegName] = useState('');
  const [regEmail, setRegEmail] = useState('');
  const [regPassword, setRegPassword] = useState('');
  const [regConfirm, setRegConfirm] = useState('');

  // Onboarding step 0 — company
  const [companyName, setCompanyName] = useState('');
  const [companySegment, setCompanySegment] = useState('');
  const [companyPhone, setCompanyPhone] = useState('');
  const [businessType, setBusinessType] = useState<BusinessType>('ServiceOnly');

  // Waitlist
  const [waitlistEmail, setWaitlistEmail] = useState('');
  const [waitlistLoading, setWaitlistLoading] = useState(false);

  // Onboarding step 3 — invites
  const [inviteEmail, setInviteEmail] = useState('');
  const [inviteRole, setInviteRole] = useState('Technician');
  const [invites, setInvites] = useState<Invite[]>([]);

  // Created company id (after onboarding step 0)
  const [createdCompanyId, setCreatedCompanyId] = useState<string | null>(null);

  // Forgot / reset password
  const [forgotEmail, setForgotEmail] = useState('');
  const [resetToken, setResetToken] = useState('');
  const [resetPassword, setResetPassword] = useState('');
  const [resetConfirm, setResetConfirm] = useState('');
  const [forgotSent, setForgotSent] = useState(false);

  const handleForgot = async (e: React.FormEvent) => {
    e.preventDefault();
    if (!forgotEmail) { toast.error('Informe seu e-mail'); return; }
    setLoading(true);
    try {
      await axios.post(`${BASE_URL}/api/auth/forgot-password`, { email: forgotEmail }, { withCredentials: true });
      setForgotSent(true);
    } catch {
      // Always show success to avoid email enumeration
      setForgotSent(true);
    } finally {
      setLoading(false);
    }
  };

  const handleReset = async (e: React.FormEvent) => {
    e.preventDefault();
    if (!resetToken) { toast.error('Informe o código recebido por e-mail'); return; }
    if (resetPassword.length < 6) { toast.error('A senha deve ter pelo menos 6 caracteres'); return; }
    if (resetPassword !== resetConfirm) { toast.error('As senhas não coincidem'); return; }
    setLoading(true);
    try {
      await axios.post(`${BASE_URL}/api/auth/reset-password`, { token: resetToken, newPassword: resetPassword }, { withCredentials: true });
      toast.success('Senha redefinida com sucesso!');
      setView('login');
      setResetToken('');
      setResetPassword('');
      setResetConfirm('');
    } catch (err: any) {
      toast.error(err.response?.data?.message ?? 'Token inválido ou expirado');
    } finally {
      setLoading(false);
    }
  };

  const handleLogin = async (e: React.FormEvent) => {
    e.preventDefault();
    const errs: Record<string, string> = {};
    if (!email) errs.email = 'Informe seu e-mail';
    if (!password) errs.password = 'Informe sua senha';
    setErrors(errs);
    if (Object.keys(errs).length > 0) return;

    setLoading(true);
    try {
      const res = await axios.post<{ success: boolean; data: LoginApiResponse }>(
        `${BASE_URL}/api/auth/login`,
        { email, password },
        { withCredentials: true },
      );
      const data = res.data.data;
      authStore.login(data);

      // Fetch companies to check if onboarding is needed
      const companies = await api.get<{ data: Array<{ company: { id: string; name: string; segment: string; phone: string; createdAt: string }; role: string }> }>('/api/companies');
      if (companies.data.data.length === 0) {
        setView('onboarding');
        setStep(0);
      } else {
        const first = companies.data.data[0];
        companyStore.setCompany({ ...first.company as any, role: first.role as any });
        navigate('/dashboard');
      }
    } catch (err: any) {
      const msg = err.response?.data?.message ?? 'Credenciais inválidas';
      toast.error(msg);
    } finally {
      setLoading(false);
    }
  };

  const handleRegister = async (e: React.FormEvent) => {
    e.preventDefault();
    const errs: Record<string, string> = {};
    if (!regName) errs.regName = 'Informe seu nome';
    if (!regEmail) errs.regEmail = 'Informe seu e-mail';
    if (!regPassword || regPassword.length < 6) errs.regPassword = 'Mínimo 6 caracteres';
    if (regPassword !== regConfirm) errs.regConfirm = 'As senhas não conferem';
    setErrors(errs);
    if (Object.keys(errs).length > 0) return;

    setLoading(true);
    try {
      const res = await axios.post<{ success: boolean; data: LoginApiResponse }>(
        `${BASE_URL}/api/auth/register`,
        { name: regName, email: regEmail, password: regPassword },
        { withCredentials: true },
      );
      authStore.login(res.data.data);
      setView('onboarding');
      setStep(0);
    } catch (err: any) {
      toast.error(err.response?.data?.message ?? 'Erro ao criar conta');
    } finally {
      setLoading(false);
    }
  };

  const handleCreateCompany = async () => {
    if (!companyName || !companySegment || !companyPhone) {
      toast.error('Preencha todos os campos da empresa');
      return;
    }
    setLoading(true);
    try {
      const res = await api.post<{ data: { id: string } }>('/api/companies', {
        name: companyName,
        segment: companySegment,
        phone: companyPhone,
        businessType,
      });
      setCreatedCompanyId(res.data.data.id);
      if (businessType === 'ProductOnly' || businessType === 'Both') {
        setWaitlistEmail(useAuthStore.getState().userEmail ?? '');
        setView('waitlist');
      } else {
        setStep(1);
      }
    } catch {
      toast.error('Erro ao criar empresa');
    } finally {
      setLoading(false);
    }
  };

  const handleWaitlist = async () => {
    if (!waitlistEmail) { toast.error('Informe seu e-mail'); return; }
    setWaitlistLoading(true);
    try {
      await api.post('/api/waitlist', { email: waitlistEmail });
      toast.success('Cadastrado! Avisaremos quando os módulos chegarem.');
    } catch {
      // Non-critical — proceed anyway
    } finally {
      setWaitlistLoading(false);
      setStep(1);
      setView('onboarding');
    }
  };

  const handleFinish = async () => {
    if (invites.length > 0 && createdCompanyId) {
      setLoading(true);
      try {
        await Promise.all(
          invites.map((inv) =>
            api.post(`/api/companies/${createdCompanyId}/members/invite`, {
              email: inv.email,
              role: inv.role,
            }),
          ),
        );
      } catch {
        // Non-critical — proceed anyway
      } finally {
        setLoading(false);
      }
    }

    // Reload companies and navigate
    const res = await api.get<{ data: Array<{ company: any; role: string }> }>('/api/companies');
    const list = res.data.data;
    if (list.length > 0) {
      companyStore.setCompany({ ...list[0].company, role: list[0].role as any });
    }
    navigate('/dashboard');
  };

  const addInvite = () => {
    if (!inviteEmail) return;
    setInvites((prev) => [...prev, { email: inviteEmail, role: inviteRole }]);
    setInviteEmail('');
    setInviteRole('Technician');
  };

  const removeInvite = (idx: number) => setInvites((prev) => prev.filter((_, i) => i !== idx));

  if (view === 'forgot') {
    return (
      <div className="min-h-screen flex items-center justify-center p-8 bg-background">
        <motion.div initial={{ opacity: 0, y: 20 }} animate={{ opacity: 1, y: 0 }} className="w-full max-w-sm">
          {!forgotSent ? (
            <>
              <h2 className="text-2xl font-bold mb-1">Recuperar senha</h2>
              <p className="text-muted-foreground mb-8">Informe seu e-mail e enviaremos um link para redefinir sua senha.</p>
              <form onSubmit={handleForgot} className="space-y-4">
                <div>
                  <Label>E-mail</Label>
                  <Input type="email" placeholder="seu@email.com" value={forgotEmail} onChange={e => setForgotEmail(e.target.value)} className="mt-1" />
                </div>
                <Button type="submit" className="w-full" disabled={loading}>{loading ? 'Enviando...' : 'Enviar link'}</Button>
              </form>
              <p className="text-sm text-center mt-6 text-muted-foreground">
                <button className="text-primary hover:underline" onClick={() => setView('login')}>Voltar ao login</button>
              </p>
            </>
          ) : (
            <>
              <div className="flex justify-center mb-4">
                <CheckCircle size={48} className="text-success" />
              </div>
              <h2 className="text-2xl font-bold mb-2 text-center">E-mail enviado</h2>
              <p className="text-muted-foreground text-center mb-6">
                Se esse e-mail estiver cadastrado, você receberá as instruções em breve. Verifique também sua caixa de spam.
              </p>
              <Button variant="outline" className="w-full" onClick={() => { setForgotSent(false); setView('reset'); }}>
                Já tenho o código — redefinir senha
              </Button>
              <p className="text-sm text-center mt-4 text-muted-foreground">
                <button className="text-primary hover:underline" onClick={() => setView('login')}>Voltar ao login</button>
              </p>
            </>
          )}
        </motion.div>
      </div>
    );
  }

  if (view === 'reset') {
    return (
      <div className="min-h-screen flex items-center justify-center p-8 bg-background">
        <motion.div initial={{ opacity: 0, y: 20 }} animate={{ opacity: 1, y: 0 }} className="w-full max-w-sm">
          <h2 className="text-2xl font-bold mb-1">Nova senha</h2>
          <p className="text-muted-foreground mb-8">Cole o código recebido por e-mail e defina sua nova senha.</p>
          <form onSubmit={handleReset} className="space-y-4">
            <div>
              <Label>Código de redefinição</Label>
              <Input placeholder="Cole o código aqui" value={resetToken} onChange={e => setResetToken(e.target.value)} className="mt-1" />
            </div>
            <div>
              <Label>Nova senha</Label>
              <Input type="password" placeholder="Mínimo 6 caracteres" value={resetPassword} onChange={e => setResetPassword(e.target.value)} className="mt-1" />
            </div>
            <div>
              <Label>Confirmar nova senha</Label>
              <Input type="password" placeholder="••••••••" value={resetConfirm} onChange={e => setResetConfirm(e.target.value)} className="mt-1" />
            </div>
            <Button type="submit" className="w-full" disabled={loading}>{loading ? 'Salvando...' : 'Redefinir senha'}</Button>
          </form>
          <p className="text-sm text-center mt-6 text-muted-foreground">
            <button className="text-primary hover:underline" onClick={() => setView('login')}>Voltar ao login</button>
          </p>
        </motion.div>
      </div>
    );
  }

  if (view === 'register') {
    return (
      <div className="min-h-screen flex">
        <div className="hidden lg:flex w-1/2 bg-gradient-to-br from-primary to-primary/80 items-center justify-center p-12">
          <div className="max-w-md text-center">
            <h1 className="text-4xl font-bold text-primary-foreground mb-4">
              Oper<span className="text-accent">ix</span>
            </h1>
            <p className="text-xl text-primary-foreground/90 leading-relaxed">Gerencie seu negócio com simplicidade</p>
          </div>
        </div>
        <div className="flex-1 flex items-center justify-center p-8 bg-background">
          <motion.div initial={{ opacity: 0, y: 20 }} animate={{ opacity: 1, y: 0 }} className="w-full max-w-sm">
            <h2 className="text-2xl font-bold mb-1">Criar conta</h2>
            <p className="text-muted-foreground mb-8">Comece seu teste grátis por 10 dias</p>
            <form onSubmit={handleRegister} className="space-y-4">
              <div>
                <Label>Nome completo</Label>
                <Input placeholder="Seu nome" value={regName} onChange={(e) => setRegName(e.target.value)} className="mt-1" />
                {errors.regName && <p className="text-xs text-destructive mt-1">{errors.regName}</p>}
              </div>
              <div>
                <Label>E-mail</Label>
                <Input type="email" placeholder="seu@email.com" value={regEmail} onChange={(e) => setRegEmail(e.target.value)} className="mt-1" />
                {errors.regEmail && <p className="text-xs text-destructive mt-1">{errors.regEmail}</p>}
              </div>
              <div>
                <Label>Senha</Label>
                <Input type="password" placeholder="Mínimo 6 caracteres" value={regPassword} onChange={(e) => setRegPassword(e.target.value)} className="mt-1" />
                {errors.regPassword && <p className="text-xs text-destructive mt-1">{errors.regPassword}</p>}
              </div>
              <div>
                <Label>Confirmar senha</Label>
                <Input type="password" placeholder="••••••••" value={regConfirm} onChange={(e) => setRegConfirm(e.target.value)} className="mt-1" />
                {errors.regConfirm && <p className="text-xs text-destructive mt-1">{errors.regConfirm}</p>}
              </div>
              <Button type="submit" className="w-full" disabled={loading}>{loading ? 'Criando...' : 'Criar conta'}</Button>
            </form>
            <p className="text-sm text-center mt-6 text-muted-foreground">
              Já tem conta?{' '}
              <button className="text-primary font-medium hover:underline" onClick={() => setView('login')}>Entrar</button>
            </p>
          </motion.div>
        </div>
      </div>
    );
  }

  if (view === 'login') {
    return (
      <div className="min-h-screen flex">
        <div className="hidden lg:flex w-1/2 bg-gradient-to-br from-primary to-primary/80 items-center justify-center p-12">
          <div className="max-w-md text-center">
            <h1 className="text-4xl font-bold text-primary-foreground mb-4">
              Oper<span className="text-accent">ix</span>
            </h1>
            <p className="text-xl text-primary-foreground/90 leading-relaxed">Gerencie seu negócio com simplicidade</p>
            <div className="mt-12 grid grid-cols-3 gap-4">
              {['Ordens de Serviço', 'Financeiro', 'Clientes'].map((t) => (
                <div key={t} className="bg-primary-foreground/10 backdrop-blur-sm rounded-lg p-4 text-primary-foreground/80 text-sm">{t}</div>
              ))}
            </div>
          </div>
        </div>
        <div className="flex-1 flex items-center justify-center p-8 bg-background">
          <motion.div initial={{ opacity: 0, y: 20 }} animate={{ opacity: 1, y: 0 }} className="w-full max-w-sm">
            <h2 className="text-2xl font-bold text-foreground mb-1">Bem-vindo de volta</h2>
            <p className="text-muted-foreground mb-8">Entre na sua conta para continuar</p>
            <form onSubmit={handleLogin} className="space-y-4">
              <div>
                <Label htmlFor="email">E-mail</Label>
                <Input id="email" type="email" placeholder="seu@email.com" value={email} onChange={(e) => setEmail(e.target.value)} className="mt-1" />
                {errors.email && <p className="text-xs text-destructive mt-1">{errors.email}</p>}
              </div>
              <div>
                <Label htmlFor="password">Senha</Label>
                <Input id="password" type="password" placeholder="••••••••" value={password} onChange={(e) => setPassword(e.target.value)} className="mt-1" />
                {errors.password && <p className="text-xs text-destructive mt-1">{errors.password}</p>}
              </div>
              <button type="button" className="text-sm text-primary hover:underline" onClick={() => { setForgotEmail(email); setForgotSent(false); setView('forgot'); }}>Esqueci minha senha</button>
              <Button type="submit" className="w-full" disabled={loading}>{loading ? 'Entrando...' : 'Entrar'}</Button>
            </form>
            <p className="text-sm text-center mt-6 text-muted-foreground">
              Ainda não tem conta?{' '}
              <button className="text-accent font-medium hover:underline" onClick={() => setView('register')}>Teste grátis por 10 dias</button>
            </p>
          </motion.div>
        </div>
      </div>
    );
  }

  if (view === 'waitlist') {
    return (
      <div className="min-h-screen bg-background flex items-center justify-center p-4 sm:p-8">
        <motion.div initial={{ opacity: 0, y: 20 }} animate={{ opacity: 1, y: 0 }} className="w-full max-w-md text-center">
          <div className="text-5xl mb-4">🚀</div>
          <h2 className="text-2xl font-bold mb-2">Módulos de estoque e PDV chegando em breve!</h2>
          <p className="text-muted-foreground mb-8">Deixe seu e-mail e avisaremos assim que estiver disponível.</p>
          <div className="flex gap-2 mb-4">
            <Input
              type="email"
              placeholder="seu@email.com"
              value={waitlistEmail}
              onChange={e => setWaitlistEmail(e.target.value)}
              className="flex-1"
            />
            <Button
              onClick={handleWaitlist}
              disabled={waitlistLoading}
              className="bg-accent text-accent-foreground hover:bg-accent/90 whitespace-nowrap"
            >
              {waitlistLoading ? 'Salvando...' : 'Quero ser avisado'}
            </Button>
          </div>
          <button
            className="text-sm text-muted-foreground hover:underline"
            onClick={() => { setView('onboarding'); setStep(1); }}
          >
            Pular por enquanto
          </button>
        </motion.div>
      </div>
    );
  }

  // Onboarding
  const steps = [
    { title: 'Sobre sua empresa', subtitle: 'Essas informações nos ajudam a personalizar sua experiência.' },
    { title: 'Seus serviços', subtitle: 'Cadastre os serviços que você mais realiza para agilizar a criação de OS.' },
    { title: 'Pronto!', subtitle: 'Tudo configurado. Agora é só começar a usar o Operix.' },
    { title: 'Convide sua equipe', subtitle: 'Adicione membros para colaborar no Operix. Você pode pular e fazer depois.' },
  ];

  const roleLabels: Record<string, string> = { Partner: 'Sócio', Manager: 'Gerente', Technician: 'Técnico' };

  return (
    <div className="min-h-screen bg-background flex items-center justify-center p-4 sm:p-8">
      <div className="w-full max-w-lg">
        <div className="flex items-center gap-2 mb-8">
          {steps.map((_, i) => (
            <div key={i} className="flex-1">
              <div className={`h-2 rounded-full transition-colors ${i <= step ? 'bg-primary' : 'bg-muted'}`} />
            </div>
          ))}
        </div>

        <AnimatePresence mode="wait">
          <motion.div key={step} initial={{ opacity: 0, x: 30 }} animate={{ opacity: 1, x: 0 }} exit={{ opacity: 0, x: -30 }} transition={{ duration: 0.25 }}>
            <h2 className="text-xl font-bold text-foreground">{steps[step].title}</h2>
            <p className="text-sm text-muted-foreground mb-6">{steps[step].subtitle}</p>

            {step === 0 && (
              <div className="space-y-4">
                <div>
                  <Label>Nome da empresa</Label>
                  <Input placeholder="Ex: TechFix Assistência" value={companyName} onChange={(e) => setCompanyName(e.target.value)} className="mt-1" />
                </div>
                <div>
                  <Label>Segmento</Label>
                  <Select value={companySegment} onValueChange={setCompanySegment}>
                    <SelectTrigger className="mt-1"><SelectValue placeholder="Selecione..." /></SelectTrigger>
                    <SelectContent>
                      <SelectItem value="Assistência técnica">Assistência técnica</SelectItem>
                      <SelectItem value="Manutenção">Manutenção</SelectItem>
                      <SelectItem value="TI / Informática">TI / Informática</SelectItem>
                      <SelectItem value="Elétrica">Elétrica</SelectItem>
                      <SelectItem value="Outro">Outro</SelectItem>
                    </SelectContent>
                  </Select>
                </div>
                <div>
                  <Label>Telefone</Label>
                  <Input placeholder="(00) 00000-0000" value={companyPhone} onChange={(e) => setCompanyPhone(e.target.value)} className="mt-1" />
                </div>
                <div>
                  <Label className="mb-2 block">Como seu negócio funciona?</Label>
                  <div className="grid grid-cols-1 gap-2">
                    {([
                      { value: 'ServiceOnly', icon: Wrench, label: 'Prestação de serviços', sub: 'OS e orçamentos' },
                      { value: 'ProductOnly', icon: ShoppingCart, label: 'Vendas de produtos', sub: 'Estoque e PDV' },
                      { value: 'Both', icon: Zap, label: 'Ambos', sub: 'Serviços e produtos' },
                    ] as const).map(({ value, icon: Icon, label, sub }) => (
                      <button
                        key={value}
                        type="button"
                        onClick={() => setBusinessType(value)}
                        className={`flex items-center gap-3 p-3 rounded-lg border text-left transition-all ${
                          businessType === value
                            ? 'border-primary bg-primary/5 text-foreground'
                            : 'border-border hover:border-primary/50 text-muted-foreground'
                        }`}
                      >
                        <Icon size={20} className={businessType === value ? 'text-primary' : ''} />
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

            {step === 1 && (
              <div className="space-y-4">
                <p className="text-sm text-muted-foreground">Você poderá adicionar serviços detalhados depois, direto nas ordens de serviço.</p>
              </div>
            )}

            {step === 2 && (
              <div className="text-center py-8">
                <div className="w-20 h-20 bg-success/10 rounded-full flex items-center justify-center mx-auto mb-4">
                  <CheckCircle size={40} className="text-success" />
                </div>
                <p className="text-lg font-medium text-foreground mb-2">Tudo certo!</p>
                <p className="text-sm text-muted-foreground">Seu Operix está pronto para uso.</p>
              </div>
            )}

            {step === 3 && (
              <div className="space-y-4">
                <div className="flex gap-2">
                  <div className="flex-1">
                    <Input placeholder="email@exemplo.com" value={inviteEmail} onChange={(e) => setInviteEmail(e.target.value)} />
                  </div>
                  <Select value={inviteRole} onValueChange={setInviteRole}>
                    <SelectTrigger className="w-32"><SelectValue /></SelectTrigger>
                    <SelectContent>
                      <SelectItem value="Partner">Sócio</SelectItem>
                      <SelectItem value="Manager">Gerente</SelectItem>
                      <SelectItem value="Technician">Técnico</SelectItem>
                    </SelectContent>
                  </Select>
                  <Button variant="outline" size="icon" onClick={addInvite}><Plus size={16} /></Button>
                </div>
                {invites.length > 0 && (
                  <div className="space-y-2">
                    {invites.map((inv, i) => (
                      <div key={i} className="flex items-center justify-between bg-muted/50 rounded-md px-3 py-2 text-sm">
                        <div>
                          <span className="font-medium">{inv.email}</span>
                          <span className="ml-2 text-muted-foreground">({roleLabels[inv.role] ?? inv.role})</span>
                        </div>
                        <button onClick={() => removeInvite(i)} className="text-muted-foreground hover:text-destructive"><X size={14} /></button>
                      </div>
                    ))}
                  </div>
                )}
              </div>
            )}

            <div className="flex justify-between mt-8">
              {step > 0 ? (
                <Button variant="outline" onClick={() => setStep((s) => s - 1)} disabled={loading}>
                  <ArrowLeft size={16} className="mr-1" /> Voltar
                </Button>
              ) : <div />}

              {step === 0 && (
                <Button onClick={handleCreateCompany} disabled={loading}>
                  {loading ? 'Salvando...' : 'Próximo'} <ArrowRight size={16} className="ml-1" />
                </Button>
              )}
              {(step === 1 || step === 2) && (
                <Button onClick={() => setStep((s) => s + 1)}>
                  Próximo <ArrowRight size={16} className="ml-1" />
                </Button>
              )}
              {step === 3 && (
                <div className="flex gap-3">
                  <Button variant="ghost" onClick={handleFinish} disabled={loading}>Pular por enquanto</Button>
                  <Button onClick={handleFinish} disabled={loading} className="bg-accent text-accent-foreground hover:bg-accent/90">
                    <Send size={16} className="mr-1" />
                    {invites.length > 0 ? (loading ? 'Enviando...' : 'Enviar convites') : 'Ir para o Dashboard'}
                  </Button>
                </div>
              )}
            </div>
          </motion.div>
        </AnimatePresence>
      </div>
    </div>
  );
}
