import { useState } from 'react';
import { Link, useLocation } from 'react-router-dom';
import {
  LayoutDashboard, ClipboardList, FileText, DollarSign, Users, Settings, ChevronLeft, ChevronRight,
  Package, ShoppingBag, Menu,
} from 'lucide-react';
import { cn } from '@/lib/utils';
import { usePermissions } from '@/hooks/use-permissions';
import { useCompanyStore } from '@/stores/companyStore';
import { useUiStore } from '@/stores/uiStore';
import { Sheet, SheetContent, SheetTitle } from '@/components/ui/sheet';
import type { BusinessType } from '@/types';

type NavItem = {
  label: string;
  shortLabel?: string;
  icon: React.ElementType;
  path: string;
  permission: 'always' | 'canViewQuotes' | 'canViewFinancial' | 'canViewClients' | 'canUseProducts';
  businessTypes?: BusinessType[];
};

const allNavItems: NavItem[] = [
  { label: 'Dashboard', shortLabel: 'Início', icon: LayoutDashboard, path: '/dashboard', permission: 'always' },
  { label: 'Ordens de Serviço', shortLabel: 'OS', icon: ClipboardList, path: '/ordens', permission: 'always', businessTypes: ['ServiceOnly', 'Both'] },
  { label: 'Orçamentos', icon: FileText, path: '/orcamentos', permission: 'canViewQuotes', businessTypes: ['ServiceOnly', 'Both'] },
  { label: 'Financeiro', icon: DollarSign, path: '/financeiro', permission: 'canViewFinancial' },
  { label: 'Clientes', icon: Users, path: '/clientes', permission: 'canViewClients' },
  { label: 'Estoque', icon: Package, path: '/estoque', permission: 'canUseProducts' },
  { label: 'PDV', icon: ShoppingBag, path: '/pdv', permission: 'canUseProducts' },
  { label: 'Configurações', icon: Settings, path: '/configuracoes', permission: 'always' },
];

// The tab bar holds at most four destinations plus "Mais"; these come first when available.
const TAB_BAR_PRIORITY = ['/dashboard', '/pdv', '/ordens', '/clientes', '/estoque', '/financeiro', '/orcamentos'];
const TAB_BAR_SIZE = 4;

function useVisibleNavItems() {
  const perms = usePermissions();
  const businessType = useCompanyStore((s) => s.company?.businessType ?? 'ServiceOnly');

  return allNavItems.filter((item) => {
    if (item.permission !== 'always' && !perms[item.permission]) return false;
    return !item.businessTypes || item.businessTypes.includes(businessType);
  });
}

function useIsActive() {
  const { pathname } = useLocation();
  return (path: string) => pathname === path || pathname.startsWith(`${path}/`);
}

function NavLinkRow({ item, active, collapsed, onNavigate }: {
  item: NavItem;
  active: boolean;
  collapsed?: boolean;
  onNavigate?: () => void;
}) {
  return (
    <Link
      to={item.path}
      onClick={onNavigate}
      aria-current={active ? 'page' : undefined}
      aria-label={collapsed ? item.label : undefined}
      title={collapsed ? item.label : undefined}
      className={cn(
        'flex items-center gap-3 rounded-md px-3 py-2.5 text-sm font-medium transition-colors',
        'focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-sidebar-active-foreground',
        collapsed && 'justify-center px-0',
        active
          ? 'bg-sidebar-active text-sidebar-active-foreground shadow-sm'
          : 'text-sidebar-foreground hover:bg-sidebar-foreground/10 hover:text-sidebar-active-foreground',
      )}
    >
      <item.icon size={20} className="shrink-0" aria-hidden />
      {!collapsed && <span className="flex-1 truncate">{item.label}</span>}
    </Link>
  );
}

function Brand({ compact }: { compact?: boolean }) {
  return (
    <span className="text-xl font-bold text-sidebar-active-foreground tracking-tight">
      {compact ? <>O<span className="text-orange-400">x</span></> : <>Oper<span className="text-orange-400">ix</span></>}
    </span>
  );
}

