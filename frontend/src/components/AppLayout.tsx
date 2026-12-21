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
      <AppSidebar />
      {/* min-w-0: long content (e.g. an unbroken product name) must not widen the whole page. */}
      <div className={cn('flex min-h-screen min-w-0 flex-col transition-[padding] duration-200', offsetClass)}>
        <TopBar />
        <main className="flex-1 p-4 pb-[calc(5rem+env(safe-area-inset-bottom))] sm:p-6 sm:pb-[calc(5rem+env(safe-area-inset-bottom))] md:pb-6">
          <Outlet />
        </main>
      </div>
      <MobileTabBar />
    </div>
  );
}
