import { useState } from 'react';
import { Link, useLocation, useNavigate, useSearchParams } from 'react-router-dom';
import { toast } from 'sonner';
import AuthCard from '@/components/AuthCard';
import { Button } from '@/components/ui/button';
import api from '@/lib/axios';
import { useApp } from '@/lib/app-context';
import { getApiErrorMessage, getApiErrorStatus } from '@/lib/api-error';
import { loginPathFor } from '@/lib/redirect';
import { useAuthStore } from '@/stores/authStore';
import { useCompanyStore } from '@/stores/companyStore';

/** Opened from the link in the invite e-mail: /invite?token=... */
export default function AcceptInvitePage() {
  const navigate = useNavigate();
  const location = useLocation();
  const [searchParams] = useSearchParams();
  const token = searchParams.get('token') ?? '';
  const { isAuthenticated, userEmail, logout } = useAuthStore();
  const { userCompanies, refreshCompanies } = useApp();

  const [accepting, setAccepting] = useState(false);
  const [error, setError] = useState('');
  const [wrongAccount, setWrongAccount] = useState(false);

  const backHere = `${location.pathname}${location.search}`;

  if (!token) {
    return (
      <AuthCard title="Convite inválido" description="Este link de convite está incompleto. Peça a quem convidou você para enviar de novo.">
        <Button asChild variant="outline" className="w-full">
          <Link to="/login">Ir para o login</Link>
        </Button>
      </AuthCard>
    );
  }

  if (!isAuthenticated) {
    return (
      <AuthCard
        title="Você foi convidado"
        description="Entre com a conta do e-mail que recebeu o convite, ou crie uma conta com esse e-mail, para entrar na empresa."
      >
        <div className="space-y-3">
          <Button asChild className="w-full">
            <Link to={loginPathFor(backHere)}>Entrar</Link>
          </Button>
          <Button asChild variant="outline" className="w-full">
            <Link to={loginPathFor(backHere, 'register')}>Criar conta</Link>
          </Button>
        </div>
      </AuthCard>
    );
  }

  const handleAccept = async () => {
    setAccepting(true);
    setError('');
    setWrongAccount(false);
    const companiesBefore = new Set(userCompanies.map((c) => c.company.id));
    try {
      await api.post('/api/companies/invites/accept', { token });
      const companies = await refreshCompanies();
      const joined = companies.find((c) => !companiesBefore.has(c.company.id));
      if (joined) useCompanyStore.getState().setCompany({ ...joined.company, role: joined.role });
      toast.success(joined ? `Você entrou em ${joined.company.name}.` : 'Convite aceito.');
      navigate('/dashboard', { replace: true });
    } catch (err) {
      if (getApiErrorStatus(err) === 403) {
        setWrongAccount(true);
      } else {
        setError(getApiErrorMessage(err, 'Este convite expirou ou já foi usado. Peça um novo convite.'));
      }
    } finally {
      setAccepting(false);
    }
  };

  const switchAccount = () => {
    logout();
    useCompanyStore.getState().clearCompany();
    navigate(loginPathFor(backHere), { replace: true });
  };

  return (
    <AuthCard title="Aceitar convite" description={<>Você vai entrar na empresa com a conta <strong>{userEmail}</strong>.</>}>
      {wrongAccount ? (
        <div className="space-y-4">
          <p role="alert" className="text-sm text-destructive">
            Este convite foi enviado para outro e-mail. Entre com a conta desse e-mail para aceitar.
          </p>
          <Button className="w-full" onClick={switchAccount}>Entrar com outra conta</Button>
        </div>
      ) : (
        <div className="space-y-4">
          {error && <p role="alert" className="text-sm text-destructive">{error}</p>}
          <Button className="w-full" onClick={handleAccept} disabled={accepting}>
            {accepting ? 'Aceitando...' : 'Aceitar convite'}
          </Button>
        </div>
      )}
      <p className="text-sm text-center mt-6">
        <Link to="/dashboard" className="text-primary hover:underline">Agora não</Link>
      </p>
    </AuthCard>
  );
}
