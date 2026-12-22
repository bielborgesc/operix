import { Outlet } from 'react-router-dom';
import AppSidebar, { MobileTabBar } from './AppSidebar';
import { useUiStore } from '@/stores/uiStore';
import TopBar from './TopBar';
import { cn } from '@/lib/utils';

// Phone and desktop layouts switch with CSS breakpoints (md), so nothing jumps after the first paint.
export default function AppLayout() {
  // Left offset of the content, matching the desktop sidebar width.
  const offsetClass = useUiStore((s) => s.sidebarCollapsed) ? 'md:pl-16' : 'md:pl-60';

  return (
    <div className="min-h-screen">
      {/* First stop of the keyboard: jumps over the sidebar and top bar. */}
      <a
        href="#conteudo"
        className="sr-only focus:not-sr-only focus:fixed focus:left-4 focus:top-4 focus:z-[60] focus:rounded-md focus:bg-primary focus:px-4 focus:py-2 focus:text-sm focus:font-medium focus:text-primary-foreground focus:shadow-lg focus:outline-none focus:ring-2 focus:ring-ring focus:ring-offset-2"
      >
        Pular para o conteúdo
      </a>
      <AppSidebar />
      {/* min-w-0: long content (e.g. an unbroken product name) must not widen the whole page. */}
      <div className={cn('flex min-h-screen min-w-0 flex-col transition-[padding] duration-200', offsetClass)}>
        <TopBar />
        <main id="conteudo" tabIndex={-1} className="flex-1 p-4 focus:outline-none pb-[calc(5rem+env(safe-area-inset-bottom))] sm:p-6 sm:pb-[calc(5rem+env(safe-area-inset-bottom))] md:pb-6">
          <Outlet />
        </main>
      </div>
      <MobileTabBar />
    </div>
  );
}
