import { Link } from 'react-router-dom';
import { Button } from '@/components/ui/button';
import { useAuthStore } from '@/stores/authStore';

export default function NotFound() {
  const isAuthenticated = useAuthStore((s) => s.isAuthenticated);
  return (
    <main className="flex min-h-screen items-center justify-center bg-background p-6">
      <div className="max-w-sm text-center">
        <p className="text-sm font-semibold tabular-nums text-accent">404</p>
        <h1 className="mt-2 text-2xl font-bold tracking-tight text-foreground">Página não encontrada</h1>
        <p className="mt-2 text-muted-foreground">O endereço pode ter mudado ou estar digitado errado.</p>
        <Button asChild className="mt-6">
          <Link to={isAuthenticated ? '/dashboard' : '/login'}>{isAuthenticated ? 'Voltar ao painel' : 'Ir para o login'}</Link>
        </Button>
      </div>
    </main>
  );
}
