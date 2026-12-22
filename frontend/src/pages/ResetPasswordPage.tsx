import { useState, type FormEvent } from 'react';
import { Link, useNavigate, useSearchParams } from 'react-router-dom';
import { toast } from 'sonner';
import AuthCard from '@/components/AuthCard';
import { Button } from '@/components/ui/button';
import { Input } from '@/components/ui/input';
import { Label } from '@/components/ui/label';
import api from '@/lib/axios';
import { getPasswordProblem, PASSWORD_HINT } from '@/lib/password';
import { getApiErrorMessage } from '@/lib/api-error';
import { AUTH_PATHS } from '@/lib/auth-paths';


/** Opened from the link in the password reset e-mail: /reset-password?token=... */
export default function ResetPasswordPage() {
  const navigate = useNavigate();
  const [searchParams] = useSearchParams();
  const token = searchParams.get('token') ?? '';

  const [password, setPassword] = useState('');
  const [confirm, setConfirm] = useState('');
  const [error, setError] = useState('');
  const [saving, setSaving] = useState(false);

  if (!token) {
    return (
      <AuthCard title="Link inválido" description="Este link de redefinição está incompleto. Peça um novo para continuar.">
        <Button asChild className="w-full">
          <Link to={AUTH_PATHS.forgot}>Pedir novo link</Link>
        </Button>
      </AuthCard>
    );
  }

  const handleSubmit = async (e: FormEvent) => {
    e.preventDefault();
    const problem = getPasswordProblem(password);
    if (problem) { setError(problem); return; }
    if (password !== confirm) { setError('As senhas não coincidem.'); return; }
    setError('');
    setSaving(true);
    try {
      await api.post('/api/auth/reset-password', { token, newPassword: password });
      toast.success('Senha redefinida. Entre com a nova senha.');
      navigate(AUTH_PATHS.login, { replace: true });
    } catch (err) {
      setError(getApiErrorMessage(err, 'Este link expirou ou já foi usado. Peça um novo.'));
    } finally {
      setSaving(false);
    }
  };

  return (
    <AuthCard title="Criar nova senha" description="Escolha a nova senha da sua conta.">
      <form onSubmit={handleSubmit} className="space-y-4" noValidate>
        <div>
          <Label htmlFor="new-password">Nova senha</Label>
          <Input
            id="new-password"
            type="password"
            autoComplete="new-password"
            placeholder={PASSWORD_HINT}
            value={password}
            onChange={(e) => setPassword(e.target.value)}
            className="mt-1"
          />
        </div>
        <div>
          <Label htmlFor="confirm-password">Confirmar nova senha</Label>
          <Input
            id="confirm-password"
            type="password"
            autoComplete="new-password"
            value={confirm}
            onChange={(e) => setConfirm(e.target.value)}
            className="mt-1"
          />
        </div>
        {error && <p role="alert" className="text-sm text-destructive">{error}</p>}
        <Button type="submit" className="w-full" disabled={saving}>
          {saving ? 'Salvando...' : 'Salvar nova senha'}
        </Button>
      </form>
      <p className="text-sm text-center mt-6">
        <Link to={AUTH_PATHS.login} className="text-primary hover:underline">Voltar ao login</Link>
      </p>
    </AuthCard>
  );
}
