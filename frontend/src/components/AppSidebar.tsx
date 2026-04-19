import { LayoutDashboard, ClipboardList, FileText, DollarSign, Users, Settings, ChevronLeft, ChevronRight, X } from 'lucide-react';
import { Link, useLocation } from 'react-router-dom';
import { useState } from 'react';
import { cn } from '@/lib/utils';
import { useIsMobile } from '@/hooks/use-mobile';
import { usePermissions } from '@/hooks/use-permissions';

const allNavItems = [
  { label: 'Dashboard', icon: LayoutDashboard, path: '/dashboard', permission: 'always' as const },
  { label: 'Ordens de Serviço', shortLabel: 'OS', icon: ClipboardList, path: '/ordens', permission: 'always' as const },
  { label: 'Orçamentos', shortLabel: 'Orç.', icon: FileText, path: '/orcamentos', permission: 'canViewQuotes' as const },
  { label: 'Financeiro', shortLabel: 'Finan.', icon: DollarSign, path: '/financeiro', permission: 'canViewFinancial' as const },
  { label: 'Clientes', icon: Users, path: '/clientes', permission: 'canViewClients' as const },
  { label: 'Configurações', shortLabel: 'Config.', icon: Settings, path: '/configuracoes', permission: 'always' as const },
];

export default function AppSidebar() {
  const location = useLocation();
  const [collapsed, setCollapsed] = useState(false);
  const isMobile = useIsMobile();
  const perms = usePermissions();

  const navItems = allNavItems.filter(item =>
    item.permission === 'always' || perms[item.permission]
  );

  // Mobile: no sidebar, we use bottom nav
  if (isMobile) return null;

  return (
    <aside className={cn(
      "fixed left-0 top-0 h-screen bg-sidebar flex flex-col z-50 transition-all duration-300",
      collapsed ? "w-16" : "w-60"
    )}>
      <div className="h-16 flex items-center justify-between px-4 border-b border-sidebar-foreground/10">
        {!collapsed && (
          <span className="text-xl font-bold text-sidebar-active-foreground tracking-tight">
            Oper<span className="text-accent">ix</span>
          </span>
        )}
        <button onClick={() => setCollapsed(!collapsed)} className="text-sidebar-foreground hover:text-sidebar-active-foreground transition-colors ml-auto">
          {collapsed ? <ChevronRight size={18} /> : <ChevronLeft size={18} />}
        </button>
      </div>

      <nav className="flex-1 py-4 space-y-1 px-2">
        {navItems.map((item) => {
          const active = location.pathname === item.path || location.pathname.startsWith(item.path + '/');
          return (
            <Link
              key={item.path}
              to={item.path}
              title={collapsed ? item.label : undefined}
              className={cn(
                "flex items-center gap-3 px-3 py-2.5 rounded-md text-sm font-medium transition-all duration-200",
                active
                  ? "bg-sidebar-active text-sidebar-active-foreground shadow-sm"
                  : "text-sidebar-foreground hover:bg-sidebar-foreground/10 hover:text-sidebar-active-foreground"
              )}
            >
              <item.icon size={20} className="shrink-0" />
              {!collapsed && <span>{item.label}</span>}
            </Link>
          );
        })}
      </nav>

      <div className="p-4 border-t border-sidebar-foreground/10">
        {!collapsed && (
          <p className="text-xs text-sidebar-foreground/60">© 2026 Operix</p>
        )}
      </div>
    </aside>
  );
}

// Bottom navigation for mobile
export function MobileBottomNav() {
  const location = useLocation();
  const perms = usePermissions();
  const navItems = allNavItems.filter(item =>
    item.permission === 'always' || perms[item.permission]
  );

  return (
    <nav className="fixed bottom-0 left-0 right-0 bg-sidebar z-50 flex items-center justify-around h-16 border-t border-sidebar-foreground/10 md:hidden">
      {navItems.map((item) => {
        const active = location.pathname === item.path || location.pathname.startsWith(item.path + '/');
        return (
          <Link
            key={item.path}
            to={item.path}
            className={cn(
              "flex flex-col items-center gap-0.5 px-2 py-1.5 rounded-md text-xs font-medium transition-colors",
              active ? "text-sidebar-active-foreground" : "text-sidebar-foreground"
            )}
          >
            <item.icon size={20} />
            <span className="truncate max-w-[56px]">{item.shortLabel || item.label}</span>
          </Link>
        );
      })}
    </nav>
  );
}

// Full drawer for mobile hamburger
export function MobileSidebarDrawer({ open, onClose }: { open: boolean; onClose: () => void }) {
  const location = useLocation();
  const perms = usePermissions();
  const navItems = allNavItems.filter(item =>
    item.permission === 'always' || perms[item.permission]
  );

  if (!open) return null;

  return (
    <>
      <div className="fixed inset-0 bg-foreground/30 z-50" onClick={onClose} />
      <div className="fixed inset-0 z-50 flex">
        <div className="w-72 bg-sidebar h-full flex flex-col animate-slide-in-left">
          <div className="h-16 flex items-center justify-between px-4 border-b border-sidebar-foreground/10">
            <span className="text-xl font-bold text-sidebar-active-foreground tracking-tight">
              Oper<span className="text-accent">ix</span>
            </span>
            <button onClick={onClose} className="text-sidebar-foreground hover:text-sidebar-active-foreground">
              <X size={20} />
            </button>
          </div>
          <nav className="flex-1 py-4 space-y-1 px-2">
            {navItems.map((item) => {
              const active = location.pathname === item.path || location.pathname.startsWith(item.path + '/');
              return (
                <Link
                  key={item.path}
                  to={item.path}
                  onClick={onClose}
                  className={cn(
                    "flex items-center gap-3 px-3 py-2.5 rounded-md text-sm font-medium transition-all duration-200",
                    active
                      ? "bg-sidebar-active text-sidebar-active-foreground shadow-sm"
                      : "text-sidebar-foreground hover:bg-sidebar-foreground/10 hover:text-sidebar-active-foreground"
                  )}
                >
                  <item.icon size={20} className="shrink-0" />
                  <span>{item.label}</span>
                </Link>
              );
            })}
          </nav>
          <div className="p-4 border-t border-sidebar-foreground/10">
            <p className="text-xs text-sidebar-foreground/60">© 2026 Operix</p>
          </div>
        </div>
      </div>
    </>
  );
}
