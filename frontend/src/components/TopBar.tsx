import { Bell, Menu, ChevronDown, Building2, LogOut, User, Sparkles } from 'lucide-react';
import { useState } from 'react';
import { useNavigate } from 'react-router-dom';
import { useQueryClient } from '@tanstack/react-query';
import { cn } from '@/lib/utils';
import { getInitials } from '@/lib/app-context';
import { useAuthStore } from '@/stores/authStore';
import { useCompanyStore } from '@/stores/companyStore';
import { useApp } from '@/lib/app-context';
import { MobileSidebarDrawer } from './AppSidebar';
import { useIsMobile } from '@/hooks/use-mobile';
import api from '@/lib/axios';
import { useChangelog } from '@/hooks/useChangelog';
import { ChangelogDrawer } from './layout/ChangelogDrawer';

const roleLabel: Record<string, string> = {
  Owner: 'Proprietário',
  Partner: 'Sócio',
  Manager: 'Gerente',
  Technician: 'Técnico',
};

export default function TopBar() {
  const { userName } = useAuthStore();
  const { company, setCompany } = useCompanyStore();
  const { userCompanies } = useApp();
  const authStore = useAuthStore();
  const companyStore = useCompanyStore();
  const navigate = useNavigate();
  const qc = useQueryClient();
  const [companyDropdown, setCompanyDropdown] = useState(false);
  const [userDropdown, setUserDropdown] = useState(false);
  const [drawerOpen, setDrawerOpen] = useState(false);
  const isMobile = useIsMobile();
  const { hasUnread, isOpen: changelogOpen, openChangelog, closeChangelog } = useChangelog();

  const handleLogout = async () => {
    try { await api.post('/api/auth/logout', {}, { withCredentials: true }); } catch { /* ignore */ }
    authStore.logout();
    companyStore.clearCompany();
    navigate('/login');
  };

  return (
    <>
      <header className="h-16 bg-card border-b flex items-center justify-between px-4 sm:px-6 sticky top-0 z-40">
        <div className="flex items-center gap-3">
          {isMobile && (
            <button onClick={() => setDrawerOpen(true)} className="p-2 rounded-md hover:bg-muted transition-colors">
              <Menu size={20} className="text-muted-foreground" />
            </button>
          )}

          <div className="relative">
            <button
              onClick={() => setCompanyDropdown(!companyDropdown)}
              className="flex items-center gap-2 text-sm font-medium text-muted-foreground hover:text-foreground transition-colors"
            >
              <Building2 size={16} />
              <span className="hidden sm:inline">{company?.name ?? '...'}</span>
              {userCompanies.length > 1 && <ChevronDown size={14} />}
            </button>

            {companyDropdown && userCompanies.length > 1 && (
              <>
                <div className="fixed inset-0 z-10" onClick={() => setCompanyDropdown(false)} />
                <div className="absolute top-full left-0 mt-2 w-64 bg-card border rounded-lg shadow-lg z-20 py-1">
                  {userCompanies.map((c) => (
                    <button
                      key={c.company.id}
                      onClick={() => { setCompany({ ...c.company, role: c.role }); qc.clear(); setCompanyDropdown(false); }}
                      className={cn(
                        "w-full text-left px-4 py-2.5 text-sm hover:bg-muted transition-colors flex items-center justify-between",
                        c.company.id === company?.id && "bg-muted font-medium"
                      )}
                    >
                      <span>{c.company.name}</span>
                      <span className="text-xs text-muted-foreground">{roleLabel[c.role] ?? c.role}</span>
                    </button>
                  ))}
                </div>
              </>
            )}
          </div>
        </div>

        <div className="flex items-center gap-3 sm:gap-4">
          <button
            onClick={openChangelog}
            title="Novidades"
            className="relative p-2 rounded-md hover:bg-muted transition-colors"
          >
            <Sparkles size={20} className="text-muted-foreground" />
            {hasUnread && (
              <span className="absolute top-1.5 right-1.5 w-2 h-2 rounded-full bg-red-500" />
            )}
          </button>
          <button className="relative p-2 rounded-md hover:bg-muted transition-colors">
            <Bell size={20} className="text-muted-foreground" />
          </button>
          <div className="relative">
            <button
              onClick={() => setUserDropdown(!userDropdown)}
              className="flex items-center gap-2 hover:opacity-80 transition-opacity"
            >
              <div className="w-8 h-8 rounded-full bg-primary flex items-center justify-center text-primary-foreground text-xs font-semibold">
                {getInitials(userName ?? 'U')}
              </div>
              <span className="text-sm font-medium hidden sm:block">{userName}</span>
            </button>

            {userDropdown && (
              <>
                <div className="fixed inset-0 z-10" onClick={() => setUserDropdown(false)} />
                <div className="absolute top-full right-0 mt-2 w-48 bg-card border rounded-lg shadow-lg z-20 py-1">
                  <button
                    onClick={() => { setUserDropdown(false); navigate('/configuracoes'); }}
                    className="w-full text-left px-4 py-2.5 text-sm hover:bg-muted transition-colors flex items-center gap-2"
                  >
                    <User size={14} className="text-muted-foreground" />
                    Meu perfil
                  </button>
                  <div className="border-t my-1" />
                  <button
                    onClick={handleLogout}
                    className="w-full text-left px-4 py-2.5 text-sm hover:bg-muted transition-colors flex items-center gap-2 text-destructive"
                  >
                    <LogOut size={14} />
                    Sair
                  </button>
                </div>
              </>
            )}
          </div>
        </div>
      </header>

      <MobileSidebarDrawer open={drawerOpen} onClose={() => setDrawerOpen(false)} />
      <ChangelogDrawer isOpen={changelogOpen} onClose={closeChangelog} />
    </>
  );
}