/** Desktop sidebar (md and up). Collapsing it narrows the content offset too, so no gap is left behind. */
export default function AppSidebar() {
  const navItems = useVisibleNavItems();
  const isActive = useIsActive();
  const { sidebarCollapsed: collapsed, toggleSidebar } = useUiStore();

  return (
    <aside
      className={cn(
        'fixed left-0 top-0 z-40 hidden h-screen flex-col bg-sidebar transition-[width] duration-200 md:flex',
        collapsed ? 'w-16' : 'w-60',
      )}
    >
      <div className={cn('flex h-16 items-center border-b border-sidebar-foreground/10 px-4', collapsed ? 'justify-center' : 'justify-between')}>
        {!collapsed && <Brand />}
        <button
          type="button"
          onClick={toggleSidebar}
          aria-label={collapsed ? 'Expandir menu' : 'Recolher menu'}
          className="rounded-md p-1 text-sidebar-foreground transition-colors hover:text-sidebar-active-foreground focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-sidebar-active-foreground"
        >
          {collapsed ? <ChevronRight size={18} aria-hidden /> : <ChevronLeft size={18} aria-hidden />}
        </button>
      </div>

      <nav aria-label="Menu principal" className="flex-1 space-y-1 overflow-y-auto px-2 py-4">
        {navItems.map((item) => (
          <NavLinkRow key={item.path} item={item} active={isActive(item.path)} collapsed={collapsed} />
        ))}
      </nav>
    </aside>
  );
}

/** Left offset of the content, matching the desktop sidebar width. */
export function useSidebarOffsetClass() {
  const collapsed = useUiStore((s) => s.sidebarCollapsed);
  return collapsed ? 'md:pl-16' : 'md:pl-60';
}

/** Phone tab bar: the main destinations plus "Mais", which opens every other one. */
export function MobileTabBar() {
  const navItems = useVisibleNavItems();
  const isActive = useIsActive();
  const [moreOpen, setMoreOpen] = useState(false);

  const tabs = TAB_BAR_PRIORITY
    .map((path) => navItems.find((item) => item.path === path))
    .filter((item): item is NavItem => !!item)
    .slice(0, TAB_BAR_SIZE);
  const moreActive = navItems.some((item) => !tabs.includes(item) && isActive(item.path));

  const tabClass = (active: boolean) => cn(
    'flex min-w-0 flex-1 flex-col items-center justify-center gap-0.5 rounded-md py-1.5 text-[11px] font-medium transition-colors',
    'focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-sidebar-active-foreground',
    active ? 'text-sidebar-active-foreground' : 'text-sidebar-foreground',
  );

  return (
    <>
      <nav
        aria-label="Menu principal"
        className="fixed inset-x-0 bottom-0 z-40 flex border-t border-sidebar-foreground/10 bg-sidebar px-2 pb-[env(safe-area-inset-bottom)] md:hidden"
      >
        {tabs.map((item) => {
          const active = isActive(item.path);
          return (
            <Link key={item.path} to={item.path} aria-current={active ? 'page' : undefined} className={cn(tabClass(active), 'h-16')}>
              <item.icon size={22} aria-hidden />
              <span className="max-w-full truncate">{item.shortLabel ?? item.label}</span>
            </Link>
          );
        })}
        <button type="button" onClick={() => setMoreOpen(true)} className={cn(tabClass(moreActive), 'h-16')} aria-haspopup="dialog">
          <Menu size={22} aria-hidden />
          <span>Mais</span>
        </button>
      </nav>

      <Sheet open={moreOpen} onOpenChange={setMoreOpen}>
        <SheetContent side="left" className="flex w-72 flex-col border-none bg-sidebar p-0 text-sidebar-foreground">
          <div className="flex h-16 items-center border-b border-sidebar-foreground/10 px-4">
            <SheetTitle asChild><h2><Brand /></h2></SheetTitle>
          </div>
          <nav aria-label="Todas as seções" className="flex-1 space-y-1 overflow-y-auto px-2 py-4">
            {navItems.map((item) => (
              <NavLinkRow key={item.path} item={item} active={isActive(item.path)} onNavigate={() => setMoreOpen(false)} />
            ))}
          </nav>
        </SheetContent>
      </Sheet>
    </>
  );
}
