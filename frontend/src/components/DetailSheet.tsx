import { useRef, type ReactNode } from 'react';
import { Sheet, SheetContent, SheetDescription, SheetTitle } from '@/components/ui/sheet';

interface DetailSheetProps {
  open: boolean;
  onOpenChange: (open: boolean) => void;
  /** Small line above the title, such as the record number. */
  eyebrow?: string;
  title: string;
  /** Shown under the title, usually the status badge. */
  meta?: ReactNode;
  children: ReactNode;
  /** Actions pinned to the bottom of the panel. */
  footer?: ReactNode;
}

/**
 * Side panel that shows one record. Radix keeps the focus inside while it is open,
 * closes on Esc and returns the focus to the control that opened it.
 */
export default function DetailSheet({ open, onOpenChange, eyebrow, title, meta, children, footer }: DetailSheetProps) {
  // Radix returns the focus only to its own Trigger; this panel opens from list buttons instead.
  const openerRef = useRef<HTMLElement | null>(null);

  return (
    <Sheet open={open} onOpenChange={onOpenChange}>
      <SheetContent
        side="right"
        className="flex w-full flex-col gap-0 p-0 sm:max-w-md"
        onOpenAutoFocus={() => { openerRef.current = document.activeElement as HTMLElement | null; }}
        onCloseAutoFocus={(event) => {
          if (!openerRef.current?.isConnected) return;
          event.preventDefault();
          openerRef.current.focus();
        }}
      >
        <header className="border-b p-5 pr-12 pt-[calc(1.25rem+env(safe-area-inset-top))]">
          {eyebrow ? <SheetDescription className="mb-1 text-xs">{eyebrow}</SheetDescription> : <SheetDescription className="sr-only">Detalhes</SheetDescription>}
          <SheetTitle className="text-base font-bold leading-tight">{title}</SheetTitle>
          {meta && <div className="mt-2">{meta}</div>}
        </header>
        <div className="flex-1 space-y-5 overflow-y-auto overscroll-contain p-5">{children}</div>
        {footer && <footer className="space-y-2 border-t p-5 pb-[calc(1.25rem+env(safe-area-inset-bottom))]">{footer}</footer>}
      </SheetContent>
    </Sheet>
  );
}

export function DrawerSection({ title, children }: { title: string; children: ReactNode }) {
  return (
    <section>
      <h3 className="mb-2 text-xs font-semibold uppercase tracking-wide text-muted-foreground">{title}</h3>
      {children}
    </section>
  );
}
