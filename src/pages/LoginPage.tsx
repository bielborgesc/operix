import { useState } from 'react';
import { useNavigate } from 'react-router-dom';
import { motion, AnimatePresence } from 'framer-motion';
import { Input } from '@/components/ui/input';
import { Button } from '@/components/ui/button';
import { Label } from '@/components/ui/label';
import { Select, SelectContent, SelectItem, SelectTrigger, SelectValue } from '@/components/ui/select';
import { CheckCircle, ArrowRight, ArrowLeft, Plus, X, Send } from 'lucide-react';

interface Invite {
  email: string;
  role: string;
}

export default function LoginPage() {
  const navigate = useNavigate();
  const [view, setView] = useState<'login' | 'onboarding'>('login');
  const [step, setStep] = useState(0);
  const [email, setEmail] = useState('');
  const [password, setPassword] = useState('');
  const [errors, setErrors] = useState<Record<string, string>>({});

  // Step 4 state
  const [inviteEmail, setInviteEmail] = useState('');
  const [inviteRole, setInviteRole] = useState('tecnico');
  const [invites, setInvites] = useState<Invite[]>([]);

  const handleLogin = (e: React.FormEvent) => {
    e.preventDefault();
    const errs: Record<string, string> = {};
    if (!email) errs.email = 'Informe seu e-mail';
    if (!password) errs.password = 'Informe sua senha';
    setErrors(errs);
    if (Object.keys(errs).length === 0) {
      setView('onboarding');
      setStep(0);
    }
  };

  const handleFinish = () => navigate('/dashboard');

  const addInvite = () => {
    if (!inviteEmail) return;
    setInvites(prev => [...prev, { email: inviteEmail, role: inviteRole }]);
    setInviteEmail('');
    setInviteRole('tecnico');
  };

  const removeInvite = (idx: number) => setInvites(prev => prev.filter((_, i) => i !== idx));

  if (view === 'login') {
    return (
      <div className="min-h-screen flex">
        {/* Left panel */}
        <div className="hidden lg:flex w-1/2 bg-gradient-to-br from-primary to-primary/80 items-center justify-center p-12">
          <div className="max-w-md text-center">
            <h1 className="text-4xl font-bold text-primary-foreground mb-4">
              Oper<span className="text-accent">ix</span>
            </h1>
            <p className="text-xl text-primary-foreground/90 leading-relaxed">
              Gerencie seu negócio com simplicidade
            </p>
            <div className="mt-12 grid grid-cols-3 gap-4">
              {['Ordens de Serviço', 'Financeiro', 'Clientes'].map((t) => (
                <div key={t} className="bg-primary-foreground/10 backdrop-blur-sm rounded-lg p-4 text-primary-foreground/80 text-sm">
                  {t}
                </div>
              ))}
            </div>
          </div>
        </div>

        {/* Right panel */}
        <div className="flex-1 flex items-center justify-center p-8 bg-background">
          <motion.div initial={{ opacity: 0, y: 20 }} animate={{ opacity: 1, y: 0 }} className="w-full max-w-sm">
            <h2 className="text-2xl font-bold text-foreground mb-1">Bem-vindo de volta</h2>
            <p className="text-muted-foreground mb-8">Entre na sua conta para continuar</p>

            <form onSubmit={handleLogin} className="space-y-4">
              <div>
                <Label htmlFor="email">E-mail</Label>
                <Input id="email" type="email" placeholder="seu@email.com" value={email} onChange={e => setEmail(e.target.value)} className="mt-1" />
                {errors.email && <p className="text-xs text-destructive mt-1">{errors.email}</p>}
              </div>
              <div>
                <Label htmlFor="password">Senha</Label>
                <Input id="password" type="password" placeholder="••••••••" value={password} onChange={e => setPassword(e.target.value)} className="mt-1" />
                {errors.password && <p className="text-xs text-destructive mt-1">{errors.password}</p>}
              </div>
              <button type="button" className="text-sm text-primary hover:underline">Esqueci minha senha</button>
              <Button type="submit" className="w-full">Entrar</Button>
            </form>

            <p className="text-sm text-center mt-6 text-muted-foreground">
              Ainda não tem conta?{' '}
              <button className="text-accent font-medium hover:underline">Teste grátis por 10 dias</button>
            </p>
          </motion.div>
        </div>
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

  const roleLabels: Record<string, string> = { socio: 'Sócio', gerente: 'Gerente', tecnico: 'Técnico' };

  return (
    <div className="min-h-screen bg-background flex items-center justify-center p-4 sm:p-8">
      <div className="w-full max-w-lg">
        {/* Progress */}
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
                <div><Label>Nome da empresa</Label><Input placeholder="Ex: TechFix Assistência" className="mt-1" /></div>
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
              </div>
            )}

            {step === 1 && (
              <div className="space-y-4">
                {[1, 2, 3].map(n => (
                  <div key={n} className="flex gap-3">
                    <div className="flex-1"><Label>Serviço {n}</Label><Input placeholder="Ex: Troca de tela" className="mt-1" /></div>
                    <div className="w-32"><Label>Preço (R$)</Label><Input placeholder="0,00" className="mt-1" /></div>
                  </div>
                ))}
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
                    <Input placeholder="email@exemplo.com" value={inviteEmail} onChange={e => setInviteEmail(e.target.value)} />
                  </div>
                  <Select value={inviteRole} onValueChange={setInviteRole}>
                    <SelectTrigger className="w-32"><SelectValue /></SelectTrigger>
                    <SelectContent>
                      <SelectItem value="socio">Sócio</SelectItem>
                      <SelectItem value="gerente">Gerente</SelectItem>
                      <SelectItem value="tecnico">Técnico</SelectItem>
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
                          <span className="ml-2 text-muted-foreground">({roleLabels[inv.role]})</span>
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
                <Button variant="outline" onClick={() => setStep(s => s - 1)}><ArrowLeft size={16} className="mr-1" /> Voltar</Button>
              ) : <div />}

              {step < 2 && (
                <Button onClick={() => setStep(s => s + 1)}>Próximo <ArrowRight size={16} className="ml-1" /></Button>
              )}

              {step === 2 && (
                <Button onClick={() => setStep(3)}>Próximo <ArrowRight size={16} className="ml-1" /></Button>
              )}

              {step === 3 && (
                <div className="flex gap-3">
                  <Button variant="ghost" onClick={handleFinish}>Pular por enquanto</Button>
                  <Button onClick={handleFinish} className="bg-accent text-accent-foreground hover:bg-accent/90">
                    <Send size={16} className="mr-1" /> {invites.length > 0 ? 'Enviar convites' : 'Ir para o Dashboard'}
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
