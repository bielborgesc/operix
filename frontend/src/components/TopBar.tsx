import { Building2, Check, ChevronDown, LogOut, Sparkles, User } from 'lucide-react';
import { useNavigate } from 'react-router-dom';
import { useQueryClient } from '@tanstack/react-query';
import Avatar from '@/components/Avatar';
import {
  DropdownMenu, DropdownMenuContent, DropdownMenuItem, DropdownMenuLabel, DropdownMenuSeparator, DropdownMenuTrigger,
} from '@/components/ui/dropdown-menu';
import { useAuthStore } from '@/stores/authStore';
import { useCompanyStore } from '@/stores/companyStore';
import { useApp } from '@/lib/app-context';
import { ROLE_LABELS } from '@/lib/roles';
import api from '@/lib/axios';
import { useChangelog } from '@/hooks/useChangelog';
import { ChangelogDrawer } from './ChangelogDrawer';

const triggerClass =
  'flex min-h-10 items-center gap-2 rounded-md px-2 py-1.5 text-sm font-medium transition-colors hover:bg-muted focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-ring';

function CompanySwitcher() {
  const { company, setCompany } = useCompanyStore();
  const { userCompanies } = useApp();
  const qc = useQueryClient();
  const name = company?.name ?? '';

  if (userCompanies.length <= 1) {
    return (
      <span className="flex min-w-0 items-center gap-2 px-2 text-sm font-medium text-muted-foreground">
        <Building2 size={16} aria-hidden className="shrink-0" />
        <span className="truncate">{name}</span>
      </span>
    );
  }

  return (
    <DropdownMenu>
      <DropdownMenuTrigger className={`${triggerClass} min-w-0 text-muted-foreground hover:text-foreground`} aria-label={`Empresa: ${name}. Trocar empresa`}>
        <Building2 size={16} aria-hidden className="shrink-0" />
        <span className="max-w-[40vw] truncate sm:max-w-xs">{name}</span>
        <ChevronDown size={14} aria-hidden className="shrink-0" />
      </DropdownMenuTrigger>
      <DropdownMenuContent align="start" className="w-72">
        <DropdownMenuLabel>Trocar empresa</DropdownMenuLabel>
        {userCompanies.map((c) => {
          const current = c.company.id === company?.id;
          return (
            <DropdownMenuItem
              key={c.company.id}
              onSelect={() => { if (!current) { setCompany({ ...c.company, role: c.role }); qc.clear(); } }}
              className="justify-between"
            >
              <span className="flex min-w-0 items-center gap-2">
                <Check size={14} aria-hidden className={current ? 'shrink-0' : 'invisible shrink-0'} />
                <span className="truncate">{c.company.name}</span>
              </span>
              <span className="shrink-0 text-xs text-muted-foreground">{ROLE_LABELS[c.role]}</span>
            </DropdownMenuItem>
          );
        })}
      </DropdownMenuContent>
    </DropdownMenu>
  );
}

function UserMenu() {
  const { userName, userId, logout } = useAuthStore();
  const clearCompany = useCompanyStore((s) => s.clearCompany);
  const navigate = useNavigate();
  const name = userName ?? '';

  const handleLogout = async () => {
    try { await api.post('/api/auth/logout', {}, { withCredentials: true }); } catch { /* the local session ends anyway */ }
    logout();
    clearCompany();
    navigate('/login', { replace: true });
  };

  return (
    <DropdownMenu>
      <DropdownMenuTrigger className={triggerClass} aria-label={`Conta de ${name}`}>
        <Avatar name={name || 'U'} seed={userId ?? name} className="h-8 w-8 text-xs" />
        <span className="hidden max-w-[10rem] truncate sm:block">{name}</span>
      </DropdownMenuTrigger>
      <DropdownMenuContent align="end">
        <DropdownMenuItem onSelect={() => navigate('/configuracoes')}>
          <User size={14} aria-hidden className="text-muted-foreground" /> Meu perfil
        </DropdownMenuItem>
        <DropdownMenuSeparator />
        <DropdownMenuItem onSelect={handleLogout} className="text-destructive focus:text-destructive">
          <LogOut size={14} aria-hidden /> Sair
        </DropdownMenuItem>
      </DropdownMenuContent>
    </DropdownMenu>
  );
}

export default function TopBar() {
  const { hasUnread, isOpen: changelogOpen, openChangelog, closeChangelog } = useChangelog();

  return (
    <>
      <header className="sticky top-0 z-30 flex h-[calc(4rem+env(safe-area-inset-top))] items-center justify-between gap-3 border-b bg-card/90 px-4 pt-[env(safe-area-inset-top)] backdrop-blur supports-[backdrop-filter]:bg-card/75 sm:px-6">
        <div className="min-w-0"><CompanySwitcher /></div>
        <div className="flex shrink-0 items-center gap-1 sm:gap-2">
          <button
            type="button"
            onClick={openChangelog}
            aria-label={hasUnread ? 'Novidades (há novidades não vistas)' : 'Novidades'}
            title="Novidades"
            className="relative inline-flex h-10 w-10 items-center justify-center rounded-md transition-colors hover:bg-muted focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-ring"
          >
            <Sparkles size={20} aria-hidden className="text-muted-foreground" />
            {hasUnread && <span aria-hidden className="absolute right-2 top-2 h-2 w-2 rounded-full bg-accent" />}
          </button>
          <UserMenu />
        </div>
      </header>
      <ChangelogDrawer isOpen={changelogOpen} onClose={closeChangelog} />
    </>
  );
}
