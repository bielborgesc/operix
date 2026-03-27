import { LayoutDashboard, ClipboardList, DollarSign, Users, Settings, ChevronLeft, ChevronRight } from 'lucide-react';
import { Link, useLocation } from 'react-router-dom';
import { useState } from 'react';
import { cn } from '@/lib/utils';

const navItems = [
  { label: 'Dashboard', icon: LayoutDashboard, path: '/dashboard' },
  { label: 'Ordens de Serviço', icon: ClipboardList, path: '/ordens' },
  { label: 'Financeiro', icon: DollarSign, path: '/financeiro' },
  { label: 'Clientes', icon: Users, path: '/clientes' },
  { label: 'Configurações', icon: Settings, path: '/configuracoes' },
];

export default function AppSidebar() {
  const location = useLocation();
  const [collapsed, setCollapsed] = useState(false);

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
