import { Outlet } from 'react-router-dom';
import AppSidebar, { MobileBottomNav } from './AppSidebar';
import TopBar from './TopBar';
import { useIsMobile } from '@/hooks/use-mobile';

export default function AppLayout() {
  const isMobile = useIsMobile();

  return (
    <div className="min-h-screen flex">
      <AppSidebar />
      {/* min-w-0: long content (e.g. an unbroken product name) must not widen the whole page. */}
      <div className={`flex-1 min-w-0 flex flex-col min-h-screen ${isMobile ? '' : 'ml-60'}`}>
        <TopBar />
        <main className={`flex-1 p-4 sm:p-6 ${isMobile ? 'pb-20' : ''}`}>
          <Outlet />
        </main>
      </div>
      {isMobile && <MobileBottomNav />}
    </div>
  );
}
