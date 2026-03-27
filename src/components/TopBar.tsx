import { Bell } from 'lucide-react';

export default function TopBar() {
  return (
    <header className="h-16 bg-card border-b flex items-center justify-between px-6 sticky top-0 z-40">
      <span className="text-sm font-medium text-muted-foreground">TechFix Assistência Técnica</span>
      <div className="flex items-center gap-4">
        <button className="relative p-2 rounded-md hover:bg-muted transition-colors">
          <Bell size={20} className="text-muted-foreground" />
          <span className="absolute top-1.5 right-1.5 w-2 h-2 bg-accent rounded-full" />
        </button>
        <div className="flex items-center gap-2">
          <div className="w-8 h-8 rounded-full bg-primary flex items-center justify-center text-primary-foreground text-xs font-semibold">
            JF
          </div>
          <span className="text-sm font-medium hidden sm:block">João Ferreira</span>
        </div>
      </div>
    </header>
  );
}
